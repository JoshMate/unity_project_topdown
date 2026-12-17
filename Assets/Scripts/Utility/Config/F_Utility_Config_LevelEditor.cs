using UnityEngine;

/// <summary>
/// Global configuration for the in-game level editor, the JSON level files and the prefab registry sync.
/// </summary>
public static class F_Utility_Config_LevelEditor
{
    // Constants Public: Grid (shares the Unity editor snap grid so both editors line up)
    public const float cfgLevelEditorCellSize = F_Utility_Config_Editor.cfgEditorSnapCellSize;
    public const float cfgLevelEditorCellOffset = F_Utility_Config_Editor.cfgEditorSnapCellOffset;
    public const float cfgLevelEditorRotationStepDegrees = 90f;
    public const int cfgLevelEditorRotationStepCount = 4;

    // Constants Public: Level files
    // Folder under Application.dataPath (Assets in the editor, <Game>_Data in a build) that holds the level JSON files
    public const string cfgLevelFolderName = "Levels";
    public const string cfgLevelFileExtension = ".json";
    public const string cfgLevelFileSearchPattern = "*" + cfgLevelFileExtension;
    // Bump when the JSON layout changes so old files can be migrated
    public const int cfgLevelFormatVersion = 1;
    public const bool cfgLevelFilePrettyPrint = true;

    // Constants Public: Prefab registry (only prefabs under this folder can be placed)
    public const string cfgLevelPrefabsSourceFolder = "Assets/Objects/External";
    public const string cfgLevelPrefabsRegistryAssetPath = "Assets/Engine/Resources/OB_Config_LevelPrefabs.asset";
    // Prefabs whose names end with one of these (case-insensitive) are abstract templates and are skipped
    public static readonly string[] cfgLevelPrefabsExcludedNameSuffixes = { "_BASE" };
    // Display names drop the leading name words shared by every prefab in the same folder, since the category already says what they are
    public const char cfgLevelPrefabsNameWordSeparator = '_';
    // Words always kept when stripping the shared words, so a folder with a single prefab still shows a name
    public const int cfgLevelPrefabsDisplayNameMinWords = 1;

    // Constants Public: Placement
    // A cell never holds two objects of the same placement group (see F_Utility_Config_LevelPrefabEntry.IsSamePlacementGroup)
    public const enumLevelEditorTool cfgLevelEditorToolDefault = enumLevelEditorTool.Single;
    public const float cfgLevelEditorGhostAlpha = 0.5f;
    public const int cfgLevelEditorUndoMax = 200;
    // Most cells previewed at once (placement ghosts or erase outlines); larger actions still apply in full
    public const int cfgLevelEditorPreviewCellMax = 2048;
    // Fill: largest area filled; anything bigger is treated as not enclosed and nothing is placed
    public const int cfgLevelEditorFillCellMax = 4096;
    // Floor: how far to look for a structure's walls from the clicked cell, the widest wall opening treated as a doorway,
    // and the largest structure footprint searched
    public const int cfgLevelEditorFloorSearchDistance = 64;
    public const int cfgLevelEditorFloorDoorwayWidthMax = 2;
    public const int cfgLevelEditorFloorCellMax = 16384;
    // Picker tab shown when the editor opens
    public const enumLevelEditorPickerTab cfgLevelEditorPickerTabDefault = enumLevelEditorPickerTab.World;

    // Constants Public: Camera
    public const float cfgLevelEditorCameraZ = -5f;
    public const float cfgLevelEditorZoomDefault = 6f;
    public const float cfgLevelEditorZoomMin = 2f;
    public const float cfgLevelEditorZoomMax = 40f;
    // Fraction of the current zoom changed per scroll wheel notch
    public const float cfgLevelEditorZoomStep = 0.1f;
    // World units per second at the default zoom; scales with zoom so panning feels the same at any level
    public const float cfgLevelEditorPanKeySpeed = 12f;

    // Constants Public: Input
    public const int cfgLevelEditorMousePrimary = 0;
    // Right click erases with the placement tools
    public const int cfgLevelEditorMouseErase = 1;
    public const int cfgLevelEditorMousePan = 2;
    public const KeyCode cfgLevelEditorKeyModifier = KeyCode.LeftControl;
    public const KeyCode cfgLevelEditorKeyModifierAlt = KeyCode.RightControl;
    public const KeyCode cfgLevelEditorKeyRotate = KeyCode.R;
    public const KeyCode cfgLevelEditorKeySave = KeyCode.S;
    public const KeyCode cfgLevelEditorKeyUndo = KeyCode.Z;
    public const KeyCode cfgLevelEditorKeyRedo = KeyCode.Y;
    public const KeyCode cfgLevelEditorKeyDelete = KeyCode.Delete;
    public const KeyCode cfgLevelEditorKeyCancel = KeyCode.Escape;
    public const KeyCode cfgLevelEditorKeyPanUp = KeyCode.W;
    public const KeyCode cfgLevelEditorKeyPanDown = KeyCode.S;
    public const KeyCode cfgLevelEditorKeyPanLeft = KeyCode.A;
    public const KeyCode cfgLevelEditorKeyPanRight = KeyCode.D;
    public const KeyCode cfgLevelEditorKeyPanUpAlt = KeyCode.UpArrow;
    public const KeyCode cfgLevelEditorKeyPanDownAlt = KeyCode.DownArrow;
    public const KeyCode cfgLevelEditorKeyPanLeftAlt = KeyCode.LeftArrow;
    public const KeyCode cfgLevelEditorKeyPanRightAlt = KeyCode.RightArrow;

    // Constants Public: Cell highlight boxes
    public const string cfgLevelEditorBoxSortingLayer = F_Logic_Globals.layerDebugAlwaysTop;
    public const int cfgLevelEditorBoxSortingOrder = 0;
    public const float cfgLevelEditorBoxLineWidth = 0.05f;

    // Constants Public: GUI layout (reference resolution units)
    public const float cfgLevelEditorGuiReferenceWidth = 1920f;
    public const float cfgLevelEditorGuiReferenceHeight = 1080f;
    public const float cfgLevelEditorGuiMatchWidthOrHeight = 0.5f;
    public const float cfgLevelEditorGuiBorderThickness = 2f;
    public const float cfgLevelEditorGuiPadding = 8f;
    public const float cfgLevelEditorGuiFontSize = 16f;
    public const float cfgLevelEditorGuiHeaderFontSize = 17f;
    public const float cfgLevelEditorGuiSmallFontSize = 11f;
    public const float cfgLevelEditorGuiTopBarHeight = 44f;
    public const float cfgLevelEditorGuiTopBarButtonWidth = 140f;
    public const float cfgLevelEditorGuiTopBarSectionGap = 24f;
    public const float cfgLevelEditorGuiTopBarCaptionWidth = 100f;
    // Inset of a tool icon inside its square button
    public const float cfgLevelEditorGuiToolIconPadding = 4f;
    public const float cfgLevelEditorGuiLevelNameWidth = 420f;
    public const float cfgLevelEditorGuiFileMenuWidth = 200f;
    public const float cfgLevelEditorGuiOptionHeight = 30f;
    public const float cfgLevelEditorGuiOptionSpacing = 2f;
    public const float cfgLevelEditorGuiPickerWidth = 360f;
    public const int cfgLevelEditorGuiPickerColumns = 4;
    public const float cfgLevelEditorGuiPickerCellWidth = 76f;
    public const float cfgLevelEditorGuiPickerCellHeight = 92f;
    public const float cfgLevelEditorGuiPickerLabelHeight = 26f;
    // Text drawn over a picker icon (e.g. a point's name), auto-sized between these sizes inside the icon minus the padding fraction
    public const float cfgLevelEditorGuiPickerIconLabelFontSizeMin = 6f;
    public const float cfgLevelEditorGuiPickerIconLabelFontSizeMax = 14f;
    public const float cfgLevelEditorGuiPickerIconLabelPaddingFraction = 0.1f;
    // Picker main tab bar (one button per enumLevelEditorPickerTab value, sharing the picker width)
    public const float cfgLevelEditorGuiPickerTabHeight = 36f;
    // Dropdowns (e.g. the World tab material): closed height uses cfgLevelEditorGuiOptionHeight; the open list scrolls beyond this height
    public const float cfgLevelEditorGuiDropdownListMaxHeight = 300f;
    public const float cfgLevelEditorGuiDropdownArrowWidth = 24f;
    public const float cfgLevelEditorGuiPickerSpacing = 6f;
    public const float cfgLevelEditorGuiPickerHeaderHeight = 26f;
    public const float cfgLevelEditorGuiScrollSensitivity = 30f;
    // Prefab picker: pixels scrolled per mouse wheel notch, and the width of its scrollbar
    public const float cfgLevelEditorGuiPickerScrollSensitivity = 110f;
    public const float cfgLevelEditorGuiPickerScrollbarWidth = 10f;
    // How quickly wheel scrolling glides to its target (exponential ease per second); higher is faster
    public const float cfgLevelEditorGuiScrollSmoothSpeed = 14f;
    public const float cfgLevelEditorGuiDialogWidth = 480f;
    public const float cfgLevelEditorGuiDialogNameHeight = 220f;
    public const float cfgLevelEditorGuiDialogListHeight = 520f;
    public const float cfgLevelEditorGuiDialogTitleHeight = 32f;
    public const float cfgLevelEditorGuiInputHeight = 40f;
    public const float cfgLevelEditorGuiCursorTextOffsetX = 22f;
    public const float cfgLevelEditorGuiCursorTextOffsetY = -22f;
    public const float cfgLevelEditorGuiCursorTextWidth = 400f;
    // Screen gap between a shape's edge and its X / Y size labels
    public const float cfgLevelEditorGuiAreaLabelGap = 6f;
    public const float cfgLevelEditorGuiAreaLabelWidth = 120f;

    // Constants Public: GUI text
    public const string cfgLevelEditorTextFileMenu = "File";
    public const string cfgLevelEditorTextPlacementCaption = "Placement:";
    // Added to the cursor label when Fill or Floor finds no enclosed area under the cursor
    public const string cfgLevelEditorTextNotEnclosed = "Not enclosed";
    // Cursor label when several objects are selected; {0} is the count
    public const string cfgLevelEditorTextSelectionCountFormat = "{0} selected";
    // Size labels at the middle of a shape or selection rectangle's width and height while it is drawn; {0} is the size in cells
    public const string cfgLevelEditorTextAreaWidthFormat = "X: {0}";
    public const string cfgLevelEditorTextAreaHeightFormat = "Y: {0}";
    public const string cfgLevelEditorTextLevelPrefix = "Level: ";
    public const string cfgLevelEditorTextUntitled = "Untitled";
    public const string cfgLevelEditorTextUnsavedMarker = " *";
    public const string cfgLevelEditorTextSaveAsTitle = "Save Level As";
    public const string cfgLevelEditorTextLoadTitle = "Load Level";
    public const string cfgLevelEditorTextConfirm = "Confirm";
    public const string cfgLevelEditorTextCancel = "Cancel";
    public const string cfgLevelEditorTextNamePlaceholder = "Level name...";
    public const string cfgLevelEditorTextErrorEmptyName = "Enter a level name.";
    public const string cfgLevelEditorTextErrorNameTaken = "A level with this name already exists.";
    public const string cfgLevelEditorTextErrorSaveFailed = "The level could not be saved. See the console for details.";
    public const string cfgLevelEditorTextNoLevels = "No levels have been saved yet.";
    public const string cfgLevelEditorTextShapeCaption = "Shape";
    public const string cfgLevelEditorTextDropdownArrow = "v";
    public const string cfgLevelEditorTextMaterialCaption = "Material";
    public const string cfgLevelEditorTextCategorySeparator = " / ";
    public const int cfgLevelEditorNameCharacterLimit = 64;
}
