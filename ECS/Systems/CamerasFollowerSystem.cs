using Godot;
using ECS.Utils;
using ECS.Components;

namespace ECS.Systems;

/// <summary>
/// System that pairs each active <see cref="Camera3D"/> with an available <see cref="CameraLure"/> and smoothly drives the camera to it and back.
/// </summary>
[GlobalClass]
public partial class CamerasFollowerSystem : Node
{
    private readonly HashSet<Camera3D> _cameras = [];
    private readonly HashSet<CameraLure> _cameraLures = [];
    private readonly HashSet<CameraFollower> _cameraFollowers = [];

    /// <summary>
    /// Initialises the system and subscribes to sibling <see cref="Camera3D"/> and <see cref="CameraLure"/> nodes as well as direct child tracking.
    /// </summary>
    public CamerasFollowerSystem()
    {
        this.TrackSiblings<Camera3D>(
            this.OnCameraTracked,
            this.OnCameraUntracked);

        this.TrackSiblings<CameraLure>(
            this.OnCameraLureTracked,
            this.OnCameraLureUntracked);

        this.TrackChildren<Node>(
            this.OnChildTracked,
            this.OnChildUntracked,
            direct: true);
    }

    private void OnCameraTracked(Camera3D camera) =>
        this._cameras.Add(camera);

    private void OnCameraLureTracked(CameraLure cameraLure) =>
        this._cameraLures.Add(cameraLure);

    private void OnChildTracked(Node node)
    {
        if (node is not CameraFollower cameraFollower)
            throw new InvalidOperationException($"The node '{node.Name}' should be of type '{typeof(CameraFollower).Name}'");

        this._cameraFollowers.Add(cameraFollower);
    }

    /// <inheritdoc/>
    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);

        while (true)
        {
            var camera = this._cameras.SingleOrDefault(x => x.Current && !this._cameraFollowers.Any(cf => cf.Camera == x));
            if (camera == null)
                return;

            var cameraLure = this._cameraLures.FirstOrDefault(x => !this._cameraFollowers.Any(cf => cf.CameraLure == x));
            if (cameraLure == null)
                return;

            base.AddChild(new CameraFollower() { Camera = camera, CameraLure = cameraLure });
        }
    }

    private void OnChildUntracked(Node node)
    {
        if (node is not CameraFollower cameraFollower)
            throw new InvalidOperationException($"The node '{node.Name}' should be of type '{typeof(CameraFollower).Name}'");

        this._cameraFollowers.Remove(cameraFollower);
    }

    private void OnCameraLureUntracked(CameraLure cameraLure) =>
        this._cameraLures.Remove(cameraLure);

    private void OnCameraUntracked(Camera3D camera) =>
        this._cameras.Remove(camera);

    private sealed partial class CameraFollower : Node
    {
        public required Camera3D Camera { get; init; }
        public required CameraLure CameraLure { get; init; }

        private EPhase _phase;
        private float _duration;
        private float _elapsed;
        private Vector3 _originPosition;
        private Quaternion _originRotation;
        private Vector3 _startPosition;
        private Quaternion _startRotation;
        private Vector3 _targetPosition;
        private Quaternion _targetRotation;

        public override void _EnterTree()
        {
            base._EnterTree();

            this._phase = EPhase.None;
            this._duration = 0f;
            this._elapsed = 0f;
            this._originPosition = Vector3.Zero;
            this._originRotation = Quaternion.Identity;
            this._startPosition = Vector3.Zero;
            this._startRotation = Quaternion.Identity;
            this._targetPosition = Vector3.Zero;
            this._targetRotation = Quaternion.Identity;

            this.Camera.TreeExiting += this.OnCameraTreeExiting;

            this.CameraLure.TreeExiting += this.OnCameraLureTreeExiting;
            this.CameraLure.TreeEntered += this.OnCameraLureTreeEntered;
            this.OnCameraLureTreeEntered();
        }

        private void OnCameraLureTreeEntered()
        {
            if (this._phase == EPhase.GoingToTarget)
                return;

            this._phase = EPhase.GoingToTarget;
            this._elapsed = 0f;
            this._originPosition = this.Camera.GlobalPosition;
            this._originRotation = this.Camera.GlobalBasis.GetRotationQuaternion();
            this._startPosition = this.Camera.GlobalPosition;
            this._startRotation = this.Camera.GlobalBasis.GetRotationQuaternion();
            this._targetPosition = this.CameraLure.GlobalPosition;
            this._targetRotation = this.CameraLure.GlobalBasis.GetRotationQuaternion();

            this.CameraLure.DurationChanged += this.OnCameraLureDurationChanged;
            this.OnCameraLureDurationChanged(this.CameraLure.Duration);
        }

        private void OnCameraLureDurationChanged(float duration) =>
            this._duration = duration;

        public override void _PhysicsProcess(double delta)
        {
            base._PhysicsProcess(delta);

            if (this._phase == EPhase.GoingToTarget)
            {
                var lureRotation = this.CameraLure.GlobalBasis.GetRotationQuaternion();
                if (!this._targetPosition.IsEqualApprox(this.CameraLure.GlobalPosition) || !this._targetRotation.IsEqualApprox(lureRotation))
                {
                    this._elapsed = 0f;
                    this._startPosition = this.Camera.GlobalPosition;
                    this._startRotation = this.Camera.GlobalBasis.GetRotationQuaternion();
                    this._targetPosition = this.CameraLure.GlobalPosition;
                    this._targetRotation = lureRotation;
                }
            }

            if (this._elapsed >= this._duration)
            {
                if (this._phase == EPhase.ReturningToOrigin)
                    base.GetParent().RemoveChild(this);

                return;
            }

            this._elapsed = Mathf.Min(this._elapsed + (float)delta, this._duration);
            var weight = this._elapsed / this._duration;

            this.Camera.GlobalPosition = this._startPosition.Lerp(this._targetPosition, weight);
            this.Camera.GlobalBasis = new Basis(this._startRotation.Slerp(this._targetRotation, weight));
        }

        private void OnCameraLureTreeExiting()
        {
            if (this._phase == EPhase.ReturningToOrigin)
                return;

            this.OnCameraLureDurationChanged(this.CameraLure.Duration);
            this.CameraLure.DurationChanged -= this.OnCameraLureDurationChanged;

            this._targetRotation = this._originRotation;
            this._targetPosition = this._originPosition;
            this._startRotation = this.Camera.GlobalBasis.GetRotationQuaternion();
            this._startPosition = this.Camera.GlobalPosition;
            this._originRotation = Quaternion.Identity;
            this._originPosition = Vector3.Zero;
            this._elapsed = 0f;
            this._phase = EPhase.ReturningToOrigin;
        }

        private void OnCameraTreeExiting() =>
            Callable.From(() => base.GetParent()?.RemoveChild(this)).CallDeferred();

        public override void _ExitTree()
        {
            this.OnCameraLureTreeExiting();
            this.CameraLure.TreeExiting -= this.OnCameraLureTreeExiting;
            this.CameraLure.TreeEntered -= this.OnCameraLureTreeEntered;

            this.OnCameraTreeExiting();
            this.Camera.TreeExiting -= this.OnCameraTreeExiting;

            this._targetRotation = Quaternion.Identity;
            this._targetPosition = Vector3.Zero;
            this._startRotation = Quaternion.Identity;
            this._startPosition = Vector3.Zero;
            this._originRotation = Quaternion.Identity;
            this._originPosition = Vector3.Zero;
            this._elapsed = 0f;
            this._duration = 0f;
            this._phase = EPhase.None;

            base._ExitTree();
        }

        private enum EPhase
        {
            None,
            GoingToTarget,
            ReturningToOrigin,
        }
    }
}