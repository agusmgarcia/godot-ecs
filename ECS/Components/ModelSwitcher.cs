using ECS.Utils;
using Godot;

namespace ECS.Components;

/// <summary>
/// Node3D that manages swappable 3D model children, keeping exactly one visible.
/// </summary>
[GlobalClass]
public partial class ModelSwitcher : Node3D
{
    /// <summary>
    /// Fired whenever the active model changes, carrying the new model or null.
    /// </summary>
    public event Action<Node3D?>? ModelChanged;

    /// <summary>
    /// The currently active model child, resolved from <see cref="ModelType"/>; <c>null</c> when no model type is selected.
    /// </summary>
    public Node3D? Model =>
        this._models.GetValueOrDefault(this.ModelType);

    /// <summary>
    /// Key identifying the active child model; defaults to empty (no model selected).
    /// </summary>
    [Export]
    public string ModelType
    {
        get;
        set
        {
            field = value;
            this.ModelChanged?.Invoke(this.Model);
        }
    } = string.Empty;

    /// <summary>
    /// When true, vertical position is not adjusted relative to the sibling height.
    /// </summary>
    [Export]
    public bool PositionDisabled { get; private set; }

    /// <summary>
    /// When true, scale is not adjusted to match the sibling height.
    /// </summary>
    [Export]
    public bool ScaleDisabled { get; private set; }

    private readonly Dictionary<string, Node3D?> _models = new()
    {
        [string.Empty] = null,
    };

    private Height? _height;

    /// <summary>
    /// Creates a switcher bound to its sibling height and direct model children.
    /// </summary>
    public ModelSwitcher()
    {
        this.TrackSiblings<Height>(
            this.OnHeightTracked,
            this.OnHeightUntracked,
            unique: true);

        this.TrackChildren<Node3D>(
            this.OnModelTracked,
            this.OnModelUntracked,
            direct: true);
    }

    /// <summary>
    /// Returns the string key identifying the given model node.
    /// </summary>
    protected virtual string GetModelType(Node3D model) =>
        model.Name.ToString().Replace("Model", "");

    /// <inheritdoc/>
    public override void _EnterTree()
    {
        base._EnterTree();

        this.ModelChanged += this.OnModelChanged;
        this.OnModelChanged(this.Model);
    }

    private void OnHeightTracked(Height height)
    {
        this._height = height;
        this._height.ValueChanged += this.OnHeightChanged;
        this.OnHeightChanged(this._height.Value);
    }

    private void OnModelTracked(Node3D model)
    {
        var modelType = this.GetModelType(model);
        this._models.Add(modelType, model);

        if (this.ModelType == modelType)
            this.ModelType = modelType;
    }

    private void OnHeightChanged(float height)
    {
        if (!this.PositionDisabled)
            base.Position = new Vector3(0f, -height / 2f, 0f);

        if (!this.ScaleDisabled)
            base.Scale = Vector3.One * (height / this._height?.DefaultValue ?? height);
    }

    private void OnModelChanged(Node3D? model)
    {
        foreach (var cachedModel in this._models.Values)
            cachedModel?.Visible = cachedModel == model;
    }

    private void OnModelUntracked(Node3D model)
    {
        var modelType = this.GetModelType(model);
        this._models.Remove(modelType);

        if (this.ModelType == modelType)
            this.ModelType = modelType;
    }

    private void OnHeightUntracked(Height height)
    {
        this.OnHeightChanged(this._height?.Value ?? 0);
        this._height?.ValueChanged -= this.OnHeightChanged;
        this._height = null;
    }

    /// <inheritdoc/>
    public override void _ExitTree()
    {
        this.OnModelChanged(this.Model);
        this.ModelChanged -= this.OnModelChanged;

        base._ExitTree();
    }
}
