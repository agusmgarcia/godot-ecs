using ECS.Utils;
using Godot;

namespace ECS.Components;

/// <summary>
/// Dialogue driven by the DialogueManager balloon UI requiring player input.
/// </summary>
public partial class InteractiveDialogue : DialogueManagerDialogue
{
    private Node? _balloon;

    /// <inheritdoc/>
    public override void _EnterTree()
    {
        base._EnterTree();

        DialogueManager.GotDialogue += this.OnGotDialogue;
        DialogueManager.DialogueEnded += this.OnDialogueEnded;

        this._balloon = null;
        this._balloon = DialogueManager.ShowDialogueBalloon(base.Resource, "", new Godot.Collections.Array<Variant>() { base.Resource });
    }

    private void OnGotDialogue(DialogueLine line)
    {
        if (!line.ExtraGameStates.Contains(base.Resource))
            return;

        base.CurrentLine = new(line, base.Initiator, base.Targets);
    }

    private void OnDialogueEnded(Resource resource)
    {
        if (resource != base.Resource)
            return;

        base.CurrentLine = null;
    }

    /// <inheritdoc/>
    public override void _ExitTree()
    {
        this._balloon?.QueueFree();
        this._balloon = null;

        DialogueManager.DialogueEnded -= this.OnDialogueEnded;
        DialogueManager.GotDialogue -= this.OnGotDialogue;

        base._ExitTree();
    }
}