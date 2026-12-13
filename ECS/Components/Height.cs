using Godot;

namespace ECS.Components;

/// <summary>
/// Component that stores the entity's height in metres as an inspector-editable value.
/// </summary>
[GlobalClass]
public partial class Height : Node
{
    /// <summary>
    /// Raised whenever <see cref="Value"/> is changed, carrying the new height in metres.
    /// </summary>
    public event Action<float>? ValueChanged;

    /// <summary>
    /// The entity's default height in metres, set in the inspector.
    /// </summary>
    [Export(PropertyHint.Range, "0,100,or_greater,hide_control,suffix:m")]
    public float DefaultValue { get; private set; }

    /// <summary>
    /// The entity's height in metres.
    /// </summary>
    [Export(PropertyHint.Range, "0,100,or_greater,hide_control,suffix:m")]
    public float Value
    {
        get;
        set
        {
            field = value;
            this.ValueChanged?.Invoke(field);
        }
    }
}
