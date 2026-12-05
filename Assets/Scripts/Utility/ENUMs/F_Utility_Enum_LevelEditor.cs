/// <summary>Tools selectable in the level editor top bar. Buttons are generated from this enum, so new tools only need a value and its behaviour.</summary>
public enum enumLevelEditorTool
{
    SinglePlace,
    PaintPlace,
    Select
}

/// <summary>Entries of the level editor File menu. Menu options are generated from this enum in this order.</summary>
public enum enumLevelEditorFileAction
{
    New,
    Save,
    SaveAs,
    Load,
    Exit
}
