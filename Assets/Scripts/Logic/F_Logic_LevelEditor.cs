using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

/// <summary>
/// In-game level editor. Places registry prefabs on the grid as visual-only previews, provides the single place, paint
/// and select tools with undo/redo, and saves/loads levels as JSON. The interface lives in F_GUI_LevelEditor.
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
    private const string levelEditorGhostSuffix = "_Ghost";
    private const string levelEditorHoverBoxName = "LevelEditor_HoverBox";
    private const string levelEditorSelectionBoxName = "LevelEditor_SelectionBox";
    private const string levelEditorBoxShaderName = "Sprites/Default";
    private const int levelEditorNoSelection = 0;
    private const int levelEditorFirstPlacedId = 1;
    private const int levelEditorBoxCornerCount = 4;
    private const int levelEditorSortingLayerShift = 32;

    [Header("Privates")]
    private readonly Dictionary<int, LevelEditorPlacedObject> levelEditorPlacedObjects = new Dictionary<int, LevelEditorPlacedObject>();
    private readonly List<List<LevelEditorChange>> levelEditorUndoStack = new List<List<LevelEditorChange>>();
    private readonly List<List<LevelEditorChange>> levelEditorRedoStack = new List<List<LevelEditorChange>>();
    private readonly HashSet<Vector2Int> levelEditorPaintedCells = new HashSet<Vector2Int>();
    private List<LevelEditorChange> levelEditorStrokeChanges;
    private F_GUI_LevelEditor levelEditorGui;
    private Transform levelEditorObjectRoot;
    private Transform levelEditorStagingRoot;
    private Material levelEditorBoxMaterial;
    private LineRenderer levelEditorHoverBox;
    private LineRenderer levelEditorSelectionBox;
    private int levelEditorNextPlacedId = levelEditorFirstPlacedId;
    private enumLevelEditorTool levelEditorTool = enumLevelEditorTool.SinglePlace;
    private F_Utility_Config_LevelPrefabEntry levelEditorPlacementEntry;
    private int levelEditorPlacementRotationSteps;
    private GameObject levelEditorGhost;
    private F_Utility_Config_LevelPrefabEntry levelEditorGhostEntry;
    private string levelEditorLevelName;
    private bool levelEditorIsDirty;
    private bool levelEditorIsPointerInWorld;
    private Vector2Int levelEditorHoveredCell;
    private Vector2Int levelEditorLastStrokeCell;
    private int levelEditorSelectedId = levelEditorNoSelection;
    private bool levelEditorIsPressActive;
    private Vector2Int levelEditorPressCell;
    private bool levelEditorPressStartedOnSelection;
    private bool levelEditorIsDragging;
    private bool levelEditorIsPanning;
    private Vector3 levelEditorPanAnchor;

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

        levelEditorBoxMaterial = new Material(Shader.Find(levelEditorBoxShaderName));
        levelEditorHoverBox = CreateHighlightBox(levelEditorHoverBoxName, F_Utility_Config_Colours.cfgColourLevelEditorHoverBox);
        levelEditorSelectionBox = CreateHighlightBox(levelEditorSelectionBoxName, F_Utility_Config_Colours.cfgColourLevelEditorSelectionBox);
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
        UpdateGhost();
        UpdateHighlightBoxes();
    }

    /// <summary>Switches the active tool.</summary>
    public void SetTool(enumLevelEditorTool tool)
    {
        if (tool != enumLevelEditorTool.Select)
        {
            levelEditorSelectedId = levelEditorNoSelection;
        }

        CancelPress();
        levelEditorTool = tool;
        NotifyStateChanged();
    }

    /// <summary>Chooses the prefab to place, switching from Select to Single Place so it can be placed straight away.</summary>
    public void SetPlacementEntry(F_Utility_Config_LevelPrefabEntry entry)
    {
        levelEditorPlacementEntry = entry;
        if (levelEditorTool == enumLevelEditorTool.Select)
        {
            SetTool(enumLevelEditorTool.SinglePlace);
            return;
        }
        NotifyStateChanged();
    }

    /// <summary>Text shown beside the cursor: the selected object in Select, otherwise the prefab being placed.</summary>
    public string GetCursorLabel()
    {
        if (levelEditorTool == enumLevelEditorTool.Select)
        {
            return levelEditorPlacedObjects.TryGetValue(levelEditorSelectedId, out LevelEditorPlacedObject selectedObject)
                ? GetDisplayName(selectedObject.placedData.levelObjectPrefabId)
                : string.Empty;
        }

        return HasValidPlacementEntry() ? levelEditorPlacementEntry.prefabDisplayName : string.Empty;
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
    }

    private void ProcessPointerInput()
    {
        int primaryButton = F_Utility_Config_LevelEditor.cfgLevelEditorMousePrimary;
        if (Input.GetMouseButtonDown(primaryButton) && levelEditorIsPointerInWorld && !levelEditorIsPanning)
        {
            BeginPress();
        }

        if (!levelEditorIsPressActive)
        {
            return;
        }

        if (Input.GetMouseButton(primaryButton))
        {
            ContinuePress();
        }

        if (Input.GetMouseButtonUp(primaryButton))
        {
            EndPress();
        }
    }

    private void BeginPress()
    {
        levelEditorIsPressActive = true;
        levelEditorPressCell = levelEditorHoveredCell;
        levelEditorLastStrokeCell = levelEditorHoveredCell;

        switch (levelEditorTool)
        {
            case enumLevelEditorTool.SinglePlace:
                List<LevelEditorChange> placeChanges = new List<LevelEditorChange>();
                PlaceAtCell(levelEditorPressCell, placeChanges);
                CommitChanges(placeChanges);
                break;
            case enumLevelEditorTool.PaintPlace:
                levelEditorPaintedCells.Clear();
                levelEditorStrokeChanges = new List<LevelEditorChange>();
                PaintCell(levelEditorPressCell);
                break;
            case enumLevelEditorTool.Select:
                levelEditorIsDragging = false;
                levelEditorPressStartedOnSelection = levelEditorPlacedObjects.TryGetValue(levelEditorSelectedId, out LevelEditorPlacedObject selectedObject) &&
                                                     selectedObject.placedData.LevelObjectCell == levelEditorPressCell;
                break;
        }
    }

    private void ContinuePress()
    {
        switch (levelEditorTool)
        {
            case enumLevelEditorTool.PaintPlace:
                if (levelEditorIsPointerInWorld && levelEditorHoveredCell != levelEditorLastStrokeCell)
                {
                    PaintLine(levelEditorLastStrokeCell, levelEditorHoveredCell);
                    levelEditorLastStrokeCell = levelEditorHoveredCell;
                }
                break;
            case enumLevelEditorTool.Select:
                if (levelEditorPressStartedOnSelection && (levelEditorIsDragging || levelEditorHoveredCell != levelEditorPressCell) &&
                    levelEditorPlacedObjects.TryGetValue(levelEditorSelectedId, out LevelEditorPlacedObject draggedObject))
                {
                    levelEditorIsDragging = true;
                    if (draggedObject.placedInstance != null)
                    {
                        F_Utility_Helper_Level.ApplyLevelTransform(draggedObject.placedInstance.transform, GetPrefab(draggedObject.placedData),
                            levelEditorHoveredCell, draggedObject.placedData.levelObjectRotationSteps);
                    }
                }
                break;
        }
    }

    private void EndPress()
    {
        levelEditorIsPressActive = false;
        switch (levelEditorTool)
        {
            case enumLevelEditorTool.PaintPlace:
                CommitChanges(levelEditorStrokeChanges);
                levelEditorStrokeChanges = null;
                break;
            case enumLevelEditorTool.Select:
                if (levelEditorIsDragging)
                {
                    FinishDrag();
                }
                else
                {
                    CycleSelection(levelEditorPressCell);
                }
                break;
        }
    }

    // Ends a press without completing it (tool change, undo), committing any paint already applied so it stays undoable
    private void CancelPress()
    {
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

        if (levelEditorIsDragging && levelEditorPlacedObjects.TryGetValue(levelEditorSelectedId, out LevelEditorPlacedObject draggedObject))
        {
            ApplyPlacedState(levelEditorSelectedId, draggedObject.placedData);
        }
        levelEditorIsDragging = false;
    }

    // ---------- Editing ----------

    private void PaintLine(Vector2Int fromCell, Vector2Int toCell)
    {
        // Steps through every cell between the two, so fast mouse movement leaves no gaps
        Vector2Int cellDelta = toCell - fromCell;
        int stepCount = Mathf.Max(Mathf.Abs(cellDelta.x), Mathf.Abs(cellDelta.y));
        for (int stepIndex = 1; stepIndex <= stepCount; stepIndex++)
        {
            float stepFraction = (float)stepIndex / stepCount;
            PaintCell(fromCell + new Vector2Int(Mathf.RoundToInt(cellDelta.x * stepFraction), Mathf.RoundToInt(cellDelta.y * stepFraction)));
        }
    }

    private void PaintCell(Vector2Int cell)
    {
        if (levelEditorPaintedCells.Add(cell))
        {
            PlaceAtCell(cell, levelEditorStrokeChanges);
        }
    }

    private void PlaceAtCell(Vector2Int cell, List<LevelEditorChange> changes)
    {
        if (!HasValidPlacementEntry() || (!F_Utility_Config_LevelEditor.cfgLevelEditorAllowDuplicateInCell && CellContainsDuplicate(cell)))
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

    private bool CellContainsDuplicate(Vector2Int cell)
    {
        foreach (LevelEditorPlacedObject placedObject in levelEditorPlacedObjects.Values)
        {
            F_Logic_LevelObjectData placedData = placedObject.placedData;
            if (placedData.LevelObjectCell == cell && placedData.levelObjectPrefabId == levelEditorPlacementEntry.prefabId &&
                placedData.levelObjectRotationSteps == levelEditorPlacementRotationSteps)
            {
                return true;
            }
        }
        return false;
    }

    private void RotateCurrent()
    {
        if (levelEditorTool == enumLevelEditorTool.Select)
        {
            if (levelEditorIsDragging || !levelEditorPlacedObjects.TryGetValue(levelEditorSelectedId, out LevelEditorPlacedObject selectedObject))
            {
                return;
            }

            F_Logic_LevelObjectData rotatedData = selectedObject.placedData.Clone();
            rotatedData.levelObjectRotationSteps = F_Utility_Helper_Level.WrapRotationSteps(rotatedData.levelObjectRotationSteps + 1);
            ApplyAndCommitSingleChange(levelEditorSelectedId, selectedObject.placedData.Clone(), rotatedData);
            return;
        }

        levelEditorPlacementRotationSteps = F_Utility_Helper_Level.WrapRotationSteps(levelEditorPlacementRotationSteps + 1);
    }

    private void DeleteSelected()
    {
        if (levelEditorTool != enumLevelEditorTool.Select || levelEditorIsDragging ||
            !levelEditorPlacedObjects.TryGetValue(levelEditorSelectedId, out LevelEditorPlacedObject selectedObject))
        {
            return;
        }

        ApplyAndCommitSingleChange(levelEditorSelectedId, selectedObject.placedData.Clone(), null);
    }

    private void FinishDrag()
    {
        levelEditorIsDragging = false;
        if (!levelEditorPlacedObjects.TryGetValue(levelEditorSelectedId, out LevelEditorPlacedObject draggedObject))
        {
            return;
        }

        if (draggedObject.placedData.LevelObjectCell == levelEditorHoveredCell)
        {
            ApplyPlacedState(levelEditorSelectedId, draggedObject.placedData);
            return;
        }

        F_Logic_LevelObjectData movedData = draggedObject.placedData.Clone();
        movedData.LevelObjectCell = levelEditorHoveredCell;
        ApplyAndCommitSingleChange(levelEditorSelectedId, draggedObject.placedData.Clone(), movedData);
    }

    // Selects the top-most object in a cell, or the next one down when the current selection is already in that cell
    private void CycleSelection(Vector2Int cell)
    {
        List<int> cellIds = new List<int>();
        foreach (KeyValuePair<int, LevelEditorPlacedObject> placedPair in levelEditorPlacedObjects)
        {
            if (placedPair.Value.placedData.LevelObjectCell == cell)
            {
                cellIds.Add(placedPair.Key);
            }
        }

        cellIds.Sort((firstId, secondId) =>
        {
            int sortingComparison = GetTopSortingKey(levelEditorPlacedObjects[secondId].placedInstance)
                .CompareTo(GetTopSortingKey(levelEditorPlacedObjects[firstId].placedInstance));
            return sortingComparison != 0 ? sortingComparison : secondId.CompareTo(firstId);
        });

        int currentIndex = cellIds.IndexOf(levelEditorSelectedId);
        levelEditorSelectedId = cellIds.Count == 0 ? levelEditorNoSelection : cellIds[(currentIndex + 1) % cellIds.Count];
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

    private void ApplyAndCommitSingleChange(int placedId, F_Logic_LevelObjectData beforeData, F_Logic_LevelObjectData afterData)
    {
        LevelEditorChange change = new LevelEditorChange { changePlacedId = placedId, changeBefore = beforeData, changeAfter = afterData };
        ApplyPlacedState(placedId, afterData);
        CommitChanges(new List<LevelEditorChange> { change });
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
        levelEditorPlacedObjects.TryGetValue(placedId, out LevelEditorPlacedObject placedObject);
        if (stateData == null)
        {
            if (placedObject != null)
            {
                DestroyInstance(placedObject);
                levelEditorPlacedObjects.Remove(placedId);
            }

            if (levelEditorSelectedId == placedId)
            {
                levelEditorSelectedId = levelEditorNoSelection;
                NotifyStateChanged();
            }
            return;
        }

        F_Logic_LevelObjectData storedData = stateData.Clone();
        if (placedObject != null && placedObject.placedData.levelObjectPrefabId == storedData.levelObjectPrefabId)
        {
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
        levelEditorNextPlacedId = Mathf.Max(levelEditorNextPlacedId, placedId + 1);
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
        levelEditorUndoStack.Clear();
        levelEditorRedoStack.Clear();
        levelEditorSelectedId = levelEditorNoSelection;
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

    private void UpdateGhost()
    {
        if (levelEditorGhostEntry != levelEditorPlacementEntry && levelEditorGhost != null)
        {
            Destroy(levelEditorGhost);
            levelEditorGhost = null;
        }

        bool isGhostShown = levelEditorIsPointerInWorld && !levelEditorIsPanning && levelEditorTool != enumLevelEditorTool.Select && HasValidPlacementEntry();
        if (!isGhostShown)
        {
            if (levelEditorGhost != null)
            {
                levelEditorGhost.SetActive(false);
            }
            return;
        }

        GameObject prefab = levelEditorPlacementEntry.prefabObject;
        if (levelEditorGhost == null)
        {
            levelEditorGhost = F_Utility_Helper_Level.InstantiatePreviewObject(prefab, levelEditorHoveredCell, levelEditorPlacementRotationSteps, levelEditorStagingRoot, null);
            levelEditorGhost.name = prefab.name + levelEditorGhostSuffix;
            F_Utility_Helper_Level.SetPreviewAlpha(levelEditorGhost, F_Utility_Config_LevelEditor.cfgLevelEditorGhostAlpha);
            levelEditorGhostEntry = levelEditorPlacementEntry;
        }

        levelEditorGhost.SetActive(true);
        F_Utility_Helper_Level.ApplyLevelTransform(levelEditorGhost.transform, prefab, levelEditorHoveredCell, levelEditorPlacementRotationSteps);
    }

    private void UpdateHighlightBoxes()
    {
        SetBoxCell(levelEditorHoverBox, levelEditorHoveredCell, levelEditorIsPointerInWorld);

        bool hasSelection = levelEditorTool == enumLevelEditorTool.Select &&
                            levelEditorPlacedObjects.TryGetValue(levelEditorSelectedId, out LevelEditorPlacedObject selectedObject);
        Vector2Int selectionCell = hasSelection
            ? (levelEditorIsDragging ? levelEditorHoveredCell : levelEditorPlacedObjects[levelEditorSelectedId].placedData.LevelObjectCell)
            : Vector2Int.zero;
        SetBoxCell(levelEditorSelectionBox, selectionCell, hasSelection);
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
        box.enabled = isVisible;
        if (!isVisible)
        {
            return;
        }

        Vector3 cellCentre = F_Utility_Helper_Level.CellToWorld(cell, 0f);
        float halfCell = F_Utility_Config_LevelEditor.cfgLevelEditorCellSize * 0.5f;
        box.SetPosition(0, cellCentre + new Vector3(-halfCell, -halfCell, 0f));
        box.SetPosition(1, cellCentre + new Vector3(-halfCell, halfCell, 0f));
        box.SetPosition(2, cellCentre + new Vector3(halfCell, halfCell, 0f));
        box.SetPosition(3, cellCentre + new Vector3(halfCell, -halfCell, 0f));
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
