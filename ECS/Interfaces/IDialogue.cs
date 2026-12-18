using Godot;

namespace ECS.Interfaces;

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
    IDialogueLine Line { get; }
}