/// <summary>
/// Implemented by components that build part of their visuals at runtime. The level editor calls this on an inactive
/// copy of the prefab, before stripping its scripts, so previews look exactly as they do in the game or Unity editor.
/// </summary>
public interface IF_LevelEditorPreview
{
    /// <summary>Applies any visuals normally created in Awake/Start or edit mode, without running gameplay logic.</summary>
    void PrepareLevelEditorPreview();
}
