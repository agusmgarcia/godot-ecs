namespace ECS.Interfaces;

/// <summary>
/// Contract for nodes that can be transitioned into an idle state each physics frame.
/// </summary>
public interface IIdleable
{
    /// <summary>
    /// Transitions this node into its idle state.
    /// </summary>
    void Idle();
}