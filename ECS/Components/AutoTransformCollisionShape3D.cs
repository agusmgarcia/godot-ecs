using ECS.Utils;
using Godot;

namespace ECS.Components;

/// <summary>
/// CollisionShape3D that scales its capsule/cylinder to match a sibling Height.
/// </summary>
[GlobalClass]
public partial class AutoTransformCollisionShape3D : CollisionShape3D
{
    private readonly float _initialHeight;
    private readonly float _initialRadius;

    private Height? _height;

    /// <summary>
    /// Creates a shape bound to the sibling <see cref="Height"/> component.
    /// </summary>
    public AutoTransformCollisionShape3D()
    {
        if (base.Shape is CapsuleShape3D capsule)
        {
            this._initialHeight = capsule.Height;
            this._initialRadius = capsule.Radius;
        }
        else if (base.Shape is CylinderShape3D cylinder)
        {
            this._initialHeight = cylinder.Height;
            this._initialRadius = cylinder.Radius;
        }
        else
        {
            throw new NotImplementedException($"Shape of type '{base.Shape.GetType().Name}' is not supported");
        }

        this.TrackSiblings<Height>(
            this.OnHeightTracked,
            this.OnHeightUntracked,
            unique: true);
    }

    private void OnHeightTracked(Height height)
    {
        this._height = height;
        this._height.ValueChanged += this.OnHeightChanged;
        this.OnHeightChanged(this._height.Value);
    }

    private void OnHeightChanged(float height)
    {
        if (base.Shape is CapsuleShape3D capsule)
        {
            capsule.Height = height;
            capsule.Radius = this._initialRadius * (height / this._initialHeight);
        }
        else if (base.Shape is CylinderShape3D cylinder)
        {
            cylinder.Height = height;
            cylinder.Radius = this._initialRadius * (height / this._initialHeight);
        }
        else
        {
            throw new NotImplementedException($"Shape of type '{base.Shape.GetType().Name}' is not supported");
        }
    }

    private void OnHeightUntracked(Height height)
    {
        this.OnHeightChanged(this._height?.Value ?? 0);
        this._height?.ValueChanged -= this.OnHeightChanged;
        this._height = null;
    }
}
