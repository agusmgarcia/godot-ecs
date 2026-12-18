using Godot;

namespace ECS.Interfaces;

/// <summary>
/// // TODO: document this.
/// </summary>
public interface IDialogue
{
    /// <summary>
    /// // TODO: document this.
    /// </summary>
    Resource Resource { get; }

    /// <summary>
    /// // TODO: document this.
    /// </summary>
    IDialogable Initiator { get; }

    /// <summary>
    /// // TODO: document this.
    /// </summary>
    IReadOnlyCollection<IDialogable> Targets { get; }

    /// <summary>
    /// // TODO: document this.
    /// </summary>
    IDialogueLine Line { get; }
}