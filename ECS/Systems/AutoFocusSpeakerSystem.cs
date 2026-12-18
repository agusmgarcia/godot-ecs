using Godot;
using ECS.Components;
using ECS.Interfaces;
using ECS.Utils;

namespace ECS.Systems;

/// <summary>
/// System that moves the active camera toward dialogue speakers and back.
/// </summary>
[GlobalClass]
public partial class AutoFocusSpeakerSystem : Node
{
    /// <summary>
    /// Travel time in seconds to reach the focal point and to return from it.
    /// </summary>
    [Export(PropertyHint.Range, "0,100,or_greater,hide_control,suffix:s")]
    public float Duration { get; private set; }

    private readonly HashSet<Main> _mains = [];
    private readonly HashSet<Height> _heights = [];
    private readonly Dictionary<IDialogue, CameraLureWithOwner> _cameraLures = [];

    private DialogueSystem? _dialogueSystem;

    /// <summary>
    /// Creates a system bound to sibling entity mains and the dialogue system.
    /// </summary>
    public AutoFocusSpeakerSystem()
    {
        this.TrackSiblings<Main>(
            this.OnMainTracked,
            this.OnMainUntracked);

        this.TrackSiblings<Height>(
            this.OnHeightTracked,
            this.OnHeightUntracked);

        this.TrackSiblings<DialogueSystem>(
           this.OnDialogueSystemTracked,
           this.OnDialogueSystemUntracked,
           unique: true);
    }

    /// <summary>
    /// Returns the entity node that should own the camera lure, or null to skip lure creation.
    /// </summary>
    protected virtual Node3D? ResolveLureOwner(IDialogue dialogue) =>
        this._mains
            .SingleOrDefault(main => dialogue.Initiator == main.Owner
                || dialogue.Targets.Any(target => target == main.Owner))
            ?.Owner as Node3D;

    /// <summary>
    /// Returns the local-space position the camera lure should be placed at.
    /// </summary>
    protected virtual Vector3 ResolveLurePosition(IDialogue dialogue, Node3D owner)
    {
        var height = this._heights.SingleOrDefault(h => h.Owner == owner);
        return new Vector3(-0.5f, (height?.Value ?? 0) * 0.85f / 2f, -0.75f);
    }

    /// <summary>
    /// Returns the local-space Euler rotation the camera lure should have.
    /// </summary>
    protected virtual Vector3 ResolveLureRotation(IDialogue dialogue, Node3D owner)
    {
        var target = dialogue.Initiator == owner
            ? dialogue.Targets.ElementAt(0) as Node3D
            : dialogue.Initiator as Node3D;

        if (target == null)
            return Vector3.Zero;

        var direction = (target.GlobalPosition - owner.ToGlobal(this.ResolveLurePosition(dialogue, owner))).Normalized();
        if (direction.IsZeroApprox())
            return Vector3.Zero;

        return (owner.GlobalBasis.Inverse() * Basis.LookingAt(direction)).GetEuler();
    }

    private void OnMainTracked(Main main) =>
        this._mains.Add(main);

    private void OnHeightTracked(Height height) =>
        this._heights.Add(height);

    private void OnDialogueSystemTracked(DialogueSystem dialogueSystem)
    {
        this._dialogueSystem = dialogueSystem;
        this._dialogueSystem.DialogueFinished += this.OnDialogueEnded;
        this._dialogueSystem.DialogueStarted += this.OnDialogueStarted;
        foreach (var dialogue in this._dialogueSystem.Dialogues)
            this.OnDialogueStarted(dialogue);
    }

    private void OnDialogueStarted(IDialogue dialogue)
    {
        var owner = this.ResolveLureOwner(dialogue);
        if (owner == null)
            return;

        var lure = ElementsPool.GetOrCreate<CameraLureWithOwner>();
        lure.Duration = this.Duration;
        lure.Position = this.ResolveLurePosition(dialogue, owner);
        lure.Rotation = this.ResolveLureRotation(dialogue, owner);
        owner.AddChild(lure);

        this._cameraLures[dialogue] = lure;
    }

    private void OnDialogueEnded(IDialogue dialogue)
    {
        if (!this._cameraLures.TryGetValue(dialogue, out var lure))
            return;

        this._cameraLures.Remove(dialogue);

        Callable.From(() =>
        {
            lure.GetParent()?.RemoveChild(lure);
            lure.Rotation = Vector3.Zero;
            lure.Position = Vector3.Zero;
            lure.Duration = 0;
            ElementsPool.Set(lure);
        }).CallDeferred();
    }

    private void OnDialogueSystemUntracked(DialogueSystem dialogueSystem)
    {
        foreach (var dialogue in this._dialogueSystem?.Dialogues ?? [])
            this.OnDialogueEnded(dialogue);
        this._dialogueSystem?.DialogueFinished -= this.OnDialogueEnded;
        this._dialogueSystem?.DialogueStarted -= this.OnDialogueStarted;
        this._dialogueSystem = null;
    }

    private void OnHeightUntracked(Height height) =>
        this._heights.Remove(height);

    private void OnMainUntracked(Main main) =>
        this._mains.Remove(main);

    private sealed partial class CameraLureWithOwner : CameraLure
    {
        public override void _EnterTree()
        {
            base._EnterTree();

            base.Owner = base.GetParent();
        }

        public override void _ExitTree()
        {
            base.Owner = null;

            base._ExitTree();
        }
    }
}