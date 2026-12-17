using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

/// <summary>
/// In-game level editor. Places registry prefabs on the grid as visual-only previews with the placement tools
/// (single/paint, line, box, circle, fill and floor; left click places, right click erases) and the select tool
/// (click selects one object, dragging empty space selects a rectangle, dragging a selection moves it), all with undo/redo, and saves/loads levels as JSON. A cell never holds two objects of the same placement group.
/// The interface lives in F_GUI_LevelEditor.
/// </summary>
public class F_Logic_LevelEditor : MonoBehaviour
{
    // A placed object: its saved data plus the preview instance (null when its prefab is no longer registered)
    private class LevelEditorPlacedObject
    {
        public F_Logic_LevelObjectData placedData;
        public GameObject placedInstance;
    }

    // One reversible change to one placed object; null data means the object does not exist in that state
    private class LevelEditorChange
    {
        public int changePlacedId;
        public F_Logic_LevelObjectData changeBefore;
        public F_Logic_LevelObjectData changeAfter;
    }

    [Header("Object Refs")]
    // Camera the editor views, pans and zooms; falls back to the main camera
    public Camera levelEditorCamera;

    [Header("Constants Private")]
    private const string levelEditorObjectRootName = "LevelEditor_Objects";
    private const string levelEditorStagingRootName = "LevelEditor_Staging";
    private const string levelEditorPreviewRootName = "LevelEditor_Preview";
    private const string levelEditorGhostSuffix = "_Ghost";
    private const string levelEditorHoverBoxName = "LevelEditor_HoverBox";
    private const string levelEditorSelectionBoxName = "LevelEditor_SelectionBox";
    private const string levelEditorEraseBoxName = "LevelEditor_EraseBox";
    private const string levelEditorMarqueeBoxName = "LevelEditor_MarqueeBox";
    private const string levelEditorCentreBoxName = "LevelEditor_CentreBox";
    private const string levelEditorBoxShaderName = "Sprites/Default";
    private const string levelEditorCursorLabelLineBreak = "\n";
    private const int levelEditorCentreDivisor = 2;
    private const int levelEditorFirstPlacedId = 1;
    private const int levelEditorBoxCornerCount = 4;
    private const int levelEditorSortingLayerShift = 32;

    [Header("Privates")]
    private readonly Dictionary<int, LevelEditorPlacedObject> levelEditorPlacedObjects = new Dictionary<int, LevelEditorPlacedObject>();
    // Placed object IDs in each cell, so cell queries never scan the whole level
    private readonly Dictionary<Vector2Int, List<int>> levelEditorCellObjects = new Dictionary<Vector2Int, List<int>>();
    private readonly List<List<LevelEditorChange>> levelEditorUndoStack = new List<List<LevelEditorChange>>();
    private readonly List<List<LevelEditorChange>> levelEditorRedoStack = new List<List<LevelEditorChange>>();
    private readonly HashSet<Vector2Int> levelEditorPaintedCells = new HashSet<Vector2Int>();
    private readonly List<Vector2Int> levelEditorStrokeLineCells = new List<Vector2Int>();
    private readonly List<Vector2Int> levelEditorPreviewCells = new List<Vector2Int>();
    private readonly List<GameObject> levelEditorGhosts = new List<GameObject>();
    private readonly List<LineRenderer> levelEditorEraseBoxes = new List<LineRenderer>();
    private readonly List<LineRenderer> levelEditorSelectionBoxes = new List<LineRenderer>();
    private readonly HashSet<int> levelEditorSelectedIds = new HashSet<int>();
    private readonly HashSet<Vector2Int> levelEditorSelectionCells = new HashSet<Vector2Int>();
    private List<LevelEditorChange> levelEditorStrokeChanges;
    private F_GUI_LevelEditor levelEditorGui;
    private Transform levelEditorObjectRoot;
    private Transform levelEditorStagingRoot;
    private Transform levelEditorPreviewRoot;
    private Material levelEditorBoxMaterial;
    private LineRenderer levelEditorHoverBox;
    private LineRenderer levelEditorMarqueeBox;
    private LineRenderer levelEditorCentreBox;
    private int levelEditorNextPlacedId = levelEditorFirstPlacedId;
    private enumLevelEditorTool levelEditorTool = F_Utility_Config_LevelEditor.cfgLevelEditorToolDefault;
    private F_Utility_Config_LevelPrefabEntry levelEditorPlacementEntry;
    private int levelEditorPlacementRotationSteps;
    private F_Utility_Config_LevelPrefabEntry levelEditorGhostEntry;
    private string levelEditorLevelName;
    private bool levelEditorIsDirty;
    private bool levelEditorIsPointerInWorld;
    private Vector2Int levelEditorHoveredCell;
    private Vector2Int levelEditorLastStrokeCell;
    private bool levelEditorIsPressActive;
    private int levelEditorPressButton;
    private enumLevelEditorPlacementMode levelEditorPressMode;
    private Vector2Int levelEditorPressCell;
    private bool levelEditorPressStartedOnSelection;
    private bool levelEditorIsDragging;
    // Select: dragging from a cell without a selected object draws a selection rectangle from the press cell
    private bool levelEditorIsMarqueeSelecting;
    private bool levelEditorIsPanning;
    private Vector3 levelEditorPanAnchor;
    // Line, Box and Circle: the first click's cell, mode and button, waiting for the second click
    private bool levelEditorIsAnchorSet;
    private Vector2Int levelEditorAnchorCell;
    private enumLevelEditorPlacementMode levelEditorAnchorMode;
    private int levelEditorAnchorButton;
    // Bumped on every placed object change, so previews know to recompute
    private int levelEditorLevelVersion = levelEditorFirstPlacedId;
    private bool levelEditorPreviewIsNotEnclosed;
    private (enumLevelEditorTool tool, Vector2Int cell, bool isAnchorSet, Vector2Int anchorCell, enumLevelEditorPlacementMode mode,
        F_Utility_Config_LevelPrefabEntry entry, int rotationSteps, int levelVersion, bool isShown) levelEditorPreviewState;

    // Events (Header attributes are not valid on events)
    // Fired when the tool, placement prefab, selection, level name or unsaved state changes
    public event Action OnLevelEditorStateChanged;

    /// <summary>The active tool.</summary>
    public enumLevelEditorTool LevelEditorTool => levelEditorTool;

    /// <summary>The prefab the place tools place, or null.</summary>
    public F_Utility_Config_LevelPrefabEntry PlacementEntry => levelEditorPlacementEntry;

    /// <summary>The current level's name, or null while it has never been saved.</summary>
    public string LevelName => levelEditorLevelName;

    /// <summary>Whether the level has been saved under a name.</summary>
    public bool HasLevelName => !string.IsNullOrEmpty(levelEditorLevelName);

    /// <summary>Whether there are changes since the last save or load.</summary>
    public bool IsDirty => levelEditorIsDirty;

    /// <summary>Whether the pointer is over the world rather than the interface.</summary>
    public bool IsPointerInWorld => levelEditorIsPointerInWorld;

    private void Awake()
    {
        levelEditorGui = GetComponent<F_GUI_LevelEditor>();
        if (levelEditorCamera == null)
        {
            levelEditorCamera = Camera.main;
        }

        levelEditorObjectRoot = new GameObject(levelEditorObjectRootName).transform;
        GameObject stagingObject = new GameObject(levelEditorStagingRootName);
        stagingObject.SetActive(false);
        levelEditorStagingRoot = stagingObject.transform;
        levelEditorPreviewRoot = new GameObject(levelEditorPreviewRootName).transform;

        levelEditorBoxMaterial = new Material(Shader.Find(levelEditorBoxShaderName));
        levelEditorHoverBox = CreateHighlightBox(levelEditorHoverBoxName, F_Utility_Config_Colours.cfgColourLevelEditorHoverBox);
        levelEditorMarqueeBox = CreateHighlightBox(levelEditorMarqueeBoxName, F_Utility_Config_Colours.cfgColourLevelEditorMarqueeBox);
        levelEditorCentreBox = CreateHighlightBox(levelEditorCentreBoxName, F_Utility_Config_Colours.cfgColourLevelEditorCentreBox);
    }

    private void Start()
    {
        Cursor.visible = true;
        if (F_Utility_Config_LevelPrefabs.Get() == null)
        {
            Debug.LogError("F_Logic_LevelEditor: the level prefab registry is missing. Run Tools > Level Editor > Sync Prefab Registry in the Unity editor.");
        }

        if (levelEditorCamera != null)
        {
            levelEditorCamera.orthographicSize = F_Utility_Config_LevelEditor.cfgLevelEditorZoomDefault;
        }
    }

    private void OnDestroy()
    {
        if (levelEditorBoxMaterial != null)
        {
            Destroy(levelEditorBoxMaterial);
        }
    }

    private void Update()
    {
        bool isInputBlocked = levelEditorGui != null && levelEditorGui.IsModalOpen;
        levelEditorIsPointerInWorld = !isInputBlocked && IsPointerInsideScreen() && !IsPointerOverGui();
        if (levelEditorCamera != null)
        {
            levelEditorHoveredCell = F_Utility_Helper_Level.WorldToCell(GetMouseWorldPosition());
        }

        if (!isInputBlocked)
        {
            ProcessCameraInput();
            ProcessHotkeys();
        }

        ProcessPointerInput();
        UpdatePreview();
        UpdateHighlightBoxes();
    }

    /// <summary>Switches the active tool.</summary>
    public void SetTool(enumLevelEditorTool tool)
    {
        if (tool != enumLevelEditorTool.Select)
        {
            levelEditorSelectedIds.Clear();
        }

        CancelPress();
        levelEditorTool = tool;
        NotifyStateChanged();
    }

    /// <summary>Chooses the prefab to place, switching from Select to the default placement tool so it can be placed straight away.</summary>
    public void SetPlacementEntry(F_Utility_Config_LevelPrefabEntry entry)
    {
        levelEditorPlacementEntry = entry;
        if (levelEditorTool == enumLevelEditorTool.Select)
        {
            SetTool(F_Utility_Config_LevelEditor.cfgLevelEditorToolDefault);
            return;
        }
        NotifyStateChanged();
    }

    /// <summary>
    /// Text shown beside the cursor: in Select, the selected object's name or the selection count; otherwise the prefab
    /// being placed and any placement warning.
    /// </summary>
    public string GetCursorLabel()
    {
        return levelEditorTool == enumLevelEditorTool.Select ? GetSelectionLabel() : GetPlacementLabel();
    }

    private string GetSelectionLabel()
    {
        if (levelEditorSelectedIds.Count > 1)
        {
            return string.Format(F_Utility_Config_LevelEditor.cfgLevelEditorTextSelectionCountFormat, levelEditorSelectedIds.Count);
        }

        foreach (int selectedId in levelEditorSelectedIds)
        {
            return GetDisplayName(levelEditorPlacedObjects[selectedId].placedData.levelObjectPrefabId);
        }
        return string.Empty;
    }

    private string GetPlacementLabel()
    {
        string placementLabel = HasValidPlacementEntry() ? levelEditorPlacementEntry.prefabDisplayName : string.Empty;
        return levelEditorPreviewIsNotEnclosed ? AppendCursorLine(placementLabel, F_Utility_Config_LevelEditor.cfgLevelEditorTextNotEnclosed) : placementLabel;
    }

    private static string AppendCursorLine(string cursorLabel, string line)
    {
        return string.IsNullOrEmpty(cursorLabel) ? line : cursorLabel + levelEditorCursorLabelLineBreak + line;
    }

    /// <summary>
    /// The cell area being drawn, used for size labels and the centre marker: a two-click shape after its first click,
    /// or a Select rectangle while it is dragged.
    /// </summary>
    /// <returns>False when nothing is being drawn.</returns>
    public bool TryGetMeasuredArea(out RectInt measuredArea)
    {
        bool isMeasuring = levelEditorIsAnchorSet || (levelEditorTool == enumLevelEditorTool.Select && levelEditorIsMarqueeSelecting);
        measuredArea = isMeasuring ? GetCellArea(levelEditorIsAnchorSet ? levelEditorAnchorCell : levelEditorPressCell, levelEditorHoveredCell) : default;
        return isMeasuring;
    }

    /// <summary>Clears everything and starts a new, unnamed level.</summary>
    public void NewLevel()
    {
        ClearLevel();
        levelEditorLevelName = null;
        levelEditorIsDirty = false;
        NotifyStateChanged();
    }

    /// <summary>Saves over the current level file.</summary>
    /// <returns>False when the level has no name yet or the file could not be written.</returns>
    public bool SaveLevel()
    {
        if (!HasLevelName || !F_Utility_Helper_Level.SaveLevel(BuildLevelData()))
        {
            return false;
        }

        levelEditorIsDirty = false;
        NotifyStateChanged();
        return true;
    }

    /// <summary>Saves the level under a new name, which further saves overwrite.</summary>
    /// <returns>False when the name is empty or the file could not be written.</returns>
    public bool SaveLevelAs(string levelName)
    {
        string sanitisedName = F_Utility_Helper_Level.SanitiseLevelName(levelName);
        if (string.IsNullOrEmpty(sanitisedName))
        {
            return false;
        }

        string previousName = levelEditorLevelName;
        levelEditorLevelName = sanitisedName;
        if (SaveLevel())
        {
            return true;
        }

        levelEditorLevelName = previousName;
        return false;
    }

    /// <summary>Replaces the current level with a saved one.</summary>
    /// <returns>False when the file is missing or invalid.</returns>
    public bool LoadLevel(string levelName)
    {
        F_Logic_LevelData levelData = F_Utility_Helper_Level.LoadLevel(levelName);
        if (levelData == null)
        {
            return false;
        }

        ClearLevel();
        foreach (F_Logic_LevelObjectData objectData in levelData.levelObjects)
        {
            if (objectData != null)
            {
                ApplyPlacedState(levelEditorNextPlacedId++, objectData);
            }
        }

        levelEditorLevelName = levelData.levelName;
        levelEditorIsDirty = false;
        NotifyStateChanged();
        return true;
    }

    /// <summary>Leaves the editor and returns to the main menu.</summary>
    public void ExitToMainMenu()
    {
        SceneManager.LoadScene(F_Utility_Config_Scenes.mainMenuSceneName, LoadSceneMode.Single);
    }

    /// <summary>Reverts the most recent change.</summary>
    public void Undo()
    {
        CancelPress();
        if (levelEditorUndoStack.Count == 0)
        {
            return;
        }

        List<LevelEditorChange> changes = levelEditorUndoStack[levelEditorUndoStack.Count - 1];
        levelEditorUndoStack.RemoveAt(levelEditorUndoStack.Count - 1);
        for (int changeIndex = changes.Count - 1; changeIndex >= 0; changeIndex--)
        {
            ApplyPlacedState(changes[changeIndex].changePlacedId, changes[changeIndex].changeBefore);
        }

        levelEditorRedoStack.Add(changes);
        SetDirty();
    }

    /// <summary>Re-applies the most recently undone change.</summary>
    public void Redo()
    {
        CancelPress();
        if (levelEditorRedoStack.Count == 0)
        {
            return;
        }

        List<LevelEditorChange> changes = levelEditorRedoStack[levelEditorRedoStack.Count - 1];
        levelEditorRedoStack.RemoveAt(levelEditorRedoStack.Count - 1);
        foreach (LevelEditorChange change in changes)
        {
            ApplyPlacedState(change.changePlacedId, change.changeAfter);
        }

        levelEditorUndoStack.Add(changes);
        SetDirty();
    }

    // ---------- Input ----------

    private void ProcessCameraInput()
    {
        if (levelEditorCamera == null)
        {
            return;
        }

        float scrollAmount = Input.mouseScrollDelta.y;
        if (levelEditorIsPointerInWorld && !Mathf.Approximately(scrollAmount, 0f))
        {
            // Zooms towards the cursor by keeping the world point under it fixed
            Vector3 worldBeforeZoom = GetMouseWorldPosition();
            float zoomedSize = levelEditorCamera.orthographicSize * (1f - scrollAmount * F_Utility_Config_LevelEditor.cfgLevelEditorZoomStep);
            levelEditorCamera.orthographicSize = Mathf.Clamp(zoomedSize, F_Utility_Config_LevelEditor.cfgLevelEditorZoomMin, F_Utility_Config_LevelEditor.cfgLevelEditorZoomMax);
            MoveCamera(worldBeforeZoom - GetMouseWorldPosition());
        }

        int panButton = F_Utility_Config_LevelEditor.cfgLevelEditorMousePan;
        if (Input.GetMouseButtonDown(panButton) && levelEditorIsPointerInWorld)
        {
            levelEditorIsPanning = true;
            levelEditorPanAnchor = GetMouseWorldPosition();
        }

        if (Input.GetMouseButtonUp(panButton))
        {
            levelEditorIsPanning = false;
        }

        if (levelEditorIsPanning)
        {
            MoveCamera(levelEditorPanAnchor - GetMouseWorldPosition());
        }

        if (!IsModifierHeld())
        {
            Vector2 panDirection = new Vector2(GetKeyAxis(F_Utility_Config_LevelEditor.cfgLevelEditorKeyPanRight, F_Utility_Config_LevelEditor.cfgLevelEditorKeyPanRightAlt)
                                             - GetKeyAxis(F_Utility_Config_LevelEditor.cfgLevelEditorKeyPanLeft, F_Utility_Config_LevelEditor.cfgLevelEditorKeyPanLeftAlt),
                                               GetKeyAxis(F_Utility_Config_LevelEditor.cfgLevelEditorKeyPanUp, F_Utility_Config_LevelEditor.cfgLevelEditorKeyPanUpAlt)
                                             - GetKeyAxis(F_Utility_Config_LevelEditor.cfgLevelEditorKeyPanDown, F_Utility_Config_LevelEditor.cfgLevelEditorKeyPanDownAlt));
            float zoomScale = levelEditorCamera.orthographicSize / F_Utility_Config_LevelEditor.cfgLevelEditorZoomDefault;
            MoveCamera(panDirection.normalized * (F_Utility_Config_LevelEditor.cfgLevelEditorPanKeySpeed * zoomScale * Time.deltaTime));
        }
    }

    private void ProcessHotkeys()
    {
        bool isModifierHeld = IsModifierHeld();
        if (isModifierHeld && Input.GetKeyDown(F_Utility_Config_LevelEditor.cfgLevelEditorKeySave))
        {
            levelEditorGui?.RequestSave();
        }
        else if (isModifierHeld && Input.GetKeyDown(F_Utility_Config_LevelEditor.cfgLevelEditorKeyUndo))
        {
            Undo();
        }
        else if (isModifierHeld && Input.GetKeyDown(F_Utility_Config_LevelEditor.cfgLevelEditorKeyRedo))
        {
            Redo();
        }
        else if (!isModifierHeld && Input.GetKeyDown(F_Utility_Config_LevelEditor.cfgLevelEditorKeyRotate))
        {
            RotateCurrent();
        }
        else if (Input.GetKeyDown(F_Utility_Config_LevelEditor.cfgLevelEditorKeyDelete))
        {
            DeleteSelected();
        }
        else if (Input.GetKeyDown(F_Utility_Config_LevelEditor.cfgLevelEditorKeyCancel))
        {
            CancelPress();
        }
    }

    private void ProcessPointerInput()
    {
        int primaryButton = F_Utility_Config_LevelEditor.cfgLevelEditorMousePrimary;
        int eraseButton = F_Utility_Config_LevelEditor.cfgLevelEditorMouseErase;
        if (!levelEditorIsPressActive && levelEditorIsPointerInWorld && !levelEditorIsPanning)
        {
            if (Input.GetMouseButtonDown(primaryButton))
            {
                BeginPress(primaryButton, enumLevelEditorPlacementMode.Place);
            }
            else if (Input.GetMouseButtonDown(eraseButton) && levelEditorTool != enumLevelEditorTool.Select)
            {
                BeginPress(eraseButton, enumLevelEditorPlacementMode.Erase);
            }
        }

        if (!levelEditorIsPressActive)
        {
            return;
        }

        if (Input.GetMouseButton(levelEditorPressButton))
        {
            ContinuePress();
        }

        if (Input.GetMouseButtonUp(levelEditorPressButton))
        {
            EndPress();
        }
    }

    private void BeginPress(int pressButton, enumLevelEditorPlacementMode pressMode)
    {
        levelEditorPressButton = pressButton;
        levelEditorPressMode = pressMode;
        levelEditorPressCell = levelEditorHoveredCell;
        levelEditorLastStrokeCell = levelEditorHoveredCell;

        switch (levelEditorTool)
        {
            case enumLevelEditorTool.Single:
                levelEditorIsPressActive = true;
                levelEditorPaintedCells.Clear();
                levelEditorStrokeChanges = new List<LevelEditorChange>();
                PaintCell(levelEditorPressCell);
                break;
            case enumLevelEditorTool.Line:
            case enumLevelEditorTool.Box:
            case enumLevelEditorTool.BoxFilled:
            case enumLevelEditorTool.Circle:
            case enumLevelEditorTool.CircleFilled:
                HandleTwoPointClick(pressButton, pressMode);
                break;
            case enumLevelEditorTool.Fill:
            case enumLevelEditorTool.Floor:
                ApplyToolAt(levelEditorPressCell, pressMode);
                break;
            case enumLevelEditorTool.Select:
                levelEditorIsPressActive = true;
                levelEditorIsDragging = false;
                levelEditorIsMarqueeSelecting = false;
                levelEditorPressStartedOnSelection = CellHasSelectedObject(levelEditorPressCell);
                break;
        }
    }

    // The first click sets the anchor; a second click with the same button applies the shape, with the other button cancels it
    private void HandleTwoPointClick(int pressButton, enumLevelEditorPlacementMode pressMode)
    {
        if (!levelEditorIsAnchorSet)
        {
            levelEditorIsAnchorSet = true;
            levelEditorAnchorCell = levelEditorPressCell;
            levelEditorAnchorMode = pressMode;
            levelEditorAnchorButton = pressButton;
            return;
        }

        if (pressButton == levelEditorAnchorButton)
        {
            ApplyToolAt(levelEditorPressCell, levelEditorAnchorMode);
        }
        levelEditorIsAnchorSet = false;
    }

    private void ContinuePress()
    {
        switch (levelEditorTool)
        {
            case enumLevelEditorTool.Single:
                if (levelEditorIsPointerInWorld && levelEditorHoveredCell != levelEditorLastStrokeCell)
                {
                    PaintLine(levelEditorLastStrokeCell, levelEditorHoveredCell);
                    levelEditorLastStrokeCell = levelEditorHoveredCell;
                }
                break;
            case enumLevelEditorTool.Select:
                // Leaving the press cell starts a move when pressed on the selection, otherwise a selection rectangle
                if (!levelEditorIsDragging && !levelEditorIsMarqueeSelecting && levelEditorHoveredCell != levelEditorPressCell)
                {
                    levelEditorIsDragging = levelEditorPressStartedOnSelection;
                    levelEditorIsMarqueeSelecting = !levelEditorPressStartedOnSelection;
                }

                if (levelEditorIsDragging)
                {
                    ShowSelectionAtOffset(levelEditorHoveredCell - levelEditorPressCell);
                }
                break;
        }
    }

    private void EndPress()
    {
        levelEditorIsPressActive = false;
        switch (levelEditorTool)
        {
            case enumLevelEditorTool.Single:
                CommitChanges(levelEditorStrokeChanges);
                levelEditorStrokeChanges = null;
                break;
            case enumLevelEditorTool.Select:
                if (levelEditorIsDragging)
                {
                    FinishDrag();
                }
                else if (levelEditorIsMarqueeSelecting)
                {
                    FinishMarqueeSelection();
                }
                else
                {
                    CycleSelection(levelEditorPressCell);
                }
                break;
        }
    }

    // Ends a press without completing it (tool change, undo, cancel key), committing any paint already applied so it stays undoable
    private void CancelPress()
    {
        levelEditorIsAnchorSet = false;
        if (!levelEditorIsPressActive)
        {
            return;
        }

        levelEditorIsPressActive = false;
        if (levelEditorStrokeChanges != null)
        {
            CommitChanges(levelEditorStrokeChanges);
            levelEditorStrokeChanges = null;
        }

        if (levelEditorIsDragging)
        {
            ShowSelectionAtOffset(Vector2Int.zero);
        }
        levelEditorIsDragging = false;
        levelEditorIsMarqueeSelecting = false;
    }

    // ---------- Editing ----------

    // Applies the active tool's cells ending at a cell as one undoable action
    private void ApplyToolAt(Vector2Int endCell, enumLevelEditorPlacementMode mode)
    {
        List<Vector2Int> toolCells = new List<Vector2Int>();
        AddToolCells(endCell, mode, toolCells);

        List<LevelEditorChange> changes = new List<LevelEditorChange>();
        foreach (Vector2Int cell in toolCells)
        {
            ApplyModeAtCell(cell, mode, changes);
        }
        CommitChanges(changes);
    }

    // Adds the cells the active tool affects when it ends at a cell
    // Returns false when Fill or Floor finds no enclosed area, so nothing is affected
    private bool AddToolCells(Vector2Int endCell, enumLevelEditorPlacementMode mode, List<Vector2Int> toolCells)
    {
        Vector2Int startCell = levelEditorIsAnchorSet ? levelEditorAnchorCell : endCell;
        switch (levelEditorTool)
        {
            case enumLevelEditorTool.Line:
                F_Utility_Helper_Grid.AddLineCells(startCell, endCell, toolCells);
                return true;
            case enumLevelEditorTool.Box:
            case enumLevelEditorTool.BoxFilled:
                F_Utility_Helper_Grid.AddBoxCells(startCell, endCell, levelEditorTool == enumLevelEditorTool.BoxFilled, toolCells);
                return true;
            case enumLevelEditorTool.Circle:
            case enumLevelEditorTool.CircleFilled:
                F_Utility_Helper_Grid.AddEllipseCells(startCell, endCell, levelEditorTool == enumLevelEditorTool.CircleFilled, toolCells);
                return true;
            case enumLevelEditorTool.Fill:
                // Placing fills the empty area up to walls and cells already holding this type; erasing clears the connected area of this type
                HashSet<Vector2Int> filledCells = new HashSet<Vector2Int>();
                bool isEnclosed = mode == enumLevelEditorPlacementMode.Place
                    ? F_Utility_Helper_Grid.FloodFill(new[] { endCell }, CanFillCell, false, F_Utility_Config_LevelEditor.cfgLevelEditorFillCellMax, filledCells)
                    : F_Utility_Helper_Grid.FloodFill(new[] { endCell }, CellHasErasable, false, int.MaxValue, filledCells);
                if (isEnclosed)
                {
                    toolCells.AddRange(filledCells);
                }
                return isEnclosed;
            case enumLevelEditorTool.Floor:
                int cellCountBefore = toolCells.Count;
                F_Utility_Helper_Grid.AddStructureFootprintCells(endCell, IsWallCell, F_Utility_Config_LevelEditor.cfgLevelEditorFloorSearchDistance,
                    F_Utility_Config_LevelEditor.cfgLevelEditorFloorDoorwayWidthMax, F_Utility_Config_LevelEditor.cfgLevelEditorFloorCellMax, toolCells);
                return toolCells.Count > cellCountBefore;
            default:
                toolCells.Add(endCell);
                return true;
        }
    }

    private void PaintLine(Vector2Int fromCell, Vector2Int toCell)
    {
        // Steps through every cell between the two, so fast mouse movement leaves no gaps
        levelEditorStrokeLineCells.Clear();
        F_Utility_Helper_Grid.AddLineCells(fromCell, toCell, levelEditorStrokeLineCells);
        foreach (Vector2Int cell in levelEditorStrokeLineCells)
        {
            PaintCell(cell);
        }
    }

    private void PaintCell(Vector2Int cell)
    {
        if (levelEditorPaintedCells.Add(cell))
        {
            ApplyModeAtCell(cell, levelEditorPressMode, levelEditorStrokeChanges);
        }
    }

    private void ApplyModeAtCell(Vector2Int cell, enumLevelEditorPlacementMode mode, List<LevelEditorChange> changes)
    {
        if (mode == enumLevelEditorPlacementMode.Place)
        {
            PlaceAtCell(cell, changes);
        }
        else
        {
            EraseAtCell(cell, changes);
        }
    }

    private void PlaceAtCell(Vector2Int cell, List<LevelEditorChange> changes)
    {
        if (!HasValidPlacementEntry() || CellHasPlacementGroup(cell, levelEditorPlacementEntry, null))
        {
            return;
        }

        F_Logic_LevelObjectData placedData = new F_Logic_LevelObjectData
        {
            levelObjectPrefabId = levelEditorPlacementEntry.prefabId,
            LevelObjectCell = cell,
            levelObjectRotationSteps = levelEditorPlacementRotationSteps
        };

        LevelEditorChange change = new LevelEditorChange { changePlacedId = levelEditorNextPlacedId++, changeBefore = null, changeAfter = placedData };
        ApplyPlacedState(change.changePlacedId, change.changeAfter);
        changes.Add(change);
    }

    // Removes the objects in a cell that placing would conflict with (every object when nothing is chosen to place)
    private void EraseAtCell(Vector2Int cell, List<LevelEditorChange> changes)
    {
        if (!levelEditorCellObjects.TryGetValue(cell, out List<int> cellIds))
        {
            return;
        }

        foreach (int placedId in new List<int>(cellIds))
        {
            F_Logic_LevelObjectData placedData = levelEditorPlacedObjects[placedId].placedData;
            if (!IsErasable(placedData))
            {
                continue;
            }

            LevelEditorChange change = new LevelEditorChange { changePlacedId = placedId, changeBefore = placedData.Clone(), changeAfter = null };
            ApplyPlacedState(placedId, null);
            changes.Add(change);
        }
    }

    // ---------- Cell queries ----------

    // Whether a cell holds an object of the same placement group as the entry, other than the ignored objects (null ignores none)
    private bool CellHasPlacementGroup(Vector2Int cell, F_Utility_Config_LevelPrefabEntry entry, HashSet<int> ignoredIds)
    {
        if (entry == null || !levelEditorCellObjects.TryGetValue(cell, out List<int> cellIds))
        {
            return false;
        }

        foreach (int placedId in cellIds)
        {
            if ((ignoredIds == null || !ignoredIds.Contains(placedId)) &&
                entry.IsSamePlacementGroup(F_Utility_Config_LevelPrefabs.FindEntry(levelEditorPlacedObjects[placedId].placedData.levelObjectPrefabId)))
            {
                return true;
            }
        }
        return false;
    }

    private bool IsWallCell(Vector2Int cell)
    {
        if (!levelEditorCellObjects.TryGetValue(cell, out List<int> cellIds))
        {
            return false;
        }

        foreach (int placedId in cellIds)
        {
            F_Utility_Config_LevelPrefabEntry entry = F_Utility_Config_LevelPrefabs.FindEntry(levelEditorPlacedObjects[placedId].placedData.levelObjectPrefabId);
            if (entry != null && entry.IsWorldLayer(enumWorldShapeLayer.Wall))
            {
                return true;
            }
        }
        return false;
    }

    private bool CanFillCell(Vector2Int cell)
    {
        return HasValidPlacementEntry() && !IsWallCell(cell) && !CellHasPlacementGroup(cell, levelEditorPlacementEntry, null);
    }

    private bool CellHasErasable(Vector2Int cell)
    {
        if (!levelEditorCellObjects.TryGetValue(cell, out List<int> cellIds))
        {
            return false;
        }

        foreach (int placedId in cellIds)
        {
            if (IsErasable(levelEditorPlacedObjects[placedId].placedData))
            {
                return true;
            }
        }
        return false;
    }

    private bool IsErasable(F_Logic_LevelObjectData placedData)
    {
        return !HasValidPlacementEntry() || levelEditorPlacementEntry.IsSamePlacementGroup(F_Utility_Config_LevelPrefabs.FindEntry(placedData.levelObjectPrefabId));
    }

    private void RotateCurrent()
    {
        if (levelEditorTool == enumLevelEditorTool.Select)
        {
            // Each selected object turns in its own cell
            if (!levelEditorIsDragging)
            {
                ApplyAndCommitSelectionChanges(rotatedData =>
                {
                    rotatedData.levelObjectRotationSteps = F_Utility_Helper_Level.WrapRotationSteps(rotatedData.levelObjectRotationSteps + 1);
                    return rotatedData;
                });
            }
            return;
        }

        levelEditorPlacementRotationSteps = F_Utility_Helper_Level.WrapRotationSteps(levelEditorPlacementRotationSteps + 1);
    }

    private void DeleteSelected()
    {
        if (levelEditorTool == enumLevelEditorTool.Select && !levelEditorIsDragging)
        {
            ApplyAndCommitSelectionChanges(deletedData => null);
        }
    }

    private void FinishDrag()
    {
        levelEditorIsDragging = false;
        Vector2Int moveOffset = levelEditorHoveredCell - levelEditorPressCell;

        // Dropping where it started, or where any object would land on a cell already holding its type, puts the selection back
        if (moveOffset == Vector2Int.zero || !CanMoveSelection(moveOffset))
        {
            ShowSelectionAtOffset(Vector2Int.zero);
            return;
        }

        ApplyAndCommitSelectionChanges(movedData =>
        {
            movedData.LevelObjectCell += moveOffset;
            return movedData;
        });
    }

    // Whether every selected object can move by an offset; the selection moves as one, so it only conflicts with unselected objects
    private bool CanMoveSelection(Vector2Int moveOffset)
    {
        foreach (int selectedId in levelEditorSelectedIds)
        {
            F_Logic_LevelObjectData selectedData = levelEditorPlacedObjects[selectedId].placedData;
            if (CellHasPlacementGroup(selectedData.LevelObjectCell + moveOffset, F_Utility_Config_LevelPrefabs.FindEntry(selectedData.levelObjectPrefabId), levelEditorSelectedIds))
            {
                return false;
            }
        }
        return true;
    }

    // Moves the selected objects' previews by an offset without changing their data, for drag feedback
    private void ShowSelectionAtOffset(Vector2Int moveOffset)
    {
        foreach (int selectedId in levelEditorSelectedIds)
        {
            LevelEditorPlacedObject selectedObject = levelEditorPlacedObjects[selectedId];
            if (selectedObject.placedInstance != null)
            {
                F_Utility_Helper_Level.ApplyLevelTransform(selectedObject.placedInstance.transform, GetPrefab(selectedObject.placedData),
                    selectedObject.placedData.LevelObjectCell + moveOffset, selectedObject.placedData.levelObjectRotationSteps);
            }
        }
    }

    private bool CellHasSelectedObject(Vector2Int cell)
    {
        if (!levelEditorCellObjects.TryGetValue(cell, out List<int> cellIds))
        {
            return false;
        }

        foreach (int placedId in cellIds)
        {
            if (levelEditorSelectedIds.Contains(placedId))
            {
                return true;
            }
        }
        return false;
    }

    // Selects every object in the rectangle between the press cell and the cursor, replacing the selection
    private void FinishMarqueeSelection()
    {
        levelEditorIsMarqueeSelecting = false;
        RectInt selectionArea = GetCellArea(levelEditorPressCell, levelEditorHoveredCell);
        levelEditorSelectedIds.Clear();

        // Walks the occupied cells rather than the rectangle, so huge rectangles over sparse levels stay cheap
        foreach (KeyValuePair<Vector2Int, List<int>> cellObjects in levelEditorCellObjects)
        {
            if (selectionArea.Contains(cellObjects.Key))
            {
                levelEditorSelectedIds.UnionWith(cellObjects.Value);
            }
        }
        NotifyStateChanged();
    }

    // Selects the top-most object in a cell, or the next one down when the only selected object is already in that cell
    private void CycleSelection(Vector2Int cell)
    {
        List<int> cellIds = levelEditorCellObjects.TryGetValue(cell, out List<int> indexedIds) ? new List<int>(indexedIds) : new List<int>();

        cellIds.Sort((firstId, secondId) =>
        {
            int sortingComparison = GetTopSortingKey(levelEditorPlacedObjects[secondId].placedInstance)
                .CompareTo(GetTopSortingKey(levelEditorPlacedObjects[firstId].placedInstance));
            return sortingComparison != 0 ? sortingComparison : secondId.CompareTo(firstId);
        });

        int currentIndex = levelEditorSelectedIds.Count == 1 ? cellIds.FindIndex(levelEditorSelectedIds.Contains) : -1;
        levelEditorSelectedIds.Clear();
        if (cellIds.Count > 0)
        {
            levelEditorSelectedIds.Add(cellIds[(currentIndex + 1) % cellIds.Count]);
        }
        NotifyStateChanged();
    }

    // Higher keys draw on top: sorting layer first, then sorting order
    private static long GetTopSortingKey(GameObject instance)
    {
        long topSortingKey = long.MinValue;
        if (instance == null)
        {
            return topSortingKey;
        }

        foreach (Renderer objectRenderer in instance.GetComponentsInChildren<Renderer>())
        {
            long sortingKey = ((long)SortingLayer.GetLayerValueFromID(objectRenderer.sortingLayerID) << levelEditorSortingLayerShift) + objectRenderer.sortingOrder;
            topSortingKey = Math.Max(topSortingKey, sortingKey);
        }
        return topSortingKey;
    }

    // Changes every selected object as one undoable action; the callback receives a copy of each object's data and
    // returns its new state, or null to delete it
    private void ApplyAndCommitSelectionChanges(Func<F_Logic_LevelObjectData, F_Logic_LevelObjectData> getChangedData)
    {
        List<LevelEditorChange> changes = new List<LevelEditorChange>();
        foreach (int selectedId in levelEditorSelectedIds)
        {
            F_Logic_LevelObjectData beforeData = levelEditorPlacedObjects[selectedId].placedData.Clone();
            changes.Add(new LevelEditorChange { changePlacedId = selectedId, changeBefore = beforeData, changeAfter = getChangedData(beforeData.Clone()) });
        }

        foreach (LevelEditorChange change in changes)
        {
            ApplyPlacedState(change.changePlacedId, change.changeAfter);
        }
        CommitChanges(changes);
    }

    private void CommitChanges(List<LevelEditorChange> changes)
    {
        if (changes == null || changes.Count == 0)
        {
            return;
        }

        levelEditorUndoStack.Add(changes);
        if (levelEditorUndoStack.Count > F_Utility_Config_LevelEditor.cfgLevelEditorUndoMax)
        {
            levelEditorUndoStack.RemoveAt(0);
        }

        levelEditorRedoStack.Clear();
        SetDirty();
    }

    // Makes a placed object match a state: creates, moves, rotates, swaps or removes its preview as needed
    private void ApplyPlacedState(int placedId, F_Logic_LevelObjectData stateData)
    {
        levelEditorLevelVersion++;
        levelEditorPlacedObjects.TryGetValue(placedId, out LevelEditorPlacedObject placedObject);
        if (stateData == null)
        {
            if (placedObject != null)
            {
                DestroyInstance(placedObject);
                RemoveFromCellIndex(placedId, placedObject.placedData.LevelObjectCell);
                levelEditorPlacedObjects.Remove(placedId);
            }

            if (levelEditorSelectedIds.Remove(placedId))
            {
                NotifyStateChanged();
            }
            return;
        }

        F_Logic_LevelObjectData storedData = stateData.Clone();
        if (placedObject != null && placedObject.placedData.levelObjectPrefabId == storedData.levelObjectPrefabId)
        {
            RemoveFromCellIndex(placedId, placedObject.placedData.LevelObjectCell);
            AddToCellIndex(placedId, storedData.LevelObjectCell);
            placedObject.placedData = storedData;
            if (placedObject.placedInstance != null)
            {
                F_Utility_Helper_Level.ApplyLevelTransform(placedObject.placedInstance.transform, GetPrefab(storedData),
                    storedData.LevelObjectCell, storedData.levelObjectRotationSteps);
            }
            return;
        }

        if (placedObject != null)
        {
            DestroyInstance(placedObject);
            RemoveFromCellIndex(placedId, placedObject.placedData.LevelObjectCell);
        }

        // Objects whose prefab is missing keep their data, so saving never silently drops them
        GameObject prefab = GetPrefab(storedData);
        GameObject instance = prefab != null
            ? F_Utility_Helper_Level.InstantiatePreviewObject(prefab, storedData.LevelObjectCell, storedData.levelObjectRotationSteps, levelEditorStagingRoot, levelEditorObjectRoot)
            : null;
        if (prefab == null)
        {
            Debug.LogWarning($"F_Logic_LevelEditor: no registered prefab has ID '{storedData.levelObjectPrefabId}'; it is kept in the level but not shown.");
        }

        levelEditorPlacedObjects[placedId] = new LevelEditorPlacedObject { placedData = storedData, placedInstance = instance };
        AddToCellIndex(placedId, storedData.LevelObjectCell);
        levelEditorNextPlacedId = Mathf.Max(levelEditorNextPlacedId, placedId + 1);
    }

    private void AddToCellIndex(int placedId, Vector2Int cell)
    {
        if (!levelEditorCellObjects.TryGetValue(cell, out List<int> cellIds))
        {
            cellIds = new List<int>();
            levelEditorCellObjects.Add(cell, cellIds);
        }
        cellIds.Add(placedId);
    }

    private void RemoveFromCellIndex(int placedId, Vector2Int cell)
    {
        if (levelEditorCellObjects.TryGetValue(cell, out List<int> cellIds) && cellIds.Remove(placedId) && cellIds.Count == 0)
        {
            levelEditorCellObjects.Remove(cell);
        }
    }

    private static void DestroyInstance(LevelEditorPlacedObject placedObject)
    {
        if (placedObject.placedInstance != null)
        {
            Destroy(placedObject.placedInstance);
        }
    }

    private void ClearLevel()
    {
        CancelPress();
        foreach (LevelEditorPlacedObject placedObject in levelEditorPlacedObjects.Values)
        {
            DestroyInstance(placedObject);
        }

        levelEditorPlacedObjects.Clear();
        levelEditorCellObjects.Clear();
        levelEditorLevelVersion++;
        levelEditorUndoStack.Clear();
        levelEditorRedoStack.Clear();
        levelEditorSelectedIds.Clear();
        levelEditorNextPlacedId = levelEditorFirstPlacedId;
    }

    private F_Logic_LevelData BuildLevelData()
    {
        F_Logic_LevelData levelData = new F_Logic_LevelData { levelName = levelEditorLevelName };
        List<int> placedIds = new List<int>(levelEditorPlacedObjects.Keys);
        placedIds.Sort();
        foreach (int placedId in placedIds)
        {
            levelData.levelObjects.Add(levelEditorPlacedObjects[placedId].placedData.Clone());
        }
        return levelData;
    }

    // ---------- Visual feedback ----------

    // Shows what the active tool will do: translucent ghosts where it will place, red cell outlines where it will erase.
    // Only rebuilt when something affecting it changes, since Fill and Floor scan many cells.
    private void UpdatePreview()
    {
        if (levelEditorGhostEntry != levelEditorPlacementEntry)
        {
            DestroyGhosts();
            levelEditorGhostEntry = levelEditorPlacementEntry;
        }

        enumLevelEditorPlacementMode previewMode = GetPreviewMode();
        bool isShown = levelEditorIsPointerInWorld && !levelEditorIsPanning && levelEditorTool != enumLevelEditorTool.Select;
        var previewState = (levelEditorTool, levelEditorHoveredCell, levelEditorIsAnchorSet, levelEditorAnchorCell, previewMode,
            levelEditorPlacementEntry, levelEditorPlacementRotationSteps, levelEditorLevelVersion, isShown);
        if (previewState.Equals(levelEditorPreviewState))
        {
            return;
        }

        levelEditorPreviewState = previewState;
        RebuildPreview(isShown, previewMode);
    }

    private enumLevelEditorPlacementMode GetPreviewMode()
    {
        if (levelEditorIsAnchorSet)
        {
            return levelEditorAnchorMode;
        }

        if (levelEditorIsPressActive)
        {
            return levelEditorPressMode;
        }

        return Input.GetMouseButton(F_Utility_Config_LevelEditor.cfgLevelEditorMouseErase) ? enumLevelEditorPlacementMode.Erase : enumLevelEditorPlacementMode.Place;
    }

    private void RebuildPreview(bool isShown, enumLevelEditorPlacementMode previewMode)
    {
        int previewMax = F_Utility_Config_LevelEditor.cfgLevelEditorPreviewCellMax;
        int ghostCount = 0;
        int eraseBoxCount = 0;
        levelEditorPreviewCells.Clear();
        levelEditorPreviewIsNotEnclosed = false;

        bool isPlacing = previewMode == enumLevelEditorPlacementMode.Place;
        if (isShown && (!isPlacing || HasValidPlacementEntry()))
        {
            levelEditorPreviewIsNotEnclosed = !AddToolCells(levelEditorHoveredCell, previewMode, levelEditorPreviewCells);
            foreach (Vector2Int cell in levelEditorPreviewCells)
            {
                if (isPlacing && ghostCount < previewMax && !CellHasPlacementGroup(cell, levelEditorPlacementEntry, null))
                {
                    ShowGhost(ghostCount++, cell);
                }
                else if (!isPlacing && eraseBoxCount < previewMax)
                {
                    ShowPooledBox(levelEditorEraseBoxes, eraseBoxCount++, levelEditorEraseBoxName, F_Utility_Config_Colours.cfgColourLevelEditorEraseBox, cell);
                }
            }
        }

        for (int ghostIndex = ghostCount; ghostIndex < levelEditorGhosts.Count; ghostIndex++)
        {
            levelEditorGhosts[ghostIndex].SetActive(false);
        }
        HidePooledBoxes(levelEditorEraseBoxes, eraseBoxCount);
    }

    // Ghosts are pooled per placement prefab and reused as the previewed cells change
    private void ShowGhost(int ghostIndex, Vector2Int cell)
    {
        GameObject prefab = levelEditorPlacementEntry.prefabObject;
        if (ghostIndex >= levelEditorGhosts.Count)
        {
            GameObject ghost = F_Utility_Helper_Level.InstantiatePreviewObject(prefab, cell, levelEditorPlacementRotationSteps, levelEditorStagingRoot, levelEditorPreviewRoot);
            ghost.name = prefab.name + levelEditorGhostSuffix;
            F_Utility_Helper_Level.SetPreviewAlpha(ghost, F_Utility_Config_LevelEditor.cfgLevelEditorGhostAlpha);
            levelEditorGhosts.Add(ghost);
        }

        GameObject pooledGhost = levelEditorGhosts[ghostIndex];
        pooledGhost.SetActive(true);
        F_Utility_Helper_Level.ApplyLevelTransform(pooledGhost.transform, prefab, cell, levelEditorPlacementRotationSteps);
    }

    // Cell outlines are pooled per purpose and reused as the outlined cells change
    private void ShowPooledBox(List<LineRenderer> boxPool, int boxIndex, string boxName, Color boxColour, Vector2Int cell)
    {
        if (boxIndex >= boxPool.Count)
        {
            boxPool.Add(CreateHighlightBox(boxName, boxColour));
        }

        SetBoxCell(boxPool[boxIndex], cell, true);
    }

    private static void HidePooledBoxes(List<LineRenderer> boxPool, int firstHiddenIndex)
    {
        for (int boxIndex = firstHiddenIndex; boxIndex < boxPool.Count; boxIndex++)
        {
            boxPool[boxIndex].enabled = false;
        }
    }

    private void DestroyGhosts()
    {
        foreach (GameObject ghost in levelEditorGhosts)
        {
            if (ghost != null)
            {
                Destroy(ghost);
            }
        }
        levelEditorGhosts.Clear();
    }

    private void UpdateHighlightBoxes()
    {
        SetBoxCell(levelEditorHoverBox, levelEditorHoveredCell, levelEditorIsPointerInWorld);

        bool isSelectTool = levelEditorTool == enumLevelEditorTool.Select;
        SetBoxArea(levelEditorMarqueeBox, GetCellArea(levelEditorPressCell, levelEditorHoveredCell), isSelectTool && levelEditorIsMarqueeSelecting);

        // Marks the middle cell of the area being drawn; areas with an even width or height have no single middle cell
        bool isMeasuring = TryGetMeasuredArea(out RectInt measuredArea);
        bool hasCentreCell = isMeasuring && levelEditorIsPointerInWorld &&
                             measuredArea.width % levelEditorCentreDivisor != 0 && measuredArea.height % levelEditorCentreDivisor != 0;
        Vector2Int centreCell = measuredArea.min + new Vector2Int(measuredArea.width / levelEditorCentreDivisor, measuredArea.height / levelEditorCentreDivisor);
        SetBoxCell(levelEditorCentreBox, centreCell, hasCentreCell);

        // One outline per selected cell, following the selection while it is dragged
        levelEditorSelectionCells.Clear();
        if (isSelectTool)
        {
            Vector2Int dragOffset = levelEditorIsDragging ? levelEditorHoveredCell - levelEditorPressCell : Vector2Int.zero;
            foreach (int selectedId in levelEditorSelectedIds)
            {
                levelEditorSelectionCells.Add(levelEditorPlacedObjects[selectedId].placedData.LevelObjectCell + dragOffset);
            }
        }

        int selectionBoxCount = 0;
        foreach (Vector2Int selectionCell in levelEditorSelectionCells)
        {
            if (selectionBoxCount >= F_Utility_Config_LevelEditor.cfgLevelEditorPreviewCellMax)
            {
                break;
            }
            ShowPooledBox(levelEditorSelectionBoxes, selectionBoxCount++, levelEditorSelectionBoxName, F_Utility_Config_Colours.cfgColourLevelEditorSelectionBox, selectionCell);
        }
        HidePooledBoxes(levelEditorSelectionBoxes, selectionBoxCount);
    }

    private LineRenderer CreateHighlightBox(string boxName, Color boxColour)
    {
        GameObject boxObject = new GameObject(boxName);
        boxObject.transform.SetParent(transform, false);

        LineRenderer box = boxObject.AddComponent<LineRenderer>();
        box.useWorldSpace = true;
        box.loop = true;
        box.positionCount = levelEditorBoxCornerCount;
        box.widthMultiplier = F_Utility_Config_LevelEditor.cfgLevelEditorBoxLineWidth;
        box.sharedMaterial = levelEditorBoxMaterial;
        box.startColor = boxColour;
        box.endColor = boxColour;
        box.sortingLayerName = F_Utility_Config_LevelEditor.cfgLevelEditorBoxSortingLayer;
        box.sortingOrder = F_Utility_Config_LevelEditor.cfgLevelEditorBoxSortingOrder;
        box.enabled = false;
        return box;
    }

    private static void SetBoxCell(LineRenderer box, Vector2Int cell, bool isVisible)
    {
        SetBoxArea(box, new RectInt(cell, Vector2Int.one), isVisible);
    }

    // Outlines the outer edge of every cell in an area
    private static void SetBoxArea(LineRenderer box, RectInt cellArea, bool isVisible)
    {
        box.enabled = isVisible;
        if (!isVisible)
        {
            return;
        }

        Rect worldRect = F_Utility_Helper_Level.CellAreaToWorldRect(cellArea);
        box.SetPosition(0, new Vector3(worldRect.xMin, worldRect.yMin, 0f));
        box.SetPosition(1, new Vector3(worldRect.xMin, worldRect.yMax, 0f));
        box.SetPosition(2, new Vector3(worldRect.xMax, worldRect.yMax, 0f));
        box.SetPosition(3, new Vector3(worldRect.xMax, worldRect.yMin, 0f));
    }

    // The inclusive rectangle of cells between two opposite corner cells
    private static RectInt GetCellArea(Vector2Int cornerA, Vector2Int cornerB)
    {
        Vector2Int minCell = Vector2Int.Min(cornerA, cornerB);
        return new RectInt(minCell, Vector2Int.Max(cornerA, cornerB) - minCell + Vector2Int.one);
    }

    // ---------- Utility ----------

    private bool HasValidPlacementEntry()
    {
        return levelEditorPlacementEntry != null && levelEditorPlacementEntry.prefabObject != null;
    }

    private static GameObject GetPrefab(F_Logic_LevelObjectData objectData)
    {
        F_Utility_Config_LevelPrefabEntry entry = F_Utility_Config_LevelPrefabs.FindEntry(objectData.levelObjectPrefabId);
        return entry != null ? entry.prefabObject : null;
    }

    private static string GetDisplayName(string prefabId)
    {
        F_Utility_Config_LevelPrefabEntry entry = F_Utility_Config_LevelPrefabs.FindEntry(prefabId);
        return entry != null ? entry.prefabDisplayName : prefabId;
    }

    private void SetDirty()
    {
        levelEditorIsDirty = true;
        NotifyStateChanged();
    }

    private void NotifyStateChanged()
    {
        OnLevelEditorStateChanged?.Invoke();
    }

    private void MoveCamera(Vector3 worldOffset)
    {
        worldOffset.z = 0f;
        levelEditorCamera.transform.position += worldOffset;
    }

    private Vector3 GetMouseWorldPosition()
    {
        Vector3 mouseWorldPosition = levelEditorCamera.ScreenToWorldPoint(Input.mousePosition);
        mouseWorldPosition.z = 0f;
        return mouseWorldPosition;
    }

    private static bool IsPointerInsideScreen()
    {
        Vector3 mousePosition = Input.mousePosition;
        return mousePosition.x >= 0f && mousePosition.y >= 0f && mousePosition.x <= Screen.width && mousePosition.y <= Screen.height;
    }

    private static bool IsPointerOverGui()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    private static bool IsModifierHeld()
    {
        return Input.GetKey(F_Utility_Config_LevelEditor.cfgLevelEditorKeyModifier) || Input.GetKey(F_Utility_Config_LevelEditor.cfgLevelEditorKeyModifierAlt);
    }

    private static float GetKeyAxis(KeyCode primaryKey, KeyCode alternativeKey)
    {
        return Input.GetKey(primaryKey) || Input.GetKey(alternativeKey) ? 1f : 0f;
    }
}
