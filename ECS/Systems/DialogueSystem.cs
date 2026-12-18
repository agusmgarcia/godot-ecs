using Godot;
using ECS.Components;
using ECS.Utils;
using ECS.Interfaces;

namespace ECS.Systems;

/// <summary>
/// Scene-level system that creates and routes conversations between nodes.
/// </summary>
[GlobalClass]
public partial class DialogueSystem : Node
{
    /// <summary>
    /// Fired when a new Dialogue is added and tracking begins.
    /// </summary>
    public event Action<IDialogue>? DialogueStarted;

    /// <summary>
    /// Fired when a Dialogue is removed and tracking ends.
    /// </summary>
    public event Action<IDialogue>? DialogueFinished;

    /// <summary>
    /// All currently active Dialogues managed by this system.
    /// </summary>
    public IReadOnlyCollection<IDialogue> Dialogues =>
        this._dialogues;

    private readonly Queue<Dialogue> _pendingDialogues = [];
    private readonly HashSet<Dialogue> _dialogues = [];
    private readonly Dictionary<IDialogable, IDialogue> _speakers = [];
    private readonly Dictionary<IDialogable, IDialogue> _listeners = [];

    private uint _identifier;

    /// <summary>
    /// Attempts to start a conversation between initiator and targets.
    /// </summary>
    public void StartDialogue(Resource resource, string dialogueId, IDialogable initiator, params IReadOnlyCollection<IDialogable> targets)
    {
        var dialogueLine = this.ResolveDialogueLine(resource, dialogueId, initiator, targets);
        if (dialogueLine == null)
            return;

        var dialogue = new Dialogue
        {
            Line = dialogueLine,
            Initiator = initiator,
            Resource = resource,
            Targets = targets,
        };

        this._pendingDialogues.Enqueue(dialogue);
    }

    /// <summary>
    /// Resolves a dialogue line from a resource and ID for the given participants.
    /// </summary>
    protected virtual IDialogueLine? ResolveDialogueLine(Resource resource, string dialogueId, IDialogable initiator, IReadOnlyCollection<IDialogable> targets)
    {
        this.InternalResolveDialogue(resource, dialogueId, initiator, targets);
        return null;
    }

    /// <inheritdoc/>
    public override void _EnterTree()
    {
        base._EnterTree();
        this._identifier = GD.Randi();
    }

    private void OnDialogueLineStarted(IDialogueLine dialogueLine)
    {
        var dialogue = this._dialogues.SingleOrDefault(x => x.Line == dialogueLine);
        if (dialogue == null)
            return;

        if (dialogue.Count != 1)
            return;

        this.DialogueStarted?.Invoke(dialogue);
    }

    /// <inheritdoc/>
    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);

        while (this._pendingDialogues.TryDequeue(out var dialogue))
        {
            this._dialogues.Add(dialogue);
            this.SyncTalkersAndListeners(null, dialogue.Line);
        }

        foreach (var (speaker, dialogue) in this._speakers)
            speaker.Talk(dialogue.Line);

        foreach (var (listener, dialogue) in this._listeners)
            listener.Listen(dialogue.Line);
    }

    private void OnDialogueLineFinished(IDialogueLine dialogueLine, string nextDialogueLine)
    {
        if (dialogueLine.Id == nextDialogueLine)
            return;

        var dialogue = this._dialogues.Single(x => x.Line == dialogueLine);

        if (string.IsNullOrEmpty(nextDialogueLine))
        {
            this._dialogues.Remove(dialogue);
            this.SyncTalkersAndListeners(dialogueLine, null);
            this.DialogueFinished?.Invoke(dialogue);
            return;
        }

        var newDialogueLine = this.ResolveDialogueLine(dialogue.Resource, nextDialogueLine, dialogue.Initiator, dialogue.Targets);
        if (newDialogueLine == null)
        {
            this._dialogues.Remove(dialogue);
            this.SyncTalkersAndListeners(dialogueLine, null);
            this.DialogueFinished?.Invoke(dialogue);
            return;
        }

        dialogue.Line = newDialogueLine;
        this.SyncTalkersAndListeners(dialogueLine, newDialogueLine);
    }

    /// <inheritdoc/>
    public override void _ExitTree()
    {
        this._identifier = 0;
        base._ExitTree();
    }

    private async void InternalResolveDialogue(Resource resource, string dialogueId, IDialogable initiator, IReadOnlyCollection<IDialogable> targets)
    {
        var identifier = this._identifier;

        var rawDialogueLine = await DialogueManager.GetNextDialogueLine(resource, dialogueId);
        if (rawDialogueLine == null)
            return;

        if (identifier != this._identifier)
            return;

        var dialogueLine = new DialogueManagerBalloon.DialogueManagerLine
        {
            Id = rawDialogueLine.Id,
            Listeners = initiator.Name == rawDialogueLine.Character
                ? targets
                : [initiator, .. targets.Where(t => t.Name != rawDialogueLine.Character)],
            Raw = rawDialogueLine,
            Speaker = initiator.Name == rawDialogueLine.Character
                ? initiator
                : targets.Single(t => t.Name == rawDialogueLine.Character),
            Text = rawDialogueLine.Text,
        };

        var dialogue = new Dialogue
        {
            Line = dialogueLine,
            Initiator = initiator,
            Resource = resource,
            Targets = targets,
        };

        this._pendingDialogues.Enqueue(dialogue);
    }

    private void SyncTalkersAndListeners(IDialogueLine? prev, IDialogueLine? next)
    {
        if (prev != null && this._dialogues.All(d => d.Line.Speaker != prev.Speaker))
        {
            prev.Speaker.DialogueLineFinished -= this.OnDialogueLineFinished;
            prev.Speaker.DialogueLineStarted -= this.OnDialogueLineStarted;
        }

        if (next != null && prev?.Speaker != next.Speaker && !this._dialogues.Any(d => d.Line != next && d.Line.Speaker == next.Speaker))
        {
            next.Speaker.DialogueLineStarted += this.OnDialogueLineStarted;
            next.Speaker.DialogueLineFinished += this.OnDialogueLineFinished;
        }

        this._speakers.Clear();
        this._listeners.Clear();

        foreach (var dialogue in this._dialogues)
        {
            var speaker = dialogue.Line.Speaker;
            if (!this._speakers.ContainsKey(speaker))
                this._speakers[speaker] = dialogue;
        }

        foreach (var dialogue in this._dialogues)
        {
            foreach (var listener in dialogue.Line.Listeners)
            {
                if (!this._speakers.ContainsKey(listener) && !this._listeners.ContainsKey(listener))
                    this._listeners[listener] = dialogue;
            }
        }
    }

    private sealed class Dialogue : IDialogue
    {
        public required Resource Resource { get; init; }
        public required IDialogable Initiator { get; init; }
        public required IReadOnlyCollection<IDialogable> Targets { get; init; }
        public required IDialogueLine Line { get; set { field = value; this.Count++; } }
        public int Count { get; private set; }
    }
}
