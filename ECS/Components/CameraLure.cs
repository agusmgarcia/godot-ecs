using Godot;

namespace ECS.Components;

/// <summary>
/// A 3D marker that attracts the active camera to its position and rotation for a configurable duration before releasing it.
/// </summary>
[GlobalClass]
public partial class CameraLure : Node3D
{
    /// <summary>
    /// Raised whenever <see cref="Duration"/> is changed, carrying the new lure duration in seconds.
    /// </summary>
    public event Action<float>? DurationChanged;

    /// <summary>
    /// How long in seconds the camera takes to travel to and from this lure's transform.
    /// </summary>
    [Export(PropertyHint.Range, "0,100,or_greater,hide_control,suffix:s")]
    public float Duration
    {
        get;
        set
        {
            field = value;
            this.DurationChanged?.Invoke(field);
        }
    }
}