using Godot;

namespace ECS.Components;

/// <summary>
/// Component that stores the entity's weight in kilograms as an inspector-editable value.
/// </summary>
[GlobalClass]
public partial class Weight : Node
{
    /// <summary>
    /// Raised whenever <see cref="Value"/> is changed, carrying the new weight in kilograms.
    /// </summary>
    public event Action<float>? ValueChanged;

    /// <summary>
    /// The entity's weight in kilograms.
    /// </summary>
    [Export(PropertyHint.Range, "0,100,or_greater,hide_control,suffix:kg")]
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
