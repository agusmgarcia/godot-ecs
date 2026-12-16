using ECS.Interfaces;
using ECS.Utils;
using Godot;

namespace ECS.Systems;

/// <summary>
/// Scene-level system that drives the idle state of all idleable sibling nodes.
/// </summary>
[GlobalClass]
public partial class IdleSystem : Node
{
    private readonly HashSet<IIdleable> _idleables = [];

    /// <summary>
    /// Creates a system bound to all sibling nodes that implement <see cref="IIdleable"/>.
    /// </summary>
    public IdleSystem()
    {
        this.TrackSiblings<Node>(
            this.OnNodeAdded,
            this.OnNodeRemoved);
    }

    private void OnNodeAdded(Node node)
    {
        if (node is IIdleable idleable)
            this._idleables.Add(idleable);
    }

    /// <inheritdoc/>
    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);

        foreach (var idleable in this._idleables)
            idleable.Idle();
    }

    private void OnNodeRemoved(Node node)
    {
        if (node is IIdleable idleable)
            this._idleables.Remove(idleable);
    }
}