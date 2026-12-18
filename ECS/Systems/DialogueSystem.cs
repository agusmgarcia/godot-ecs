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
    /// Fired when a new Dialogue node is added and tracking begins.
    /// </summary>
    public event Action<IDialogue>? DialogueStarted;

    /// <summary>
    /// Fired when a Dialogue node is removed and tracking ends.
    /// </summary>
    public event Action<IDialogue>? DialogueEnded;

    /// <summary>
    /// All currently active Dialogue nodes managed by this system.
    /// </summary>
    public IReadOnlyCollection<IDialogue> Dialogues =>
        this._dialogues;

    private readonly HashSet<DialogueManagerDialogue> _dialogues = [];
    private readonly Dictionary<IDialogable, IDialogueLine> _speakers = [];
    private readonly Dictionary<IDialogable, IDialogueLine> _listeners = [];

    /// <summary>
    /// Attempts to start a conversation between initiator and targets.
    /// </summary>
    public async Task StartDialogueAsync(Resource resource, string dialogueId, IDialogable initiator, params IReadOnlyCollection<IDialogable> targets)
    {
        var dialogue = new DialogueManagerDialogue
        {
            Line = await this.ResolveDialogueLineAsync(resource, dialogueId, initiator, targets),
            Initiator = initiator,
            Resource = resource,
            Targets = targets,
        };

        this._dialogues.Add(dialogue);
    }

    /// <summary>
    /// // TODO: document this.
    /// </summary>
    protected virtual async Task<IDialogueLine> ResolveDialogueLineAsync(Resource resource, string dialogueId, IDialogable initiator, IReadOnlyCollection<IDialogable> targets)
    {
        var line = await DialogueManager.GetNextDialogueLine(resource, dialogueId)
            ?? throw new InvalidOperationException(""); // TODO:

        return new DialogueManagerBalloon.DialogueManagerLine
        {
            Id = line.Id,
            Listeners = initiator.Name == line.Character
                ? targets
                : [initiator, .. targets.Where(t => t.Name != line.Character)],
            Raw = line,
            Speaker = initiator.Name == line.Character
                ? initiator
                : targets.Single(t => t.Name == line.Character),
            Text = line.Text,
        };
    }

    private async void OnDialogueLineChangedAsync(IDialogueLine dialogueLine, string nextDialogueLine)
    {
        if (dialogueLine.Id == nextDialogueLine)
            return;

        var dialogue = this._dialogues.Single(x => x.Line == dialogueLine);

        if (!string.IsNullOrEmpty(nextDialogueLine))
            dialogue.Line = await this.ResolveDialogueLineAsync(dialogue.Resource, nextDialogueLine, dialogue.Initiator, dialogue.Targets);
        else
            this._dialogues.Remove(dialogue);

        this._speakers.Clear();
        this._listeners.Clear();

        foreach (var d in this._dialogues)
            this._speakers.TryAdd(d.Line.Speaker, d.Line);

        foreach (var d in this._dialogues)
            foreach (var listener in d.Line.Listeners)
                if (!this._speakers.ContainsKey(listener))
                    this._listeners.TryAdd(listener, d.Line);
    }

    /// <inheritdoc/>
    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);

        foreach (var (talker, line) in this._speakers)
            talker.Talk(line);

        foreach (var (listener, line) in this._listeners)
            listener.Listen(line);
    }

    private sealed class DialogueManagerDialogue : IDialogue
    {
        public required Resource Resource { get; init; }
        public required IDialogable Initiator { get; init; }
        public required IReadOnlyCollection<IDialogable> Targets { get; init; }
        public required IDialogueLine Line { get; set; }
    }
}
