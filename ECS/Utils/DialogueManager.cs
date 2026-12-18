using Godot;
using System.Reflection;

namespace ECS.Utils;

/// <summary>
/// Reflection-based wrapper around DialogueManager from the addon.
/// </summary>
internal sealed class DialogueManager(RefCounted instance) : ClassProxy<RefCounted>(instance)
{
    /// <summary>
    /// Emitted when a dialogue balloon is created and dialogue starts.
    /// </summary>
    public static event Action<Resource>? DialogueStarted
    {
        add => DialogueManager._DIALOGUE_STARTED.AddEventHandler(null, value);
        remove => DialogueManager._DIALOGUE_STARTED.RemoveEventHandler(null, value);
    }

    /// <summary>
    /// Emitted when a cue is encountered while traversing dialogue, usually when jumping from a goto line.
    /// </summary>
    public static event Action<string>? PassedCue
    {
        add => DialogueManager._PASSED_CUE.AddEventHandler(null, value);
        remove => DialogueManager._PASSED_CUE.RemoveEventHandler(null, value);
    }

    /// <summary>
    /// Emitted when a line of dialogue is encountered.
    /// </summary>
    public static event Action<DialogueLine>? GotDialogue
    {
        add => DialogueManager._GOT_DIALOGUE.AddEventHandler(null, value);
        remove => DialogueManager._GOT_DIALOGUE.RemoveEventHandler(null, value);
    }

    /// <summary>
    /// Emitted when some dialogue has reached the end.
    /// </summary>
    public static event Action<Resource>? DialogueEnded
    {
        add => DialogueManager._DIALOGUE_ENDED.AddEventHandler(null, value);
        remove => DialogueManager._DIALOGUE_ENDED.RemoveEventHandler(null, value);
    }

    /// <summary>
    /// Gets the singleton GodotObject instance of DialogueManager.
    /// </summary>
    public new static GodotObject Instance =>
        DialogueManager._INSTANCE.GetValue(null);

    private static readonly EventProxy<Resource> _DIALOGUE_STARTED;
    private static readonly EventProxy<string> _PASSED_CUE;
    private static readonly EventProxy<DialogueLine> _GOT_DIALOGUE;
    private static readonly EventProxy<Resource> _DIALOGUE_ENDED;
    private static readonly PropertyProxy<GodotObject> _INSTANCE;
    private static readonly MethodProxy<Node> _SHOW_DIALOGUE_BALLOON;
    private static readonly MethodProxy<object?> _GET_NEXT_DIALOGUE_LINE;

    /// <summary>
    /// Initialises the static members bound to the addon's DialogueManager type.
    /// </summary>
    static DialogueManager()
    {
        var type = Assembly.GetExecutingAssembly().GetType("DialogueManagerRuntime.DialogueManager")
            ?? throw new InvalidOperationException("DialogueManagerRuntime.DialogueManager type not found");

        DialogueManager._DIALOGUE_STARTED = new(type, nameof(DialogueManager.DialogueStarted));
        DialogueManager._PASSED_CUE = new(type, nameof(DialogueManager.PassedCue));
        DialogueManager._GOT_DIALOGUE = new(type, nameof(DialogueManager.GotDialogue), (args) => new((RefCounted)args));
        DialogueManager._DIALOGUE_ENDED = new(type, nameof(DialogueManager.DialogueEnded));
        DialogueManager._INSTANCE = new(type, nameof(DialogueManager.Instance));
        DialogueManager._SHOW_DIALOGUE_BALLOON = new(type, nameof(DialogueManager.ShowDialogueBalloon));
        DialogueManager._GET_NEXT_DIALOGUE_LINE = new(type, nameof(DialogueManager.GetNextDialogueLine));
    }

    /// <summary>
    /// Show the configured dialogue balloon
    /// </summary>
    public static Node ShowDialogueBalloon(Resource resource, string key = "", IReadOnlyCollection<Variant>? extraGameStates = null) =>
        DialogueManager._SHOW_DIALOGUE_BALLOON.Execute(null, resource, key, extraGameStates);

    /// <summary>
    /// Returns the next dialogue line, or null when the conversation is over.
    /// </summary>
    public static async Task<DialogueLine?> GetNextDialogueLine(Resource resource, string key = "", IReadOnlyCollection<Variant>? extraGameStates = null)
    {
        var result = (RefCounted?)await DialogueManager._GET_NEXT_DIALOGUE_LINE.ExecuteAsync(null, resource, key, extraGameStates, 0);
        if (result == null)
            return null;

        return new(result);
    }
}

/// <summary>
/// Typed snapshot of a DialogueManager dialogue line for use in ECS.
/// </summary>
internal sealed class DialogueLine : ClassProxy<RefCounted>
{
    /// <summary>
    /// The ID of this line
    /// </summary>
    public string Id =>
        this._id.GetValue(base.Instance);

    /// <summary>
    /// The character name that is saying this line.
    /// </summary>
    public string Character =>
        this._character.GetValue(base.Instance);

    /// <summary>
    /// The dialogue being spoken.
    /// </summary>
    public string Text =>
        this._text.GetValue(base.Instance);

    /// <summary>
    /// The next line ID after this line.
    /// </summary>
    public string NextId =>
        this._nextId.GetValue(base.Instance);

    /// <summary>
    /// A list of responses attached to this line of dialogue.
    /// </summary>
    public IReadOnlyCollection<DialogueResponse> Responses
    {
        get
        {
            var target = this._responses.GetValue(base.Instance);

            if (this._responsesCache.TryGetValue(target, out var response))
                return response;

            this._responsesCache.Clear();
            return this._responsesCache[target] = [.. target.Select(x => new DialogueResponse((RefCounted)x))];
        }
    }

    /// <summary>
    /// A list of any extra game states to check when resolving variables and mutations.
    /// </summary>
    public IReadOnlyCollection<Variant> ExtraGameStates =>
        this._extraGameStates.GetValue(base.Instance);

    private readonly PropertyProxy<string> _id;
    private readonly PropertyProxy<string> _character;
    private readonly PropertyProxy<IReadOnlyCollection<Variant>> _extraGameStates;
    private readonly PropertyProxy<string> _nextId;
    private readonly PropertyProxy<IReadOnlyCollection<object>> _responses;
    private readonly Dictionary<object, IReadOnlyCollection<DialogueResponse>> _responsesCache = [];
    private readonly PropertyProxy<string> _text;

    /// <summary>
    /// Creates a typed snapshot bound to the given addon dialogue line instance.
    /// </summary>
    public DialogueLine(RefCounted instance)
        : base(instance)
    {
        this._id = new(base.Type, nameof(this.Id));
        this._character = new(base.Type, nameof(this.Character));
        this._extraGameStates = new(base.Type, nameof(this.ExtraGameStates));
        this._nextId = new(base.Type, nameof(this.NextId));
        this._responses = new(base.Type, nameof(this.Responses));
        this._text = new(base.Type, nameof(this.Text));
    }
}

/// <summary>
/// Typed snapshot of a DialogueManager response option for use in ECS.
/// </summary>
internal sealed class DialogueResponse : ClassProxy<RefCounted>
{
    /// <summary>
    /// The ID of this response
    /// </summary>
    public string NextId =>
        this._nextId.GetValue(base.Instance);

    /// <summary>
    /// <c>true</c> if the condition of this line was met.
    /// </summary>
    public bool IsAllowed =>
        this._isAllowed.GetValue(base.Instance);

    private readonly PropertyProxy<string> _nextId;
    private readonly PropertyProxy<bool> _isAllowed;

    /// <summary>
    /// Creates a typed snapshot bound to the given addon dialogue response instance.
    /// </summary>
    public DialogueResponse(RefCounted instance)
        : base(instance)
    {
        this._nextId = new(base.Type, nameof(this.NextId));
        this._isAllowed = new(base.Type, nameof(this.IsAllowed));
    }
}

/// <summary>
/// Reflection-based proxy wrapping the addon's DialogueLabel rich-text node.
/// </summary>
internal sealed class DialogueLabel : ClassProxy<RichTextLabel>
{
    /// <summary>
    /// The current line of dialogue.
    /// </summary>
    public DialogueLine DialogueLine
    {
        get => new(this._dialogueLine.GetValue(base.Instance));
        set => this._dialogueLine.SetValue(base.Instance, value.Instance);
    }

    /// <summary>
    /// Whether the label is currently typing itself out.
    /// </summary>
    public bool IsTyping =>
        this._isTyping.GetValue(base.Instance);

    private readonly PropertyProxy<RefCounted> _dialogueLine;
    private readonly PropertyProxy<bool> _isTyping;
    private readonly MethodProxy _skipTyping;
    private readonly MethodProxy _typeOut;
    private readonly MethodProxy _hide;
    private readonly MethodProxy _show;

    /// <summary>
    /// Creates a proxy bound to the given addon DialogueLabel node.
    /// </summary>
    public DialogueLabel(RichTextLabel instance)
        : base(instance)
    {
        this._dialogueLine = new(base.Type, nameof(this.DialogueLine));
        this._isTyping = new(base.Type, nameof(this.IsTyping));
        this._skipTyping = new(base.Type, nameof(this.SkipTyping));
        this._typeOut = new(base.Type, nameof(this.TypeOut));
        this._hide = new(base.Type, nameof(this.Hide));
        this._show = new(base.Type, nameof(this.Show));
    }

    /// <summary>
    /// Stop typing out the text and jump right to the end.
    /// </summary>
    public void SkipTyping() =>
        this._skipTyping.Execute(base.Instance);

    /// <summary>
    /// Start typing out the text.
    /// </summary>
    public async void TypeOut() =>
        this._typeOut.Execute(base.Instance);

    /// <summary>
    /// Hide the CanvasItem if it's currently visible. This is equivalent to setting CanvasItem.Visible to false.
    /// </summary>
    public void Hide() =>
        this._hide.Execute(base.Instance);

    /// <summary>
    /// Show the Godot.CanvasItem if it's currently hidden. 
    /// This is equivalent to setting Godot.CanvasItem.Visible to true.
    /// </summary>
    public void Show() =>
        this._show.Execute(base.Instance);
}

/// <summary>
/// Reflection-based proxy wrapping the addon's DialogueResponsesMenu container node.
/// </summary>
internal sealed class DialogueResponsesMenu : ClassProxy<Container>
{
    /// <summary>
    /// Emitted when a response is selected.
    /// </summary>
    public event Action<DialogueResponse>? ResponseSelected
    {
        add => this._responseSelected.AddEventHandler(base.Instance, value);
        remove => this._responseSelected.RemoveEventHandler(base.Instance, value);
    }

    /// <summary>
    /// The input action name used to accept a response selection.
    /// </summary>
    public StringName NextAction
    {
        get => this._nextAction.GetValue(base.Instance);
        set => this._nextAction.SetValue(base.Instance, value);
    }

    /// <summary>
    /// The list of dialogue responses.
    /// </summary>
    public IReadOnlyCollection<DialogueResponse> Responses
    {
        get
        {
            var target = this._responses.GetValue(base.Instance);

            if (this._responsesCache.TryGetValue(target, out var response))
                return response;

            this._responsesCache.Clear();
            return this._responsesCache[target] = [.. target.Select(x => new DialogueResponse((RefCounted)x))];
        }
        set
        {
            var target = value.Select(x => x.Instance).ToList();

            if (this._responsesCache.TryGetValue(target, out var response))
                return;

            this._responsesCache.Clear();
            this._responsesCache[target] = value;
        }
    }

    private readonly EventProxy<DialogueResponse> _responseSelected;
    private readonly FieldProxy<StringName> _nextAction;
    private readonly PropertyProxy<IReadOnlyCollection<object>> _responses;
    private readonly Dictionary<object, IReadOnlyCollection<DialogueResponse>> _responsesCache = [];
    private readonly MethodProxy _hide;
    private readonly MethodProxy _show;

    /// <summary>
    /// Creates a proxy bound to the given addon DialogueResponsesMenu node.
    /// </summary>
    public DialogueResponsesMenu(Container instance)
        : base(instance)
    {
        this._responseSelected = new(base.Type, nameof(this.ResponseSelected), (args) => new((RefCounted)args));
        this._nextAction = new(base.Type, nameof(this.NextAction));
        this._responses = new(base.Type, nameof(this.Responses));
        this._hide = new(base.Type, nameof(this.Hide));
        this._show = new(base.Type, nameof(this.Show));
    }

    /// <summary>
    /// Hide the CanvasItem if it's currently visible. This is equivalent to setting CanvasItem.Visible to false.
    /// </summary>
    public void Hide() =>
        this._hide.Execute(base.Instance);

    /// <summary>
    /// Show the Godot.CanvasItem if it's currently hidden. 
    /// This is equivalent to setting Godot.CanvasItem.Visible to true.
    /// </summary>
    public void Show() =>
        this._show.Execute(base.Instance);
}