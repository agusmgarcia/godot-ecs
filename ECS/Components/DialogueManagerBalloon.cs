using ECS.Interfaces;
using ECS.Utils;
using Godot;

namespace ECS.Components;

/// <summary>
/// CanvasLayer component that drives the DialogueManager dialogue balloon UI.
/// </summary>
public partial class DialogueManagerBalloon : CanvasLayer
{
    /// <summary>
    /// Raised when a dialogue line begins, carrying the line's ID.
    /// </summary>
    public event Action<IDialogueLine>? DialogueLineStarted;

    /// <summary>
    /// Raised when a dialogue line ends, carrying the next line ID to continue.
    /// </summary>
    public event Action<IDialogueLine, string>? DialogueLineFinished;

    /// <summary>
    /// Input action name used to advance to the next dialogue line.
    /// </summary>
    [Export]
    public string NextAction { get; private set; } = "ui_accept";

    /// <summary>
    /// Input action name used to skip the current typing animation.
    /// </summary>
    [Export]
    public string SkipAction { get; private set; } = "ui_cancel";

    private Control? _balloon;
    private RichTextLabel? _characterLabel;
    private DialogueLabel? _dialogueLabel;
    private DialogueResponsesMenu? _dialogueResponsesMenu;
    private TextureRect? _portraitLeft;
    private TextureRect? _portraitRight;
    private Polygon2D? _progress;

    private DialogueManagerLine? _dialogueLine;
    private EPhase _phase = EPhase.WaitingForDialogueLine;

    /// <summary>
    /// Creates a balloon connected to its expected child sub-nodes.
    /// </summary>
    public DialogueManagerBalloon()
    {
        this.TrackChildren<Control>(
            this.OnBallonTracked,
            this.OnBallonUntracked,
            name: "Balloon",
            direct: true,
            unique: true);

        this.TrackChildren<RichTextLabel>(
            this.OnCharacterLabelTracked,
            this.OnCharacterLabelUntracked,
            name: "CharacterLabel",
            unique: true);

        this.TrackChildren<RichTextLabel>(
            this.OnDialogueLabelTracked,
            this.OnDialogueLabelUntracked,
            name: "DialogueLabel",
            unique: true);

        this.TrackChildren<Container>(
            this.OnDialogueResponsesMenuTracked,
            this.OnDialogueResponsesMenuUntracked,
            name: "ResponsesMenu",
            unique: true);

        this.TrackChildren<TextureRect>(
            this.OnPortraitLeftTracked,
            this.OnPortraitLeftUntracked,
            name: "PortraitLeft",
            unique: true);

        this.TrackChildren<TextureRect>(
            this.OnPortraitRightTracked,
            this.OnPortraitRightUntracked,
            name: "PortraitRight",
            unique: true);

        this.TrackChildren<Polygon2D>(
            this.OnProgressTracked,
            this.OnProgressUntracked,
            name: "Progress",
            unique: true);
    }

    /// <summary>
    /// Loads the given dialogue line and resets the balloon to its initial state.
    /// </summary>
    public void Start(IDialogueLine dialogueLine)
    {
        this._phase = EPhase.WaitingForDialogueLine;
        if (dialogueLine is DialogueManagerLine dialogueLineImplementation)
            this._dialogueLine = dialogueLineImplementation;
        this._balloon?.Hide();
        this._dialogueResponsesMenu?.Instance.Hide();
        base.Hide();
    }

    /// <summary>
    /// Hides the balloon, clears the current dialogue line, and resets the phase.
    /// </summary>
    public void Stop()
    {
        base.Hide();
        this._dialogueResponsesMenu?.Instance.Hide();
        this._balloon?.Hide();
        this._dialogueLine = null;
        this._phase = EPhase.WaitingForDialogueLine;
    }

    /// <inheritdoc/>
    public override void _EnterTree()
    {
        base._EnterTree();

        this.Stop();
    }

    private void OnBallonTracked(Control balloon)
    {
        this._balloon = balloon;
        this._balloon.GuiInput += this.OnBalloonGuiInput;
        this.OnBalloonGuiInput(null);
    }

    private void OnCharacterLabelTracked(RichTextLabel characterLabel) =>
        this._characterLabel = characterLabel;

    private void OnDialogueLabelTracked(RichTextLabel dialogueLabel) =>
        this._dialogueLabel = new(dialogueLabel);

    private void OnDialogueResponsesMenuTracked(Container dialogueResponsesMenu)
    {
        this._dialogueResponsesMenu = new(dialogueResponsesMenu);
        this._dialogueResponsesMenu.NextAction = this.NextAction;
        this._dialogueResponsesMenu.ResponseSelected += this.OnDialogueResponseSelected;
        this.OnDialogueResponseSelected(null);
    }

    private void OnPortraitLeftTracked(TextureRect portraitLeft) =>
        this._portraitLeft = portraitLeft;

    private void OnPortraitRightTracked(TextureRect portraitRight) =>
        this._portraitRight = portraitRight;

    private void OnProgressTracked(Polygon2D progress) =>
        this._progress = progress;

    private void OnBalloonGuiInput(InputEvent? @event)
    {
        if (@event == null)
            return;

        if (this._phase == EPhase.WaitingForFinishingTyping)
        {
            var mouseWasClicked = @event is InputEventMouseButton && @event is InputEventMouseButton { ButtonIndex: MouseButton.Left } && @event.IsPressed();
            var skipButtonWasPressed = @event.IsActionPressed(this.SkipAction);

            if (mouseWasClicked || skipButtonWasPressed)
            {
                base.GetViewport().SetInputAsHandled();
                this._dialogueLabel?.SkipTyping();
                return;
            }
        }

        if (this._phase != EPhase.WaitingForInput)
            return;

        if (this._dialogueLine == null)
            return;

        if (@event is InputEventMouseButton && @event.IsPressed() && @event is InputEventMouseButton { ButtonIndex: MouseButton.Left })
        {
            base.GetViewport().SetInputAsHandled();
            this._phase = EPhase.Done;
            this.DialogueLineFinished?.Invoke(this._dialogueLine.Value, this._dialogueLine.Value.Raw.NextId);
        }
        else if (@event.IsActionPressed(this.NextAction) && base.GetViewport().GuiGetFocusOwner() == this._balloon)
        {
            base.GetViewport().SetInputAsHandled();
            this._phase = EPhase.Done;
            this.DialogueLineFinished?.Invoke(this._dialogueLine.Value, this._dialogueLine.Value.Raw.NextId);
        }
    }

    private void OnDialogueResponseSelected(DialogueResponse? dialogueResponse)
    {
        if (dialogueResponse == null)
            return;

        if (this._phase != EPhase.WaitingForUserResponse)
            return;

        if (this._dialogueLine == null)
            return;

        this._phase = EPhase.Done;
        this.DialogueLineFinished?.Invoke(this._dialogueLine.Value, dialogueResponse.NextId);
    }

    /// <inheritdoc/>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (this._phase == EPhase.WaitingForDialogueLine || this._phase == EPhase.TypingFinished || this._phase == EPhase.Done)
            return;

        base.GetViewport().SetInputAsHandled();
    }

    /// <inheritdoc/>
    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);

        switch (this._phase)
        {
            case EPhase.WaitingForDialogueLine:
                this.HandleWaitingForDialogueLine();
                break;

            case EPhase.WaitingForFinishingTyping:
                this.HandleWaitingForFinishingTyping();
                break;

            case EPhase.TypingFinished:
                this.HandleTypingFinished();
                break;

            case EPhase.WaitingForUserResponse:
                break;

            case EPhase.WaitingForInput:
                break;

            case EPhase.Done:
                this.HandleDone();
                break;
        }
    }

    private void OnProgressUntracked(Polygon2D progress) =>
        this._progress = null;

    private void OnPortraitRightUntracked(TextureRect portraitRight) =>
        this._portraitRight = null;

    private void OnPortraitLeftUntracked(TextureRect portraitLeft) =>
       this._portraitLeft = null;

    private void OnDialogueResponsesMenuUntracked(Container dialogueResponsesMenu)
    {
        this.OnDialogueResponseSelected(null);
        this._dialogueResponsesMenu?.ResponseSelected -= this.OnDialogueResponseSelected;
        this._dialogueResponsesMenu?.NextAction = "";
        this._dialogueResponsesMenu = null;
    }

    private void OnDialogueLabelUntracked(RichTextLabel dialogueLabel) =>
        this._dialogueLabel = null;

    private void OnCharacterLabelUntracked(RichTextLabel characterLabel) =>
        this._characterLabel = null;

    private void OnBallonUntracked(Control balloon)
    {
        this.OnBalloonGuiInput(null);
        this._balloon?.GuiInput -= this.OnBalloonGuiInput;
        this._balloon = null;
    }

    /// <inheritdoc/>
    public override void _ExitTree()
    {
        this.Stop();

        base._ExitTree();
    }

    private void HandleWaitingForDialogueLine()
    {
        if (this._dialogueLine == null)
            return;

        this._characterLabel?.Visible = !string.IsNullOrEmpty(this._dialogueLine.Value.Raw.Character);
        this._characterLabel?.Text = this._dialogueLine.Value.Raw.Character;

        this._portraitLeft?.Visible = false;
        this._portraitLeft?.Texture = null;
        this._portraitRight?.Visible = false;
        this._portraitRight?.Texture = null;

        // TODO:
        // var context = this._dialogueLine.ExtraGameStates[2].As<HumanDialogueContext>();

        // if (context?.Initiator?.Name == this._dialogueLine.Character)
        // {
        //     if (context?.Initiator?.HumanPortrait?.Value != null)
        //     {
        //         this._portraitLeft?.Visible = true;
        //         this._portraitLeft?.Texture = context.Initiator.HumanPortrait.Value;
        //     }
        // }
        // else
        // {
        //     var target = context?.Targets.SingleOrDefault(x => x.Name == this._dialogueLine.Character);
        //     if (target?.HumanPortrait?.Value != null)
        //     {
        //         this._portraitRight?.Visible = true;
        //         this._portraitRight?.Texture = target.HumanPortrait.Value;
        //     }
        // }

        this._dialogueResponsesMenu?.Instance.Hide();
        this._dialogueResponsesMenu?.Responses = this._dialogueLine.Value.Raw.Responses;

        this._balloon?.FocusMode = Control.FocusModeEnum.All;
        this._balloon?.GrabFocus();
        this._balloon?.Show();

        this._dialogueLabel?.Instance.Hide();
        this._dialogueLabel?.DialogueLine = this._dialogueLine.Value.Raw;
        this._dialogueLabel?.Instance.Show();

        base.Show();
        this.DialogueLineStarted?.Invoke(this._dialogueLine.Value);

        if (!string.IsNullOrEmpty(this._dialogueLine.Value.Text) && this._dialogueLabel != null)
        {
            this._dialogueLabel.TypeOut();
            this._phase = EPhase.WaitingForFinishingTyping;
        }
        else
        {
            this._phase = EPhase.TypingFinished;
        }
    }

    private void HandleWaitingForFinishingTyping()
    {
        if (this._dialogueLabel?.IsTyping ?? false)
            return;

        this._phase = EPhase.TypingFinished;
    }

    private void HandleTypingFinished()
    {
        if ((this._dialogueLine?.Raw.Responses.Count ?? 0) > 0)
        {
            this._phase = EPhase.WaitingForUserResponse;
            this._balloon?.FocusMode = Control.FocusModeEnum.None;
            this._dialogueResponsesMenu?.Instance.Show();
            return;
        }

        this._progress?.Visible = !(this._dialogueLine?.Raw.HasTag("voice") ?? false);

        this._phase = EPhase.WaitingForInput;

        this._balloon?.FocusMode = Control.FocusModeEnum.All;
        this._balloon?.GrabFocus();
    }

    private void HandleDone() =>
        this.Stop();

    private enum EPhase
    {
        WaitingForDialogueLine,
        WaitingForFinishingTyping,
        TypingFinished,
        WaitingForUserResponse,
        WaitingForInput,
        Done
    }

    /// <summary>
    /// Immutable ECS-side snapshot that adapts a raw <see cref="DialogueLine"/> to <see cref="IDialogueLine"/>.
    /// </summary>
    internal readonly record struct DialogueManagerLine : IDialogueLine
    {
        /// <inheritdoc/>
        public required string Id { get; init; }

        /// <inheritdoc/>
        public required string Text { get; init; }

        /// <inheritdoc/>
        public required IDialogable Speaker { get; init; }

        /// <inheritdoc/>
        public required IReadOnlyCollection<IDialogable> Listeners { get; init; }

        /// <summary>
        /// The addon dialogue line wrapped by this snapshot.
        /// </summary>
        public required DialogueLine Raw { get; init; }
    }
}
