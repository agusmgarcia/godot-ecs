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
        private Vector3 _originRotation;
        private Vector3 _startPosition;
        private Vector3 _startRotation;
        private Vector3 _targetPosition;
        private Vector3 _targetRotation;

        public override void _EnterTree()
        {
            base._EnterTree();

            this._phase = EPhase.GoingToTarget;
            this._duration = 0f;
            this._elapsed = 0f;
            this._originPosition = this.Camera.GlobalPosition;
            this._originRotation = this.Camera.GlobalRotation;
            this._startPosition = this.Camera.GlobalPosition;
            this._startRotation = this.Camera.GlobalRotation;
            this._targetPosition = this.CameraLure.GlobalPosition;
            this._targetRotation = this.CameraLure.GlobalRotation;

            this.Camera.TreeExited += this.OnCameraTreeExiting;

            this.CameraLure.DurationChanged += this.OnCameraLureDurationChanged;
            this.OnCameraLureDurationChanged(this.CameraLure.Duration);

            this.CameraLure.TreeExiting += this.OnCameraLureExiting;
        }

        private void OnCameraLureDurationChanged(float duration) =>
            this._duration = duration;

        public override void _PhysicsProcess(double delta)
        {
            base._PhysicsProcess(delta);

            if (this._phase == EPhase.GoingToTarget)
            {
                if (!this._targetPosition.IsEqualApprox(this.CameraLure.GlobalPosition) || !this._targetRotation.IsEqualApprox(this.CameraLure.GlobalRotation))
                {
                    this._elapsed = 0f;
                    this._startPosition = this.Camera.GlobalPosition;
                    this._startRotation = this.Camera.GlobalRotation;
                    this._targetPosition = this.CameraLure.GlobalPosition;
                    this._targetRotation = this.CameraLure.GlobalRotation;
                }
            }

            if (this._elapsed >= this._duration)
            {
                if (this._phase == EPhase.ReturningToOrigin)
                    Callable.From(() => base.GetParent().RemoveChild(this)).CallDeferred();

                return;
            }

            this._elapsed = Mathf.Min(this._elapsed + (float)delta, this._duration);
            var weight = this._elapsed / this._duration;

            this.Camera.GlobalPosition = this._startPosition.Lerp(this._targetPosition, weight);
            this.Camera.GlobalRotation = this._startRotation.Slerp(this._targetRotation, weight);
        }

        private void OnCameraLureExiting()
        {
            if (this._phase == EPhase.ReturningToOrigin)
                return;

            this._phase = EPhase.ReturningToOrigin;
            this._elapsed = 0f;
            this._startPosition = this.Camera.GlobalPosition;
            this._startRotation = this.Camera.GlobalRotation;
            this._targetPosition = this._originPosition;
            this._targetRotation = this._originRotation;
        }

        private void OnCameraTreeExiting() =>
            Callable.From(() => base.GetParent().RemoveChild(this)).CallDeferred();

        public override void _ExitTree()
        {
            this.OnCameraLureExiting();
            this.CameraLure.TreeExiting -= this.OnCameraLureExiting;

            this.OnCameraLureDurationChanged(this.CameraLure.Duration);
            this.CameraLure.DurationChanged -= this.OnCameraLureDurationChanged;

            this.OnCameraTreeExiting();
            this.Camera.TreeExited -= this.OnCameraTreeExiting;

            this._targetRotation = Vector3.Zero;
            this._targetPosition = Vector3.Zero;
            this._startRotation = Vector3.Zero;
            this._startPosition = Vector3.Zero;
            this._originRotation = Vector3.Zero;
            this._originPosition = Vector3.Zero;
            this._elapsed = 0f;
            this._duration = 0f;
            this._phase = EPhase.GoingToTarget;

            base._ExitTree();
        }

        private enum EPhase
        {
            GoingToTarget,
            ReturningToOrigin,
        }
    }
}