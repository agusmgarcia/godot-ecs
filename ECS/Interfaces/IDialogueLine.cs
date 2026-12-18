namespace ECS.Interfaces;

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
    /// The node speaking this line.
    /// </summary>
    IDialogable Speaker { get; }

    /// <summary>
    /// The nodes being spoken to; empty for monologues.
    /// </summary>
    IReadOnlyCollection<IDialogable> Listeners { get; }
}