using Godot;
using System.Reflection;

namespace ECS.Utils;

/// <summary>
/// Reflection-based static wrapper around DialogueManager from the addon.
/// </summary>
internal static class DialogueManagerWrapper
{
    /// <summary>
    /// Emitted when a dialogue balloon is created and dialogue starts.
    /// </summary>
    public static event Action<Resource>? DialogueStarted
    {
        add => DialogueManagerWrapper._dialogueManager.DialogueStarted += value;
        remove => DialogueManagerWrapper._dialogueManager.DialogueStarted -= value;
    }

    /// <summary>
    /// Emitted when a cue is encountered while traversing dialogue, usually when jumping from a goto line.
    /// </summary>
    public static event Action<string>? PassedCue
    {
        add => DialogueManagerWrapper._dialogueManager.PassedCue += value;
        remove => DialogueManagerWrapper._dialogueManager.PassedCue -= value;
    }

    /// <summary>
    /// Emitted when a line of dialogue is encountered.
    /// </summary>
    public static event Action<DialogueLineWrapper>? GotDialogue
    {
        add => DialogueManagerWrapper._dialogueManager.GotDialogue += value;
        remove => DialogueManagerWrapper._dialogueManager.GotDialogue -= value;
    }

    /// <summary>
    /// Emitted when some dialogue has reached the end.
    /// </summary>
    public static event Action<Resource>? DialogueEnded
    {
        add => DialogueManagerWrapper._dialogueManager.DialogueEnded += value;
        remove => DialogueManagerWrapper._dialogueManager.DialogueEnded -= value;
    }

    /// <summary>
    /// Gets the singleton GodotObject instance of DialogueManager.
    /// </summary>
    public static GodotObject Instance =>
        DialogueManagerWrapper._dialogueManager.Instance;

    private static readonly DialogueResponseClassProxy _dialogueResponse;
    private static readonly DialogueLineClassProxy _dialogueLine;
    private static readonly DialogueManagerClassProxy _dialogueManager;

    /// <summary>
    /// Resolves all required members of DialogueManager via reflection.
    /// </summary>
    static DialogueManagerWrapper()
    {
        DialogueManagerWrapper._dialogueResponse = new();
        DialogueManagerWrapper._dialogueLine = new(DialogueManagerWrapper._dialogueResponse);
        DialogueManagerWrapper._dialogueManager = new(DialogueManagerWrapper._dialogueLine);
    }

    /// <summary>
    /// Show the configured dialogue balloon
    /// </summary>
    public static Node ShowDialogueBalloon(Resource resource, string key = "", IReadOnlyCollection<Variant>? extraGameStates = null) =>
        DialogueManagerWrapper._dialogueManager.ShowDialogueBalloon(resource, key, extraGameStates);

    /// <summary>
    /// Step through lines and run any mutations until we either hit some dialogue or the end of the conversation.
    /// </summary>
    public static Task<DialogueLineWrapper?> GetNextDialogueLine(Resource resource, string key = "", IReadOnlyCollection<Variant>? extraGameStates = null) =>
        DialogueManagerWrapper._dialogueManager.GetNextDialogueLine(resource, key, extraGameStates);

    private sealed class DialogueManagerClassProxy : ClassProxy
    {
        public event Action<Resource>? DialogueStarted
        {
            add => this._dialogueStarted.AddEventHandler(null, value);
            remove => this._dialogueStarted.RemoveEventHandler(null, value);
        }

        public event Action<string>? PassedCue
        {
            add => this._passedCue.AddEventHandler(null, value);
            remove => this._passedCue.RemoveEventHandler(null, value);
        }

        public event Action<DialogueLineWrapper>? GotDialogue
        {
            add => this._gotDialogue.AddEventHandler(null, value);
            remove => this._gotDialogue.RemoveEventHandler(null, value);
        }

        public event Action<Resource>? DialogueEnded
        {
            add => this._dialogueEnded.AddEventHandler(null, value);
            remove => this._dialogueEnded.RemoveEventHandler(null, value);
        }

        public GodotObject Instance =>
            this._instance.GetValue(null);

        private readonly DialogueLineClassProxy _dialogueLine;
        private readonly ClassProxy.EventProxy<Resource> _dialogueStarted;
        private readonly ClassProxy.EventProxy<string> _passedCue;
        private readonly ClassProxy.EventProxy<DialogueLineWrapper> _gotDialogue;
        private readonly ClassProxy.EventProxy<Resource> _dialogueEnded;
        private readonly ClassProxy.PropertyProxy<GodotObject> _instance;
        private readonly ClassProxy.MethodProxy<Node> _showDialogueBalloon;
        private readonly ClassProxy.MethodProxy<object?> _getNextDialogueLine;

        public DialogueManagerClassProxy(DialogueLineClassProxy dialogueLine)
            : base(Assembly.GetExecutingAssembly(), "DialogueManagerRuntime.DialogueManager")
        {
            this._dialogueLine = dialogueLine;
            this._dialogueStarted = new(base.Type, "DialogueStarted");
            this._passedCue = new(base.Type, "PassedCue");
            this._gotDialogue = new(base.Type, "GotDialogue", (args) => this._dialogueLine.Convert(args)!.Value);
            this._dialogueEnded = new(base.Type, "DialogueEnded");
            this._instance = new(base.Type, "Instance");
            this._showDialogueBalloon = new(base.Type, "ShowDialogueBalloon");
            this._getNextDialogueLine = new(base.Type, "GetNextDialogueLine");
        }

        public Node ShowDialogueBalloon(Resource resource, string key = "", IReadOnlyCollection<Variant>? extraGameStates = null) =>
            this._showDialogueBalloon.Execute(null, resource, key, extraGameStates);

        public async Task<DialogueLineWrapper?> GetNextDialogueLine(Resource resource, string key = "", IReadOnlyCollection<Variant>? extraGameStates = null) =>
            this._dialogueLine.Convert(await this._getNextDialogueLine.ExecuteAsync(null, resource, key, extraGameStates, 0));
    }

    /// <summary>
    /// Typed snapshot of a DialogueManager dialogue line for use in ECS.
    /// </summary>
    public readonly struct DialogueLineWrapper
    {
        /// <summary>
        /// The character name that is saying this line.
        /// </summary>
        public required string Character { get; init; }

        /// <summary>
        /// The dialogue being spoken.
        /// </summary>
        public required string Text { get; init; }

        /// <summary>
        /// The next line ID after this line.
        /// </summary>
        public required string NextId { get; init; }

        /// <summary>
        /// A list of responses attached to this line of dialogue.
        /// </summary>
        public required IReadOnlyCollection<DialogueResponseWrapper> Responses { get; init; }

        /// <summary>
        /// A list of any extra game states to check when resolving variables and mutations.
        /// </summary>
        public required IReadOnlyCollection<Variant> ExtraGameStates { get; init; }
    }

    private sealed class DialogueLineClassProxy : ClassProxy
    {
        private readonly DialogueResponseClassProxy _dialogueResponse;
        private readonly ClassProxy.PropertyProxy<string> _character;
        private readonly ClassProxy.PropertyProxy<IReadOnlyCollection<Variant>> _extraGameStates;
        private readonly ClassProxy.PropertyProxy<string> _nextId;
        private readonly ClassProxy.PropertyProxy<IReadOnlyCollection<object>> _responses;
        private readonly ClassProxy.PropertyProxy<string> _text;

        public DialogueLineClassProxy(DialogueResponseClassProxy dialogueResponse)
            : base(Assembly.GetExecutingAssembly(), "DialogueManagerRuntime.DialogueLine")
        {
            this._dialogueResponse = dialogueResponse;
            this._character = new(base.Type, "Character");
            this._extraGameStates = new(base.Type, "ExtraGameStates");
            this._nextId = new(base.Type, "NextId");
            this._responses = new(base.Type, "Responses");
            this._text = new(base.Type, "Text");
        }

        public DialogueLineWrapper? Convert(object? dialogueLine) =>
            dialogueLine != null
                ? new()
                {
                    Character = this._character.GetValue(dialogueLine),
                    ExtraGameStates = this._extraGameStates.GetValue(dialogueLine),
                    NextId = this._nextId.GetValue(dialogueLine),
                    Responses = this._responses.GetValue(dialogueLine)
                        .Select(this._dialogueResponse.Convert)
                        .ToArray(),
                    Text = this._text.GetValue(dialogueLine),
                }
                : null;
    }

    /// <summary>
    /// Typed snapshot of a DialogueManager response option for use in ECS.
    /// </summary>
    public readonly struct DialogueResponseWrapper
    {
        /// <summary>
        /// The ID of this response
        /// </summary>
        public required string NextId { get; init; }

        /// <summary>
        /// <c>true</c> if the condition of this line was met.
        /// </summary>
        public required bool IsAllowed { get; init; }
    }

    private sealed class DialogueResponseClassProxy : ClassProxy
    {
        private readonly ClassProxy.PropertyProxy<bool> _isAllowed;
        private readonly ClassProxy.PropertyProxy<string> _nextId;

        public DialogueResponseClassProxy()
            : base(Assembly.GetExecutingAssembly(), "DialogueManagerRuntime.DialogueResponse")
        {
            this._isAllowed = new(base.Type, "IsAllowed");
            this._nextId = new(base.Type, "NextId");
        }

        public DialogueResponseWrapper Convert(object dialogueResponse) =>
            new()
            {
                IsAllowed = this._isAllowed.GetValue(dialogueResponse),
                NextId = this._nextId.GetValue(dialogueResponse),
            };
    }
}