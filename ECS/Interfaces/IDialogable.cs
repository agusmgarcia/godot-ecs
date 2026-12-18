using Godot;

namespace ECS.Interfaces;

/// <summary>
/// Contract for nodes that can participate in a Dialogue session.
/// </summary>
public interface IDialogable
{
    /// <summary>
    /// Fired when this node begins presenting a dialogue line.
    /// </summary>
    event Action<IDialogueLine>? DialogueLineStarted;

    /// <summary>
    /// Fired when this node finishes a dialogue line, providing the next line's ID.
    /// </summary>
    event Action<IDialogueLine, string>? DialogueLineFinished;

    /// <summary>
    /// <para>The name of the node. This name must be unique among the siblings (other child nodes from the same parent). When set to an existing sibling's name, the node is automatically renamed.</para>
    /// <para><b>Note:</b> When changing the name, the following characters will be replaced with an underscore: (<c>.</c> <c>:</c> <c>@</c> <c>/</c> <c>"</c> <c>%</c>). In particular, the <c>@</c> character is reserved for auto-generated names. See also <c>String.validate_node_name</c>.</para>
    /// </summary>
    StringName Name { get; }

    /// <summary>
    /// <para>The original scene's file path, if the node has been instantiated from a <see cref="Godot.PackedScene"/> file. Only scene root nodes contains this.</para>
    /// </summary>
    string SceneFilePath { get; }

    /// <summary>
    /// Optional portrait texture shown in the dialogue balloon.
    /// </summary>
    Texture2D? Portrait { get; }

    /// <summary>
    /// Transitions this node into its talking state.
    /// </summary>
    void Talk(IDialogueLine dialogueLine);

    /// <summary>
    /// Transitions this node into its listening state.
    /// </summary>
    void Listen(IDialogueLine dialogueLine);
}