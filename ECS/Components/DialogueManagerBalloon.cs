using ECS.Interfaces;
using ECS.Utils;
using Godot;
using System.Reflection;

namespace ECS.Components;

/// <summary>
/// CanvasLayer component that drives the DialogueManager dialogue balloon UI.
/// </summary>
public partial class DialogueManagerBalloon : CanvasLayer
{
    private static readonly Type _DIALOGUE_LINE_TYPE;

    static DialogueManagerBalloon()
    {
        DialogueManagerBalloon._DIALOGUE_LINE_TYPE = Assembly.GetExecutingAssembly()
            .GetType("DialogueManagerRuntime.DialogueLine")
                ?? throw new InvalidOperationException("DialogueManagerRuntime.DialogueLine type not found");
    }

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

    private IDialogueLine? _dialogueLine;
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
        this._dialogueLine = dialogueLine;
    }

    /// <summary>
    /// // TODO: document this.
    /// </summary>
    public void Stop()
    {
        this._phase = EPhase.WaitingForDialogueLine;
        this._dialogueLine = null;
    }

    /// <inheritdoc/>
    public override void _EnterTree()
    {
        base._EnterTree();

        this._dialogueLine = null;
        this._phase = EPhase.WaitingForDialogueLine;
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

        var dialogueLine = this._dialogueLine;

        if (@event is InputEventMouseButton && @event.IsPressed() && @event is InputEventMouseButton { ButtonIndex: MouseButton.Left })
        {
            base.GetViewport().SetInputAsHandled();
            this._dialogueLine = null;
            this._phase = EPhase.WaitingForDialogueLine;
            this.DialogueLineFinished?.Invoke(dialogueLine, dialogueLine.NextId);
        }
        else if (@event.IsActionPressed(this.NextAction) && base.GetViewport().GuiGetFocusOwner() == this._balloon)
        {
            base.GetViewport().SetInputAsHandled();
            this._dialogueLine = null;
            this._phase = EPhase.WaitingForDialogueLine;
            this.DialogueLineFinished?.Invoke(dialogueLine, dialogueLine.NextId);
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

        var dialogueLine = this._dialogueLine;

        this._dialogueLine = null;
        this._phase = EPhase.WaitingForDialogueLine;
        this.DialogueLineFinished?.Invoke(dialogueLine, dialogueResponse.NextId);
    }

    /// <inheritdoc/>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (this._phase == EPhase.WaitingForDialogueLine)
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

            case EPhase.WaitingForUserResponse:
                break;

            case EPhase.WaitingForInput:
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
        this._phase = EPhase.WaitingForDialogueLine;
        this._dialogueLine = null;

        base._ExitTree();
    }

    private void HandleWaitingForDialogueLine()
    {
        if (this._dialogueLine == null)
        {
            this._balloon?.Hide();
            this._dialogueResponsesMenu?.Hide();
            base.Hide();
            return;
        }

        this._characterLabel?.Visible = !string.IsNullOrEmpty(this._dialogueLine.Speaker.Name);
        this._characterLabel?.Text = this._dialogueLine.Speaker.Name;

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

        var rawDialogueLine = DialogueManagerBalloon.ToDialogueLine(this._dialogueLine);

        this._dialogueResponsesMenu?.Hide();
        this._dialogueResponsesMenu?.Responses = rawDialogueLine.Responses;

        this._balloon?.FocusMode = Control.FocusModeEnum.All;
        this._balloon?.GrabFocus();
        this._balloon?.Show();

        this._dialogueLabel?.Hide();
        this._dialogueLabel?.DialogueLine = rawDialogueLine;
        this._dialogueLabel?.Show();

        base.Show();
        this.DialogueLineStarted?.Invoke(this._dialogueLine);

        if (!string.IsNullOrEmpty(this._dialogueLine.Text) && this._dialogueLabel != null)
        {
            this._dialogueLabel.TypeOut();
            this._phase = EPhase.WaitingForFinishingTyping;
            return;
        }

        if ((this._dialogueLine?.Responses.Count ?? 0) > 0)
        {
            this._phase = EPhase.WaitingForUserResponse;
            this._balloon?.FocusMode = Control.FocusModeEnum.None;
            this._dialogueResponsesMenu?.Show();
            return;
        }

        this._phase = EPhase.WaitingForInput;
        this._progress?.Visible = true;
        this._balloon?.FocusMode = Control.FocusModeEnum.All;
        this._balloon?.GrabFocus();
    }

    private void HandleWaitingForFinishingTyping()
    {
        if (this._dialogueLabel?.IsTyping ?? false)
            return;

        if ((this._dialogueLine?.Responses.Count ?? 0) > 0)
        {
            this._phase = EPhase.WaitingForUserResponse;
            this._balloon?.FocusMode = Control.FocusModeEnum.None;
            this._dialogueResponsesMenu?.Show();
            return;
        }

        this._phase = EPhase.WaitingForInput;
        this._progress?.Visible = true;
        this._balloon?.FocusMode = Control.FocusModeEnum.All;
        this._balloon?.GrabFocus();
    }

    private static DialogueLine ToDialogueLine(IDialogueLine dialogueLine)
    {
        var data = new RefCounted();
        data.Set("id", dialogueLine.Id);
        data.Set("type", "");
        data.Set("next_id", dialogueLine.NextId);
        data.Set("character", dialogueLine.Speaker.Name);
        data.Set("text", dialogueLine.Text);
        data.Set("static_id", "");
        data.Set("speeds", new Godot.Collections.Dictionary());
        data.Set("inline_mutations", new Godot.Collections.Array<Godot.Collections.Array>());
        data.Set("time", "");
        data.Set("tags", new Godot.Collections.Array<string>());
        data.Set("extra_game_states", new Godot.Collections.Array<Variant>());
        data.Set("concurrent_lines", new Godot.Collections.Array<RefCounted>());
        data.Set("responses", new Godot.Collections.Array<RefCounted>(dialogueLine.Responses.Select(response =>
        {
            var data = new RefCounted();
            data.Set("next_id", response.Id);
            data.Set("is_allowed", true);
            data.Set("text", "");
            data.Set("static_id", "");
            data.Set("tags", new Godot.Collections.Array<string>());
            return data;
        })));

        return new DialogueLine((RefCounted)Activator.CreateInstance(DialogueManagerBalloon._DIALOGUE_LINE_TYPE, data)!);
    }

    private enum EPhase
    {
        WaitingForDialogueLine,
        WaitingForFinishingTyping,
        WaitingForUserResponse,
        WaitingForInput,
    }
}
