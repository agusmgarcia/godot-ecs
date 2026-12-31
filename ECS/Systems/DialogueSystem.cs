using Godot;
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

    private readonly HashSet<Dialogue> _dialogues = [];
    private readonly Dictionary<IDialogable, IDialogue> _speakers = [];
    private readonly Dictionary<IDialogable, IDialogue> _listeners = [];

    private uint _identifier;

    /// <summary>
    /// Attempts to start a conversation between initiator and targets.
    /// </summary>
    public void StartDialogue(Resource resource, string dialogueId, IDialogable initiator, params IReadOnlyCollection<IDialogable> targets)
    {
        var dialogue = new Dialogue
        {
            Line = null,
            Initiator = initiator,
            Resource = resource,
            Targets = targets,
        };

        var dialogueLine = this.ResolveDialogueLine(dialogue, dialogueId);
        if (dialogueLine == null)
            return;

        dialogue.Line = dialogueLine;
        this._dialogues.Add(dialogue);
        this.SyncTalkersAndListeners(null, dialogue.Line);
    }

    /// <summary>
    /// Resolves a dialogue line from a resource and ID for the given participants.
    /// </summary>
    protected virtual IDialogueLine? ResolveDialogueLine(IDialogue dialogue, string dialogueId)
    {
        this.InternalResolveDialogue(dialogue, dialogueId);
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

        foreach (var (speaker, dialogue) in this._speakers)
            speaker.Talk(dialogue);

        foreach (var (listener, dialogue) in this._listeners)
            listener.Listen(dialogue);
    }

    private void OnDialogueLineFinished(IDialogueLine dialogueLine, string nextDialogueLine)
    {
        if (dialogueLine.Id == nextDialogueLine)
            return;

        var dialogue = this._dialogues.Single(x => x.Line == dialogueLine);

        if (string.IsNullOrEmpty(nextDialogueLine))
        {
            dialogue.Line = null;
            this._dialogues.Remove(dialogue);
            this.SyncTalkersAndListeners(dialogueLine, null);
            this.DialogueFinished?.Invoke(dialogue);
            return;
        }

        var newDialogueLine = this.ResolveDialogueLine(dialogue, nextDialogueLine);
        if (newDialogueLine != null)
        {
            dialogue.Line = newDialogueLine;
            this.SyncTalkersAndListeners(dialogueLine, newDialogueLine);
            return;
        }
    }

    /// <inheritdoc/>
    public override void _ExitTree()
    {
        this._identifier = 0;
        base._ExitTree();
    }

    private async void InternalResolveDialogue(IDialogue rawDialogue, string dialogueId)
    {
        if (rawDialogue is not Dialogue dialogue)
            return;

        var identifier = this._identifier;

        var rawDialogueLine = await DialogueManager.GetNextDialogueLine(dialogue.Resource, dialogueId);

        if (identifier != this._identifier)
            return;

        if (rawDialogueLine == null)
            return;

        var dialogueLine = new DialogueLine
        {
            Id = rawDialogueLine.Id,
            Listeners = dialogue.Initiator.Name == rawDialogueLine.Character
                ? dialogue.Targets
                : [dialogue.Initiator, .. dialogue.Targets.Where(t => t.Name != rawDialogueLine.Character)],
            NextId = rawDialogueLine.NextId,
            Responses = [.. rawDialogueLine.Responses.Select(x => new DialogueResponse
            {
                Id = x.NextId,
            })],
            Speaker = dialogue.Initiator.Name == rawDialogueLine.Character
                ? dialogue.Initiator
                : dialogue.Targets.Single(t => t.Name == rawDialogueLine.Character),
            Text = rawDialogueLine.Text,
        };

        if (!this._dialogues.Contains(dialogue))
        {
            dialogue.Line = dialogueLine;
            this._dialogues.Add(dialogue);
            this.SyncTalkersAndListeners(null, dialogueLine);
            return;
        }

        var prevDialogueLine = dialogue.Line;
        dialogue.Line = dialogueLine;
        this.SyncTalkersAndListeners(prevDialogueLine, dialogueLine);
    }

    private void SyncTalkersAndListeners(IDialogueLine? prev, IDialogueLine? next)
    {
        if (prev != null && this._dialogues.All(d => d.Line?.Speaker != prev.Speaker))
        {
            prev.Speaker.DialogueLineFinished -= this.OnDialogueLineFinished;
            prev.Speaker.DialogueLineStarted -= this.OnDialogueLineStarted;
        }

        if (next != null && prev?.Speaker != next.Speaker && !this._dialogues.Any(d => d.Line != next && d.Line?.Speaker == next.Speaker))
        {
            next.Speaker.DialogueLineStarted += this.OnDialogueLineStarted;
            next.Speaker.DialogueLineFinished += this.OnDialogueLineFinished;
        }

        this._speakers.Clear();
        this._listeners.Clear();

        foreach (var dialogue in this._dialogues)
        {
            var speaker = dialogue.Line?.Speaker;
            if (speaker != null && !this._speakers.ContainsKey(speaker))
                this._speakers[speaker] = dialogue;
        }

        foreach (var dialogue in this._dialogues)
        {
            foreach (var listener in dialogue.Line?.Listeners ?? [])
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
        public required IDialogueLine? Line
        {
            get;
            set
            {
                if (value != null && field != value)
                    this.Count++;
                field = value;
            }
        }
        public int Count { get; private set; }
    }

    private sealed class DialogueLine : IDialogueLine
    {
        public required string Id { get; init; }
        public required string Text { get; init; }
        public required string NextId { get; init; }
        public required IDialogable Speaker { get; init; }
        public required IReadOnlyCollection<IDialogable> Listeners { get; init; }
        public required IReadOnlyCollection<IDialogueResponse> Responses { get; init; }
    }

    private sealed class DialogueResponse : IDialogueResponse
    {
        public required string Id { get; init; }
    }
}
