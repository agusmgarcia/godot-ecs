using Godot;

namespace ECS.Interfaces;

/// <summary>
/// Contract for nodes that can participate in a Dialogue session.
/// </summary>
public interface IDialogable
{
    /// <summary>
    /// Fired when this node begins presenting a dialogue line.
    /// </summary>
    event Action<IDialogueLine>? DialogueLineStarted;

    /// <summary>
    /// Fired when this node finishes a dialogue line, providing the next line's ID.
    /// </summary>
    event Action<IDialogueLine, string>? DialogueLineFinished;

    /// <summary>
    /// <para>The name of the node. This name must be unique among the siblings (other child nodes from the same parent). When set to an existing sibling's name, the node is automatically renamed.</para>
    /// <para><b>Note:</b> When changing the name, the following characters will be replaced with an underscore: (<c>.</c> <c>:</c> <c>@</c> <c>/</c> <c>"</c> <c>%</c>). In particular, the <c>@</c> character is reserved for auto-generated names. See also <c>String.validate_node_name</c>.</para>
    /// </summary>
    StringName Name { get; }

    /// <summary>
    /// <para>The original scene's file path, if the node has been instantiated from a <see cref="Godot.PackedScene"/> file. Only scene root nodes contains this.</para>
    /// </summary>
    string SceneFilePath { get; }

    /// <summary>
    /// Optional portrait texture shown in the dialogue balloon.
    /// </summary>
    Texture2D? Portrait { get; }

    /// <summary>
    /// Transitions this node into its talking state.
    /// </summary>
    void Talk(IDialogue dialogue);

    /// <summary>
    /// Transitions this node into its listening state.
    /// </summary>
    void Listen(IDialogue dialogue);
}

/// <summary>
/// Contract that represents an active conversation session between dialogable nodes.
/// </summary>
public interface IDialogue
{
    /// <summary>
    /// The dialogue resource that drives this conversation.
    /// </summary>
    Resource Resource { get; }

    /// <summary>
    /// The node that initiated this conversation.
    /// </summary>
    IDialogable Initiator { get; }

    /// <summary>
    /// The other nodes participating in this conversation.
    /// </summary>
    IReadOnlyCollection<IDialogable> Targets { get; }

    /// <summary>
    /// The dialogue line currently being played in this conversation.
    /// </summary>
    IDialogueLine? Line { get; }
}

/// <summary>
/// A single line of dialogue.
/// </summary>
public interface IDialogueLine
{
    /// <summary>
    /// Unique identifier for this dialogue line.
    /// </summary>
    string Id { get; }

    /// <summary>
    /// The text content of the line.
    /// </summary>
    string Text { get; }

    /// <summary>
    /// The ID of the line that follows automatically; empty when no next line exists.
    /// </summary>
    string NextId { get; }

    /// <summary>
    /// The node speaking this line.
    /// </summary>
    IDialogable Speaker { get; }

    /// <summary>
    /// The nodes being spoken to; empty for monologues.
    /// </summary>
    IReadOnlyCollection<IDialogable> Listeners { get; }

    /// <summary>
    /// Reply options the player can choose; empty when this line auto-advances.
    /// </summary>
    IReadOnlyCollection<IDialogueResponse> Responses { get; }
}

/// <summary>
/// A single player-selectable reply option attached to a dialogue line.
/// </summary>
public interface IDialogueResponse
{
    /// <summary>
    /// The ID of the dialogue line to jump to when this response is chosen.
    /// </summary>
    string Id { get; }
}