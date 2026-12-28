/// <summary>
/// Tools in the level editor Placement bar, in button order. Buttons are generated from this enum with icons and tooltip
/// descriptions from OB_Config_LevelEditorTools, so new tools only need a value, an icon, a description and their behaviour.
/// </summary>
public enum enumLevelEditorTool
{
    // One click places one; holding paints every cell the cursor crosses
    Single,
    // Click a start cell, then click an end cell to place a straight line
    Line,
    // Click two corners to place a hollow rectangle outline
    Box,
    // Click two corners to place a solid rectangle
    BoxFilled,
    // Click two corners to place a hollow ellipse outline fitted to that rectangle
    Circle,
    // Click two corners to place a solid ellipse fitted to that rectangle
    CircleFilled,
    // Click to fill the enclosed empty area connected to the cursor
    Fill,
    // Click inside or on a structure to fill its interior and wall cells
    Floor,
    // Click to select, drag to move, rotate and delete individual objects
    Select
}

/// <summary>Whether a placement tool action adds the chosen prefab (left click) or removes it (right click).</summary>
public enum enumLevelEditorPlacementMode
{
    Place,
    Erase
}

/// <summary>Main tabs of the level editor prefab picker, generated in this order. Each registry entry belongs to exactly one tab.</summary>
public enum enumLevelEditorPickerTab
{
    World,
    Points,
    Stuff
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
