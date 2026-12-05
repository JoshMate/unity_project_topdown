using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds and drives the level editor interface in code: the top bar (File menu, tool buttons, level name), the prefab
/// picker down the left, modal dialogs and the cursor label. File actions, tools and picker sections are generated from
/// enums and the prefab registry, so new entries appear without any interface changes.
/// </summary>
[RequireComponent(typeof(F_Logic_LevelEditor))]
public class F_GUI_LevelEditor : MonoBehaviour
{
    [Header("Constants Private")]
    private const string guiCanvasName = "LevelEditor_Canvas";
    private const int guiCanvasSortingOrder = 100;
    private static readonly Vector2 guiAnchorTopLeft = new Vector2(0f, 1f);
    private static readonly Vector2 guiAnchorTopRight = new Vector2(1f, 1f);
    private static readonly Vector2 guiAnchorCentre = new Vector2(0.5f, 0.5f);

    [Header("Privates")]
    private F_Logic_LevelEditor guiLevelEditor;
    private RectTransform guiCanvasRect;
    private TMP_Text guiLevelNameText;
    private TMP_Text guiCursorText;
    private GameObject guiFileMenuObject;
    private GameObject guiModalObject;
    private readonly Dictionary<enumLevelEditorTool, Image> guiToolBorders = new Dictionary<enumLevelEditorTool, Image>();
    private readonly Dictionary<F_Utility_Config_LevelPrefabEntry, Image> guiPickerBorders = new Dictionary<F_Utility_Config_LevelPrefabEntry, Image>();
    private readonly Dictionary<enumWorldShape, Image> guiWorldShapeBorders = new Dictionary<enumWorldShape, Image>();
    private readonly Dictionary<enumMaterialType, Image> guiWorldMaterialBorders = new Dictionary<enumMaterialType, Image>();
    private readonly Dictionary<enumMaterialType, Button> guiWorldMaterialButtons = new Dictionary<enumMaterialType, Button>();
    private enumWorldShape guiWorldShape;
    private enumMaterialType guiWorldMaterial;

    /// <summary>Whether a dialog is open, which blocks world input and hotkeys.</summary>
    public bool IsModalOpen => guiModalObject != null;

    private void Awake()
    {
        guiLevelEditor = GetComponent<F_Logic_LevelEditor>();
        BuildCanvas();
        BuildPicker();
        BuildTopBar();
        BuildCursorText();
        guiLevelEditor.OnLevelEditorStateChanged += RefreshState;
    }

    private void Start()
    {
        RefreshState();
    }

    private void OnDestroy()
    {
        if (guiLevelEditor != null)
        {
            guiLevelEditor.OnLevelEditorStateChanged -= RefreshState;
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(F_Utility_Config_LevelEditor.cfgLevelEditorKeyCancel))
        {
            CloseModal();
            SetFileMenuOpen(false);
        }
    }

    private void LateUpdate()
    {
        UpdateCursorText();
    }

    /// <summary>Saves the level, first asking for a name if it has never been saved.</summary>
    public void RequestSave()
    {
        if (guiLevelEditor.HasLevelName)
        {
            guiLevelEditor.SaveLevel();
            return;
        }

        OpenSaveAsDialog();
    }

    // ---------- Building ----------

    private void BuildCanvas()
    {
        GameObject canvasObject = new GameObject(guiCanvasName, typeof(RectTransform));
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = guiCanvasSortingOrder;

        CanvasScaler canvasScaler = canvasObject.AddComponent<CanvasScaler>();
        canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasScaler.referenceResolution = new Vector2(F_Utility_Config_LevelEditor.cfgLevelEditorGuiReferenceWidth, F_Utility_Config_LevelEditor.cfgLevelEditorGuiReferenceHeight);
        canvasScaler.matchWidthOrHeight = F_Utility_Config_LevelEditor.cfgLevelEditorGuiMatchWidthOrHeight;

        canvasObject.AddComponent<GraphicRaycaster>();
        guiCanvasRect = (RectTransform)canvasObject.transform;
    }

    private void BuildTopBar()
    {
        float barHeight = F_Utility_Config_LevelEditor.cfgLevelEditorGuiTopBarHeight;
        float padding = F_Utility_Config_LevelEditor.cfgLevelEditorGuiPadding;
        float border = F_Utility_Config_LevelEditor.cfgLevelEditorGuiBorderThickness;
        float buttonWidth = F_Utility_Config_LevelEditor.cfgLevelEditorGuiTopBarButtonWidth;
        float fontSize = F_Utility_Config_LevelEditor.cfgLevelEditorGuiFontSize;
        float buttonHeight = barHeight - padding;

        RectTransform barRect = F_Utility_Helper_Gui.CreateBorderedPanel("TopBar", guiCanvasRect, border, out RectTransform barFill);
        F_Utility_Helper_Gui.PlaceRectTopStretch(barRect, 0f, barHeight, 0f);

        float cursorX = padding;
        Button fileButton = F_Utility_Helper_Gui.CreateOptionButton("TopBar_File", barFill, F_Utility_Config_LevelEditor.cfgLevelEditorTextFileMenu, fontSize, ToggleFileMenu);
        F_Utility_Helper_Gui.PlaceRect((RectTransform)fileButton.transform, new Vector2(0f, 0.5f), new Vector2(cursorX, 0f), new Vector2(buttonWidth, buttonHeight));
        cursorX += buttonWidth + F_Utility_Config_LevelEditor.cfgLevelEditorGuiTopBarSectionGap;

        TMP_Text toolsCaption = F_Utility_Helper_Gui.CreateText("TopBar_ToolsCaption", barFill, F_Utility_Config_LevelEditor.cfgLevelEditorTextToolsCaption, fontSize, TextAlignmentOptions.MidlineLeft);
        F_Utility_Helper_Gui.PlaceRect(toolsCaption.rectTransform, new Vector2(0f, 0.5f), new Vector2(cursorX, 0f), new Vector2(F_Utility_Config_LevelEditor.cfgLevelEditorGuiTopBarCaptionWidth, buttonHeight));
        cursorX += F_Utility_Config_LevelEditor.cfgLevelEditorGuiTopBarCaptionWidth;

        foreach (enumLevelEditorTool tool in Enum.GetValues(typeof(enumLevelEditorTool)))
        {
            enumLevelEditorTool buttonTool = tool;
            Button toolButton = F_Utility_Helper_Gui.CreateBorderedOptionButton($"TopBar_Tool_{tool}", barFill, border,
                F_Utility_Helper_Gui.FormatDisplayName(tool.ToString()), fontSize, () => guiLevelEditor.SetTool(buttonTool), out Image toolBorder);
            F_Utility_Helper_Gui.PlaceRect((RectTransform)toolButton.transform.parent, new Vector2(0f, 0.5f), new Vector2(cursorX, 0f), new Vector2(buttonWidth, buttonHeight));
            guiToolBorders[tool] = toolBorder;
            cursorX += buttonWidth + padding;
        }

        guiLevelNameText = F_Utility_Helper_Gui.CreateText("TopBar_LevelName", barFill, string.Empty, fontSize, TextAlignmentOptions.MidlineRight);
        F_Utility_Helper_Gui.PlaceRect(guiLevelNameText.rectTransform, new Vector2(1f, 0.5f), new Vector2(-padding, 0f), new Vector2(F_Utility_Config_LevelEditor.cfgLevelEditorGuiLevelNameWidth, buttonHeight));

        BuildFileMenu(padding, barHeight, buttonWidth);
    }

    private void BuildFileMenu(float menuLeft, float menuTop, float anchorButtonWidth)
    {
        float border = F_Utility_Config_LevelEditor.cfgLevelEditorGuiBorderThickness;
        float padding = F_Utility_Config_LevelEditor.cfgLevelEditorGuiPadding;
        float optionHeight = F_Utility_Config_LevelEditor.cfgLevelEditorGuiOptionHeight;
        float optionSpacing = F_Utility_Config_LevelEditor.cfgLevelEditorGuiOptionSpacing;
        Array fileActions = Enum.GetValues(typeof(enumLevelEditorFileAction));

        // A full-screen invisible backdrop closes the menu when clicking anywhere else
        RectTransform menuRoot = F_Utility_Helper_Gui.CreateRect("FileMenu", guiCanvasRect);
        F_Utility_Helper_Gui.StretchRect(menuRoot);
        Button backdropButton = F_Utility_Helper_Gui.AddImage(menuRoot, F_Utility_Config_Colours.cfgColourLevelEditorInvisible, true).gameObject.AddComponent<Button>();
        backdropButton.transition = Selectable.Transition.None;
        backdropButton.onClick.AddListener(() => SetFileMenuOpen(false));

        float menuHeight = padding * 2f + fileActions.Length * optionHeight + (fileActions.Length - 1) * optionSpacing;
        RectTransform panelRect = F_Utility_Helper_Gui.CreateBorderedPanel("FileMenu_Panel", menuRoot, border, out RectTransform panelFill);
        F_Utility_Helper_Gui.PlaceRect(panelRect, guiAnchorTopLeft, new Vector2(menuLeft, -menuTop), new Vector2(Mathf.Max(F_Utility_Config_LevelEditor.cfgLevelEditorGuiFileMenuWidth, anchorButtonWidth), menuHeight));

        int optionIndex = 0;
        foreach (enumLevelEditorFileAction fileAction in fileActions)
        {
            enumLevelEditorFileAction buttonAction = fileAction;
            Button optionButton = F_Utility_Helper_Gui.CreateOptionButton($"FileMenu_{fileAction}", panelFill,
                F_Utility_Helper_Gui.FormatDisplayName(fileAction.ToString()), F_Utility_Config_LevelEditor.cfgLevelEditorGuiFontSize, () => ExecuteFileAction(buttonAction));
            F_Utility_Helper_Gui.PlaceRectTopStretch((RectTransform)optionButton.transform, padding + optionIndex * (optionHeight + optionSpacing), optionHeight, padding);
            optionIndex++;
        }

        guiFileMenuObject = menuRoot.gameObject;
        guiFileMenuObject.SetActive(false);
    }

    private void BuildPicker()
    {
        float barHeight = F_Utility_Config_LevelEditor.cfgLevelEditorGuiTopBarHeight;
        float border = F_Utility_Config_LevelEditor.cfgLevelEditorGuiBorderThickness;
        float padding = F_Utility_Config_LevelEditor.cfgLevelEditorGuiPadding;

        RectTransform pickerRect = F_Utility_Helper_Gui.CreateBorderedPanel("Picker", guiCanvasRect, border, out RectTransform pickerFill);
        pickerRect.anchorMin = Vector2.zero;
        pickerRect.anchorMax = new Vector2(0f, 1f);
        pickerRect.pivot = guiAnchorTopLeft;
        pickerRect.offsetMin = Vector2.zero;
        pickerRect.offsetMax = new Vector2(F_Utility_Config_LevelEditor.cfgLevelEditorGuiPickerWidth, -(barHeight - border));

        RectTransform scrollRect = F_Utility_Helper_Gui.CreateVerticalScrollView("Picker_Scroll", pickerFill, padding,
            F_Utility_Config_LevelEditor.cfgLevelEditorGuiPickerSpacing, F_Utility_Config_LevelEditor.cfgLevelEditorGuiPickerScrollSensitivity, out RectTransform pickerContent,
            F_Utility_Config_LevelEditor.cfgLevelEditorGuiPickerScrollbarWidth, F_Utility_Config_LevelEditor.cfgLevelEditorGuiScrollSmoothSpeed);
        F_Utility_Helper_Gui.StretchRect(scrollRect);

        List<F_Utility_Config_LevelPrefabEntry> worldEntries = new List<F_Utility_Config_LevelPrefabEntry>();
        SortedDictionary<string, List<F_Utility_Config_LevelPrefabEntry>> categoryEntries = new SortedDictionary<string, List<F_Utility_Config_LevelPrefabEntry>>(StringComparer.OrdinalIgnoreCase);
        foreach (F_Utility_Config_LevelPrefabEntry entry in F_Utility_Config_LevelPrefabs.GetEntries())
        {
            if (entry == null || entry.prefabObject == null)
            {
                continue;
            }

            if (entry.prefabIsWorld)
            {
                worldEntries.Add(entry);
                continue;
            }

            string categoryPath = entry.prefabCategoryPath ?? string.Empty;
            if (!categoryEntries.TryGetValue(categoryPath, out List<F_Utility_Config_LevelPrefabEntry> entries))
            {
                entries = new List<F_Utility_Config_LevelPrefabEntry>();
                categoryEntries.Add(categoryPath, entries);
            }
            entries.Add(entry);
        }

        if (worldEntries.Count > 0)
        {
            BuildWorldSection(pickerContent, worldEntries);
        }

        foreach (KeyValuePair<string, List<F_Utility_Config_LevelPrefabEntry>> category in categoryEntries)
        {
            CreatePickerHeader(pickerContent, category.Key.Replace("/", F_Utility_Config_LevelEditor.cfgLevelEditorTextCategorySeparator), F_Utility_Config_LevelEditor.cfgLevelEditorGuiHeaderFontSize);
            GridLayoutGroup categoryGrid = CreatePickerGrid(pickerContent, F_Utility_Config_LevelEditor.cfgLevelEditorGuiPickerCellWidth,
                F_Utility_Config_LevelEditor.cfgLevelEditorGuiPickerCellHeight, F_Utility_Config_LevelEditor.cfgLevelEditorGuiPickerColumns);
            foreach (F_Utility_Config_LevelPrefabEntry entry in category.Value)
            {
                F_Utility_Config_LevelPrefabEntry buttonEntry = entry;
                guiPickerBorders[entry] = CreatePickerCell(categoryGrid.transform, entry.prefabDisplayName, entry.prefabIconSprite,
                    () => guiLevelEditor.SetPlacementEntry(buttonEntry), entry.prefabIconLabel);
            }
        }
    }

    // World objects are chosen by shape and material, so 60+ combinations need only two short rows of buttons
    private void BuildWorldSection(Transform pickerContent, List<F_Utility_Config_LevelPrefabEntry> worldEntries)
    {
        guiWorldShape = worldEntries[0].prefabWorldShape;
        guiWorldMaterial = worldEntries[0].prefabWorldMaterial;

        CreatePickerHeader(pickerContent, F_Utility_Config_LevelEditor.cfgLevelEditorTextWorldHeader, F_Utility_Config_LevelEditor.cfgLevelEditorGuiHeaderFontSize);
        CreatePickerHeader(pickerContent, F_Utility_Config_LevelEditor.cfgLevelEditorTextShapeCaption, F_Utility_Config_LevelEditor.cfgLevelEditorGuiFontSize);
        GridLayoutGroup shapeGrid = CreatePickerGrid(pickerContent, F_Utility_Config_LevelEditor.cfgLevelEditorGuiPickerCellWidth,
            F_Utility_Config_LevelEditor.cfgLevelEditorGuiPickerCellHeight, F_Utility_Config_LevelEditor.cfgLevelEditorGuiPickerColumns);
        foreach (enumWorldShape worldShape in Enum.GetValues(typeof(enumWorldShape)))
        {
            if (!worldEntries.Exists(entry => entry.prefabWorldShape == worldShape))
            {
                continue;
            }

            enumWorldShape buttonShape = worldShape;
            F_World_ShapeSettings shapeSettings = F_Utility_Config_WorldShapes.GetSettings(worldShape);
            guiWorldShapeBorders[worldShape] = CreatePickerCell(shapeGrid.transform, F_Utility_Helper_Gui.FormatDisplayName(worldShape.ToString()),
                shapeSettings != null ? shapeSettings.shapeSprite : null, () => SelectWorldShape(buttonShape));
        }

        CreatePickerHeader(pickerContent, F_Utility_Config_LevelEditor.cfgLevelEditorTextMaterialCaption, F_Utility_Config_LevelEditor.cfgLevelEditorGuiFontSize);
        GridLayoutGroup materialGrid = CreatePickerGrid(pickerContent, F_Utility_Config_LevelEditor.cfgLevelEditorGuiPickerMaterialCellWidth,
            F_Utility_Config_LevelEditor.cfgLevelEditorGuiOptionHeight, F_Utility_Config_LevelEditor.cfgLevelEditorGuiPickerMaterialColumns);
        foreach (enumMaterialType worldMaterial in Enum.GetValues(typeof(enumMaterialType)))
        {
            if (!worldEntries.Exists(entry => entry.prefabWorldMaterial == worldMaterial))
            {
                continue;
            }

            enumMaterialType buttonMaterial = worldMaterial;
            Button materialButton = F_Utility_Helper_Gui.CreateBorderedOptionButton($"Picker_Material_{worldMaterial}", materialGrid.transform,
                F_Utility_Config_LevelEditor.cfgLevelEditorGuiBorderThickness, F_Utility_Helper_Gui.FormatDisplayName(worldMaterial.ToString()),
                F_Utility_Config_LevelEditor.cfgLevelEditorGuiFontSize, () => SelectWorldMaterial(buttonMaterial), out Image materialBorder);
            guiWorldMaterialBorders[worldMaterial] = materialBorder;
            guiWorldMaterialButtons[worldMaterial] = materialButton;
        }
    }

    private static void CreatePickerHeader(Transform pickerContent, string headerText, float fontSize)
    {
        TMP_Text header = F_Utility_Helper_Gui.CreateText("Picker_Header", pickerContent, headerText, fontSize, TextAlignmentOptions.BottomLeft);
        header.fontStyle = FontStyles.Bold;
        F_Utility_Helper_Gui.SetPreferredHeight(header, F_Utility_Config_LevelEditor.cfgLevelEditorGuiPickerHeaderHeight);
    }

    private static GridLayoutGroup CreatePickerGrid(Transform pickerContent, float cellWidth, float cellHeight, int columnCount)
    {
        return F_Utility_Helper_Gui.CreateGrid("Picker_Grid", pickerContent, new Vector2(cellWidth, cellHeight),
            F_Utility_Config_LevelEditor.cfgLevelEditorGuiPickerSpacing, columnCount);
    }

    // Creates an icon-and-name picker button; returns its border so selection can be shown.
    // iconLabel is drawn over the icon, mirroring the label the prefab shows in the world.
    private static Image CreatePickerCell(Transform grid, string cellLabel, Sprite cellIcon, UnityEngine.Events.UnityAction onClick, string iconLabel = null)
    {
        float border = F_Utility_Config_LevelEditor.cfgLevelEditorGuiBorderThickness;
        float padding = F_Utility_Config_LevelEditor.cfgLevelEditorGuiPadding * 0.5f;
        float labelHeight = F_Utility_Config_LevelEditor.cfgLevelEditorGuiPickerLabelHeight;

        Button cellButton = F_Utility_Helper_Gui.CreateBorderedOptionButton("Picker_Cell", grid, border, string.Empty, 0f, onClick, out Image cellBorder);
        RectTransform cellFill = (RectTransform)cellButton.transform;

        if (cellIcon != null)
        {
            RectTransform iconArea = F_Utility_Helper_Gui.CreateRect("Picker_Cell_IconArea", cellFill);
            F_Utility_Helper_Gui.StretchRect(iconArea, padding);
            iconArea.offsetMin = new Vector2(padding, labelHeight);

            // The icon keeps the sprite's aspect ratio, so the overlaid label lines up with the visible sprite
            RectTransform iconRect = F_Utility_Helper_Gui.CreateRect("Picker_Cell_Icon", iconArea);
            AspectRatioFitter iconFitter = iconRect.gameObject.AddComponent<AspectRatioFitter>();
            iconFitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            iconFitter.aspectRatio = cellIcon.rect.width / cellIcon.rect.height;
            Image iconImage = iconRect.gameObject.AddComponent<Image>();
            iconImage.sprite = cellIcon;
            iconImage.raycastTarget = false;

            if (!string.IsNullOrWhiteSpace(iconLabel))
            {
                CreatePickerIconLabel(iconRect, iconLabel);
            }
        }

        TMP_Text labelText = F_Utility_Helper_Gui.CreateText("Picker_Cell_Label", cellFill, cellLabel, F_Utility_Config_LevelEditor.cfgLevelEditorGuiSmallFontSize, TextAlignmentOptions.Center);
        labelText.textWrappingMode = TextWrappingModes.Normal;
        labelText.rectTransform.anchorMin = Vector2.zero;
        labelText.rectTransform.anchorMax = new Vector2(1f, 0f);
        labelText.rectTransform.pivot = new Vector2(0.5f, 0f);
        labelText.rectTransform.offsetMin = new Vector2(padding, 0f);
        labelText.rectTransform.offsetMax = new Vector2(-padding, labelHeight);
        return cellBorder;
    }

    // Auto-sized text inside the icon, styled like the in-world point label
    private static void CreatePickerIconLabel(RectTransform iconRect, string iconLabel)
    {
        TMP_Text iconLabelText = F_Utility_Helper_Gui.CreateText("Picker_Cell_IconLabel", iconRect, iconLabel,
            F_Utility_Config_LevelEditor.cfgLevelEditorGuiPickerIconLabelFontSizeMax, TextAlignmentOptions.Center);
        iconLabelText.textWrappingMode = TextWrappingModes.Normal;
        iconLabelText.overflowMode = TextOverflowModes.Truncate;
        iconLabelText.enableAutoSizing = true;
        iconLabelText.fontSizeMin = F_Utility_Config_LevelEditor.cfgLevelEditorGuiPickerIconLabelFontSizeMin;
        iconLabelText.fontSizeMax = F_Utility_Config_LevelEditor.cfgLevelEditorGuiPickerIconLabelFontSizeMax;
        iconLabelText.color = F_Utility_Config_Colours.cfgColourPointLabelText;
        iconLabelText.raycastTarget = false;

        float paddingFraction = F_Utility_Config_LevelEditor.cfgLevelEditorGuiPickerIconLabelPaddingFraction;
        RectTransform iconLabelRect = iconLabelText.rectTransform;
        iconLabelRect.anchorMin = Vector2.one * paddingFraction;
        iconLabelRect.anchorMax = Vector2.one * (1f - paddingFraction);
        iconLabelRect.offsetMin = Vector2.zero;
        iconLabelRect.offsetMax = Vector2.zero;
    }

    private void BuildCursorText()
    {
        guiCursorText = F_Utility_Helper_Gui.CreateText("CursorLabel", guiCanvasRect, string.Empty, F_Utility_Config_LevelEditor.cfgLevelEditorGuiFontSize, TextAlignmentOptions.TopLeft);
        RectTransform cursorRect = guiCursorText.rectTransform;
        cursorRect.anchorMin = guiAnchorCentre;
        cursorRect.anchorMax = guiAnchorCentre;
        cursorRect.pivot = guiAnchorTopLeft;
        cursorRect.sizeDelta = new Vector2(F_Utility_Config_LevelEditor.cfgLevelEditorGuiCursorTextWidth, F_Utility_Config_LevelEditor.cfgLevelEditorGuiOptionHeight);
        guiCursorText.fontStyle = FontStyles.Bold;
        guiCursorText.outlineWidth = 0.2f;
        guiCursorText.outlineColor = F_Utility_Config_Colours.cfgColourGuiPanelFill;
    }

    // ---------- State ----------

    private void RefreshState()
    {
        foreach (KeyValuePair<enumLevelEditorTool, Image> toolBorder in guiToolBorders)
        {
            SetBorderSelected(toolBorder.Value, toolBorder.Key == guiLevelEditor.LevelEditorTool);
        }

        F_Utility_Config_LevelPrefabEntry placementEntry = guiLevelEditor.PlacementEntry;
        foreach (KeyValuePair<F_Utility_Config_LevelPrefabEntry, Image> pickerBorder in guiPickerBorders)
        {
            SetBorderSelected(pickerBorder.Value, pickerBorder.Key == placementEntry);
        }

        bool isPlacingWorld = placementEntry != null && placementEntry.prefabIsWorld;
        foreach (KeyValuePair<enumWorldShape, Image> shapeBorder in guiWorldShapeBorders)
        {
            SetBorderSelected(shapeBorder.Value, isPlacingWorld && shapeBorder.Key == guiWorldShape);
        }

        foreach (KeyValuePair<enumMaterialType, Image> materialBorder in guiWorldMaterialBorders)
        {
            SetBorderSelected(materialBorder.Value, isPlacingWorld && materialBorder.Key == guiWorldMaterial);
            guiWorldMaterialButtons[materialBorder.Key].interactable = F_Utility_Config_LevelPrefabs.FindWorldEntry(guiWorldShape, materialBorder.Key) != null;
        }

        string levelName = guiLevelEditor.HasLevelName ? guiLevelEditor.LevelName : F_Utility_Config_LevelEditor.cfgLevelEditorTextUntitled;
        guiLevelNameText.text = F_Utility_Config_LevelEditor.cfgLevelEditorTextLevelPrefix + levelName +
                                (guiLevelEditor.IsDirty ? F_Utility_Config_LevelEditor.cfgLevelEditorTextUnsavedMarker : string.Empty);
    }

    private static void SetBorderSelected(Image border, bool isSelected)
    {
        border.color = isSelected ? F_Utility_Config_Colours.cfgColourLevelEditorBorderSelected : F_Utility_Config_Colours.cfgColourLevelEditorBorderDefault;
    }

    private void SelectWorldShape(enumWorldShape worldShape)
    {
        guiWorldShape = worldShape;
        if (F_Utility_Config_LevelPrefabs.FindWorldEntry(guiWorldShape, guiWorldMaterial) == null)
        {
            // Falls back to the first material that has this shape
            foreach (enumMaterialType worldMaterial in guiWorldMaterialButtons.Keys)
            {
                if (F_Utility_Config_LevelPrefabs.FindWorldEntry(guiWorldShape, worldMaterial) != null)
                {
                    guiWorldMaterial = worldMaterial;
                    break;
                }
            }
        }
        ApplyWorldSelection();
    }

    private void SelectWorldMaterial(enumMaterialType worldMaterial)
    {
        guiWorldMaterial = worldMaterial;
        ApplyWorldSelection();
    }

    private void ApplyWorldSelection()
    {
        F_Utility_Config_LevelPrefabEntry worldEntry = F_Utility_Config_LevelPrefabs.FindWorldEntry(guiWorldShape, guiWorldMaterial);
        if (worldEntry != null)
        {
            guiLevelEditor.SetPlacementEntry(worldEntry);
        }
        RefreshState();
    }

    private void UpdateCursorText()
    {
        bool isShown = guiLevelEditor.IsPointerInWorld && !guiFileMenuObject.activeSelf;
        string cursorLabel = isShown ? guiLevelEditor.GetCursorLabel() : string.Empty;
        if (guiCursorText.text != cursorLabel)
        {
            guiCursorText.text = cursorLabel;
        }

        if (!string.IsNullOrEmpty(cursorLabel) &&
            RectTransformUtility.ScreenPointToLocalPointInRectangle(guiCanvasRect, Input.mousePosition, null, out Vector2 pointerLocalPosition))
        {
            guiCursorText.rectTransform.anchoredPosition = pointerLocalPosition +
                new Vector2(F_Utility_Config_LevelEditor.cfgLevelEditorGuiCursorTextOffsetX, F_Utility_Config_LevelEditor.cfgLevelEditorGuiCursorTextOffsetY);
        }
    }

    // ---------- File menu ----------

    private void ToggleFileMenu()
    {
        SetFileMenuOpen(!guiFileMenuObject.activeSelf);
    }

    private void SetFileMenuOpen(bool isOpen)
    {
        if (guiFileMenuObject != null)
        {
            guiFileMenuObject.SetActive(isOpen);
        }
    }

    private void ExecuteFileAction(enumLevelEditorFileAction fileAction)
    {
        SetFileMenuOpen(false);
        switch (fileAction)
        {
            case enumLevelEditorFileAction.New:
                guiLevelEditor.NewLevel();
                break;
            case enumLevelEditorFileAction.Save:
                RequestSave();
                break;
            case enumLevelEditorFileAction.SaveAs:
                OpenSaveAsDialog();
                break;
            case enumLevelEditorFileAction.Load:
                OpenLoadDialog();
                break;
            case enumLevelEditorFileAction.Exit:
                guiLevelEditor.ExitToMainMenu();
                break;
        }
    }

    // ---------- Dialogs ----------

    private void OpenSaveAsDialog()
    {
        float padding = F_Utility_Config_LevelEditor.cfgLevelEditorGuiPadding;
        float inputHeight = F_Utility_Config_LevelEditor.cfgLevelEditorGuiInputHeight;
        float fontSize = F_Utility_Config_LevelEditor.cfgLevelEditorGuiFontSize;
        RectTransform dialogFill = OpenModal(F_Utility_Config_LevelEditor.cfgLevelEditorTextSaveAsTitle, F_Utility_Config_LevelEditor.cfgLevelEditorGuiDialogNameHeight, out float contentTop);

        TMP_InputField nameInput = F_Utility_Helper_Gui.CreateInputField("Dialog_NameInput", dialogFill, F_Utility_Config_LevelEditor.cfgLevelEditorTextNamePlaceholder,
            fontSize, padding, F_Utility_Config_LevelEditor.cfgLevelEditorNameCharacterLimit);
        F_Utility_Helper_Gui.PlaceRectTopStretch((RectTransform)nameInput.transform, contentTop, inputHeight, padding * 2f);
        nameInput.text = guiLevelEditor.HasLevelName ? guiLevelEditor.LevelName : string.Empty;

        TMP_Text errorText = F_Utility_Helper_Gui.CreateText("Dialog_Error", dialogFill, string.Empty, fontSize, TextAlignmentOptions.MidlineLeft);
        errorText.color = F_Utility_Config_Colours.cfgColourLevelEditorErrorText;
        F_Utility_Helper_Gui.PlaceRectTopStretch(errorText.rectTransform, contentTop + inputHeight + padding, F_Utility_Config_LevelEditor.cfgLevelEditorGuiOptionHeight, padding * 2f);

        void ConfirmName()
        {
            string levelName = F_Utility_Helper_Level.SanitiseLevelName(nameInput.text);
            if (string.IsNullOrEmpty(levelName))
            {
                errorText.text = F_Utility_Config_LevelEditor.cfgLevelEditorTextErrorEmptyName;
                return;
            }

            if (levelName != guiLevelEditor.LevelName && F_Utility_Helper_Level.LevelExists(levelName))
            {
                errorText.text = F_Utility_Config_LevelEditor.cfgLevelEditorTextErrorNameTaken;
                return;
            }

            if (!guiLevelEditor.SaveLevelAs(levelName))
            {
                errorText.text = F_Utility_Config_LevelEditor.cfgLevelEditorTextErrorSaveFailed;
                return;
            }

            CloseModal();
        }

        nameInput.onSubmit.AddListener(_ => ConfirmName());
        CreateDialogFooter(dialogFill, ConfirmName);
        nameInput.ActivateInputField();
    }

    private void OpenLoadDialog()
    {
        float padding = F_Utility_Config_LevelEditor.cfgLevelEditorGuiPadding;
        float optionHeight = F_Utility_Config_LevelEditor.cfgLevelEditorGuiOptionHeight;
        RectTransform dialogFill = OpenModal(F_Utility_Config_LevelEditor.cfgLevelEditorTextLoadTitle, F_Utility_Config_LevelEditor.cfgLevelEditorGuiDialogListHeight, out float contentTop);

        RectTransform listRect = F_Utility_Helper_Gui.CreateVerticalScrollView("Dialog_LevelList", dialogFill, 0f,
            F_Utility_Config_LevelEditor.cfgLevelEditorGuiOptionSpacing, F_Utility_Config_LevelEditor.cfgLevelEditorGuiScrollSensitivity, out RectTransform listContent);
        F_Utility_Helper_Gui.StretchRect(listRect);
        listRect.offsetMin = new Vector2(padding * 2f, optionHeight + padding * 3f);
        listRect.offsetMax = new Vector2(-padding * 2f, -contentTop);

        List<string> levelNames = F_Utility_Helper_Level.GetLevelNames();
        if (levelNames.Count == 0)
        {
            TMP_Text emptyText = F_Utility_Helper_Gui.CreateText("Dialog_NoLevels", listContent, F_Utility_Config_LevelEditor.cfgLevelEditorTextNoLevels,
                F_Utility_Config_LevelEditor.cfgLevelEditorGuiFontSize, TextAlignmentOptions.Center);
            F_Utility_Helper_Gui.SetPreferredHeight(emptyText, optionHeight);
        }

        foreach (string levelName in levelNames)
        {
            string buttonLevelName = levelName;
            Button levelButton = F_Utility_Helper_Gui.CreateOptionButton($"Dialog_Level_{levelName}", listContent, levelName,
                F_Utility_Config_LevelEditor.cfgLevelEditorGuiFontSize, () =>
                {
                    guiLevelEditor.LoadLevel(buttonLevelName);
                    CloseModal();
                });
            F_Utility_Helper_Gui.SetPreferredHeight(levelButton, optionHeight);
        }

        CreateDialogFooter(dialogFill, null);
    }

    // Opens a centred modal dialog over a dimmed backdrop; returns the dialog fill and where content below the title starts
    private RectTransform OpenModal(string title, float dialogHeight, out float contentTop)
    {
        CloseModal();
        SetFileMenuOpen(false);
        float padding = F_Utility_Config_LevelEditor.cfgLevelEditorGuiPadding;
        float titleHeight = F_Utility_Config_LevelEditor.cfgLevelEditorGuiDialogTitleHeight;

        RectTransform backdropRect = F_Utility_Helper_Gui.CreateRect("Modal", guiCanvasRect);
        F_Utility_Helper_Gui.StretchRect(backdropRect);
        F_Utility_Helper_Gui.AddImage(backdropRect, F_Utility_Config_Colours.cfgColourLevelEditorModalBackdrop, true);
        guiModalObject = backdropRect.gameObject;

        RectTransform dialogRect = F_Utility_Helper_Gui.CreateBorderedPanel("Modal_Dialog", backdropRect, F_Utility_Config_LevelEditor.cfgLevelEditorGuiBorderThickness, out RectTransform dialogFill);
        F_Utility_Helper_Gui.PlaceRect(dialogRect, guiAnchorCentre, Vector2.zero, new Vector2(F_Utility_Config_LevelEditor.cfgLevelEditorGuiDialogWidth, dialogHeight));

        TMP_Text titleText = F_Utility_Helper_Gui.CreateText("Modal_Title", dialogFill, title, F_Utility_Config_LevelEditor.cfgLevelEditorGuiHeaderFontSize, TextAlignmentOptions.MidlineLeft);
        titleText.fontStyle = FontStyles.Bold;
        F_Utility_Helper_Gui.PlaceRectTopStretch(titleText.rectTransform, padding, titleHeight, padding * 2f);

        RectTransform separatorRect = F_Utility_Helper_Gui.CreateRect("Modal_Separator", dialogFill);
        F_Utility_Helper_Gui.AddImage(separatorRect, F_Utility_Config_Colours.cfgColourGuiSeparator, false);
        F_Utility_Helper_Gui.PlaceRectTopStretch(separatorRect, padding + titleHeight, F_Utility_Config_LevelEditor.cfgLevelEditorGuiBorderThickness, padding * 2f);

        contentTop = padding * 2f + titleHeight + F_Utility_Config_LevelEditor.cfgLevelEditorGuiBorderThickness;
        return dialogFill;
    }

    // Adds Cancel (and Confirm when a callback is given) along the bottom of a dialog
    private void CreateDialogFooter(RectTransform dialogFill, UnityEngine.Events.UnityAction onConfirm)
    {
        float padding = F_Utility_Config_LevelEditor.cfgLevelEditorGuiPadding;
        Vector2 buttonSize = new Vector2(F_Utility_Config_LevelEditor.cfgLevelEditorGuiTopBarButtonWidth, F_Utility_Config_LevelEditor.cfgLevelEditorGuiOptionHeight);
        Vector2 bottomRight = new Vector2(1f, 0f);

        Button cancelButton = F_Utility_Helper_Gui.CreateOptionButton("Modal_Cancel", dialogFill, F_Utility_Config_LevelEditor.cfgLevelEditorTextCancel,
            F_Utility_Config_LevelEditor.cfgLevelEditorGuiFontSize, CloseModal);
        F_Utility_Helper_Gui.PlaceRect((RectTransform)cancelButton.transform, bottomRight, new Vector2(-padding * 2f, padding * 2f), buttonSize);

        if (onConfirm == null)
        {
            return;
        }

        Button confirmButton = F_Utility_Helper_Gui.CreateOptionButton("Modal_Confirm", dialogFill, F_Utility_Config_LevelEditor.cfgLevelEditorTextConfirm,
            F_Utility_Config_LevelEditor.cfgLevelEditorGuiFontSize, onConfirm);
        F_Utility_Helper_Gui.PlaceRect((RectTransform)confirmButton.transform, bottomRight, new Vector2(-(padding * 3f + buttonSize.x), padding * 2f), buttonSize);
    }

    private void CloseModal()
    {
        if (guiModalObject != null)
        {
            Destroy(guiModalObject);
            guiModalObject = null;
        }
    }
}
