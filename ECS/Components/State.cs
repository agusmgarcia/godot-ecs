using Godot;

namespace ECS.Components;

/// <summary>
/// Abstract base node for all pooled states managed by StateMachine.
/// </summary>
public abstract partial class State : Node
{
    /// <inheritdoc/>
    public override void _EnterTree()
    {
        base._EnterTree();

        base.Owner = base.GetParent().Owner;
    }

    /// <summary>
    /// Returns <c>true</c> to indicate this state can transition to the new one.
    /// </summary>
    internal protected virtual bool ReadyToTransition(State state) => true;

    /// <summary>
    /// Returns <c>true</c> to indicate when the state params should be copied into this state.
    /// </summary>
    internal protected virtual bool ShouldCopyStateParams(State state) =>
        base.GetType() == state.GetType();

    /// <summary>
    /// Copies the given params struct into the state without a full transition.
    /// </summary>
    internal virtual void _CopyStateParams(ValueType stateParams) { }

    /// <inheritdoc/>
    public override void _ExitTree()
    {
        base.Owner = null;

        base._ExitTree();
    }
}
