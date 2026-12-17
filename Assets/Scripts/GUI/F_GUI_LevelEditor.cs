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
    private static readonly Vector2 guiAnchorTopCentre = new Vector2(0.5f, 1f);
    private static readonly Vector2 guiAnchorMiddleRight = new Vector2(1f, 0.5f);
    private const float guiOverlayLabelOutlineWidth = 0.2f;

    [Header("Privates")]
    private F_Logic_LevelEditor guiLevelEditor;
    private RectTransform guiCanvasRect;
    private TMP_Text guiLevelNameText;
    private TMP_Text guiCursorText;
    private TMP_Text guiAreaWidthText;
    private TMP_Text guiAreaHeightText;
    private GameObject guiFileMenuObject;
    private GameObject guiModalObject;
    private readonly Dictionary<enumLevelEditorTool, Image> guiToolBorders = new Dictionary<enumLevelEditorTool, Image>();
    private readonly Dictionary<F_Utility_Config_LevelPrefabEntry, Image> guiPickerBorders = new Dictionary<F_Utility_Config_LevelPrefabEntry, Image>();
    private readonly Dictionary<enumWorldShape, Image> guiWorldShapeBorders = new Dictionary<enumWorldShape, Image>();
    private readonly Dictionary<enumWorldShape, Button> guiWorldShapeButtons = new Dictionary<enumWorldShape, Button>();
    private readonly List<enumMaterialType> guiWorldMaterialOptions = new List<enumMaterialType>();
    private readonly Dictionary<enumLevelEditorPickerTab, Image> guiPickerTabBorders = new Dictionary<enumLevelEditorPickerTab, Image>();
    private readonly Dictionary<enumLevelEditorPickerTab, GameObject> guiPickerTabPages = new Dictionary<enumLevelEditorPickerTab, GameObject>();
    private TMP_Dropdown guiWorldMaterialDropdown;
    private enumLevelEditorPickerTab guiPickerTab;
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

        TMP_Text placementCaption = F_Utility_Helper_Gui.CreateText("TopBar_PlacementCaption", barFill, F_Utility_Config_LevelEditor.cfgLevelEditorTextPlacementCaption, fontSize, TextAlignmentOptions.MidlineLeft);
        F_Utility_Helper_Gui.PlaceRect(placementCaption.rectTransform, new Vector2(0f, 0.5f), new Vector2(cursorX, 0f), new Vector2(F_Utility_Config_LevelEditor.cfgLevelEditorGuiTopBarCaptionWidth, buttonHeight));
        cursorX += F_Utility_Config_LevelEditor.cfgLevelEditorGuiTopBarCaptionWidth;

        // Square icon buttons, one per tool; a tool without a configured icon shows its name instead
        foreach (enumLevelEditorTool tool in Enum.GetValues(typeof(enumLevelEditorTool)))
        {
            enumLevelEditorTool buttonTool = tool;
            Sprite toolIcon = F_Utility_Config_LevelEditorTools.GetIcon(tool);
            string toolLabel = toolIcon == null ? F_Utility_Helper_Gui.FormatDisplayName(tool.ToString()) : string.Empty;
            float toolButtonWidth = toolIcon == null ? buttonWidth : buttonHeight;
            Button toolButton = F_Utility_Helper_Gui.CreateBorderedOptionButton($"TopBar_Tool_{tool}", barFill, border,
                toolLabel, fontSize, () => guiLevelEditor.SetTool(buttonTool), out Image toolBorder);
            F_Utility_Helper_Gui.PlaceRect((RectTransform)toolButton.transform.parent, new Vector2(0f, 0.5f), new Vector2(cursorX, 0f), new Vector2(toolButtonWidth, buttonHeight));
            if (toolIcon != null)
            {
                CreateToolIcon((RectTransform)toolButton.transform, toolIcon);
            }

            guiToolBorders[tool] = toolBorder;
            cursorX += toolButtonWidth + padding;
        }

        guiLevelNameText = F_Utility_Helper_Gui.CreateText("TopBar_LevelName", barFill, string.Empty, fontSize, TextAlignmentOptions.MidlineRight);
        F_Utility_Helper_Gui.PlaceRect(guiLevelNameText.rectTransform, new Vector2(1f, 0.5f), new Vector2(-padding, 0f), new Vector2(F_Utility_Config_LevelEditor.cfgLevelEditorGuiLevelNameWidth, buttonHeight));

        BuildFileMenu(padding, barHeight, buttonWidth);
    }

    // Fits a tool icon inside its button, keeping the sprite's aspect ratio
    private static void CreateToolIcon(RectTransform buttonFill, Sprite toolIcon)
    {
        RectTransform iconRect = F_Utility_Helper_Gui.CreateRect("TopBar_Tool_Icon", buttonFill);
        F_Utility_Helper_Gui.StretchRect(iconRect, F_Utility_Config_LevelEditor.cfgLevelEditorGuiToolIconPadding);
        Image iconImage = iconRect.gameObject.AddComponent<Image>();
        iconImage.sprite = toolIcon;
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;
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

        // Each entry belongs to one main tab; tabs are generated from the enum so new tabs need no layout changes
        Array pickerTabs = Enum.GetValues(typeof(enumLevelEditorPickerTab));
        Dictionary<enumLevelEditorPickerTab, List<F_Utility_Config_LevelPrefabEntry>> tabEntries = new Dictionary<enumLevelEditorPickerTab, List<F_Utility_Config_LevelPrefabEntry>>();
        foreach (enumLevelEditorPickerTab pickerTab in pickerTabs)
        {
            tabEntries[pickerTab] = new List<F_Utility_Config_LevelPrefabEntry>();
        }

        foreach (F_Utility_Config_LevelPrefabEntry entry in F_Utility_Config_LevelPrefabs.GetEntries())
        {
            if (entry != null && entry.prefabObject != null)
            {
                tabEntries[entry.GetPickerTab()].Add(entry);
            }
        }

        float tabHeight = F_Utility_Config_LevelEditor.cfgLevelEditorGuiPickerTabHeight;
        BuildPickerTabBar(pickerFill, pickerTabs, tabHeight);
        foreach (enumLevelEditorPickerTab pickerTab in pickerTabs)
        {
            RectTransform pageContent = CreatePickerTabPage(pickerTab, pickerFill, padding + tabHeight);
            if (pickerTab == enumLevelEditorPickerTab.World)
            {
                BuildWorldPage(pageContent, tabEntries[pickerTab]);
            }
            else
            {
                BuildCategoryPage(pageContent, tabEntries[pickerTab]);
            }
        }

        SelectPickerTab(F_Utility_Config_LevelEditor.cfgLevelEditorPickerTabDefault);
    }

    // A row of equal-width tab buttons across the top of the picker
    private void BuildPickerTabBar(RectTransform pickerFill, Array pickerTabs, float tabHeight)
    {
        float border = F_Utility_Config_LevelEditor.cfgLevelEditorGuiBorderThickness;
        float padding = F_Utility_Config_LevelEditor.cfgLevelEditorGuiPadding;

        RectTransform tabBarRect = F_Utility_Helper_Gui.CreateRect("Picker_TabBar", pickerFill);
        F_Utility_Helper_Gui.PlaceRectTopStretch(tabBarRect, padding, tabHeight, padding);
        HorizontalLayoutGroup tabLayout = tabBarRect.gameObject.AddComponent<HorizontalLayoutGroup>();
        tabLayout.spacing = padding;
        tabLayout.childControlWidth = true;
        tabLayout.childControlHeight = true;
        tabLayout.childForceExpandWidth = true;
        tabLayout.childForceExpandHeight = true;

        foreach (enumLevelEditorPickerTab pickerTab in pickerTabs)
        {
            enumLevelEditorPickerTab buttonTab = pickerTab;
            F_Utility_Helper_Gui.CreateBorderedOptionButton($"Picker_Tab_{pickerTab}", tabBarRect, border, F_Utility_Helper_Gui.FormatDisplayName(pickerTab.ToString()),
                F_Utility_Config_LevelEditor.cfgLevelEditorGuiFontSize, () => SelectPickerTab(buttonTab), out Image tabBorder);
            guiPickerTabBorders[pickerTab] = tabBorder;
        }
    }

    // Each tab has its own scroll view below the tab bar, so switching tabs keeps each tab's scroll position
    private RectTransform CreatePickerTabPage(enumLevelEditorPickerTab pickerTab, RectTransform pickerFill, float pageTop)
    {
        RectTransform pageRect = F_Utility_Helper_Gui.CreateVerticalScrollView($"Picker_Page_{pickerTab}", pickerFill, F_Utility_Config_LevelEditor.cfgLevelEditorGuiPadding,
            F_Utility_Config_LevelEditor.cfgLevelEditorGuiPickerSpacing, F_Utility_Config_LevelEditor.cfgLevelEditorGuiPickerScrollSensitivity, out RectTransform pageContent,
            F_Utility_Config_LevelEditor.cfgLevelEditorGuiPickerScrollbarWidth, F_Utility_Config_LevelEditor.cfgLevelEditorGuiScrollSmoothSpeed);
        F_Utility_Helper_Gui.StretchRect(pageRect);
        pageRect.offsetMax = new Vector2(0f, -pageTop);
        guiPickerTabPages[pickerTab] = pageRect.gameObject;
        return pageContent;
    }

    // Lists entries grouped under a header per registry folder category
    private void BuildCategoryPage(Transform pageContent, List<F_Utility_Config_LevelPrefabEntry> pageEntries)
    {
        SortedDictionary<string, List<F_Utility_Config_LevelPrefabEntry>> categoryEntries = new SortedDictionary<string, List<F_Utility_Config_LevelPrefabEntry>>(StringComparer.OrdinalIgnoreCase);
        foreach (F_Utility_Config_LevelPrefabEntry entry in pageEntries)
        {
            string categoryPath = entry.prefabCategoryPath ?? string.Empty;
            if (!categoryEntries.TryGetValue(categoryPath, out List<F_Utility_Config_LevelPrefabEntry> entries))
            {
                entries = new List<F_Utility_Config_LevelPrefabEntry>();
                categoryEntries.Add(categoryPath, entries);
            }
            entries.Add(entry);
        }

        foreach (KeyValuePair<string, List<F_Utility_Config_LevelPrefabEntry>> category in categoryEntries)
        {
            CreatePickerHeader(pageContent, category.Key.Replace("/", F_Utility_Config_LevelEditor.cfgLevelEditorTextCategorySeparator), F_Utility_Config_LevelEditor.cfgLevelEditorGuiHeaderFontSize);
            GridLayoutGroup categoryGrid = CreatePickerGrid(pageContent, F_Utility_Config_LevelEditor.cfgLevelEditorGuiPickerCellWidth,
                F_Utility_Config_LevelEditor.cfgLevelEditorGuiPickerCellHeight, F_Utility_Config_LevelEditor.cfgLevelEditorGuiPickerColumns);
            foreach (F_Utility_Config_LevelPrefabEntry entry in category.Value)
            {
                F_Utility_Config_LevelPrefabEntry buttonEntry = entry;
                CreatePickerCell(categoryGrid.transform, entry.prefabDisplayName, entry.prefabIconSprite,
                    () => guiLevelEditor.SetPlacementEntry(buttonEntry), out Image cellBorder, entry.prefabIconLabel);
                guiPickerBorders[entry] = cellBorder;
            }
        }
    }

    // World objects are chosen by shape with the material taken from the dropdown, so every combination needs only one grid of shapes
    private void BuildWorldPage(Transform pageContent, List<F_Utility_Config_LevelPrefabEntry> worldEntries)
    {
        if (worldEntries.Count == 0)
        {
            return;
        }

        float border = F_Utility_Config_LevelEditor.cfgLevelEditorGuiBorderThickness;
        float fontSize = F_Utility_Config_LevelEditor.cfgLevelEditorGuiFontSize;
        float optionHeight = F_Utility_Config_LevelEditor.cfgLevelEditorGuiOptionHeight;
        guiWorldShape = worldEntries[0].prefabWorldShape;
        guiWorldMaterial = worldEntries[0].prefabWorldMaterial;

        List<string> materialLabels = new List<string>();
        foreach (enumMaterialType worldMaterial in Enum.GetValues(typeof(enumMaterialType)))
        {
            if (worldEntries.Exists(entry => entry.prefabWorldMaterial == worldMaterial))
            {
                guiWorldMaterialOptions.Add(worldMaterial);
                materialLabels.Add(F_Utility_Helper_Gui.FormatDisplayName(worldMaterial.ToString()));
            }
        }

        CreatePickerHeader(pageContent, F_Utility_Config_LevelEditor.cfgLevelEditorTextMaterialCaption, F_Utility_Config_LevelEditor.cfgLevelEditorGuiHeaderFontSize);
        guiWorldMaterialDropdown = F_Utility_Helper_Gui.CreateDropdown("Picker_MaterialDropdown", pageContent, materialLabels, fontSize,
            F_Utility_Config_LevelEditor.cfgLevelEditorTextDropdownArrow, F_Utility_Config_LevelEditor.cfgLevelEditorGuiDropdownArrowWidth, optionHeight,
            F_Utility_Config_LevelEditor.cfgLevelEditorGuiDropdownListMaxHeight, F_Utility_Config_LevelEditor.cfgLevelEditorGuiScrollSensitivity, border,
            optionIndex => SelectWorldMaterial(guiWorldMaterialOptions[optionIndex]));
        F_Utility_Helper_Gui.SetPreferredHeight(guiWorldMaterialDropdown, optionHeight);
        guiWorldMaterialDropdown.SetValueWithoutNotify(guiWorldMaterialOptions.IndexOf(guiWorldMaterial));

        CreatePickerHeader(pageContent, F_Utility_Config_LevelEditor.cfgLevelEditorTextShapeCaption, F_Utility_Config_LevelEditor.cfgLevelEditorGuiHeaderFontSize);
        GridLayoutGroup shapeGrid = CreatePickerGrid(pageContent, F_Utility_Config_LevelEditor.cfgLevelEditorGuiPickerCellWidth,
            F_Utility_Config_LevelEditor.cfgLevelEditorGuiPickerCellHeight, F_Utility_Config_LevelEditor.cfgLevelEditorGuiPickerColumns);
        foreach (enumWorldShape worldShape in Enum.GetValues(typeof(enumWorldShape)))
        {
            if (!worldEntries.Exists(entry => entry.prefabWorldShape == worldShape))
            {
                continue;
            }

            enumWorldShape buttonShape = worldShape;
            F_World_ShapeSettings shapeSettings = F_Utility_Config_WorldShapes.GetSettings(worldShape);
            guiWorldShapeButtons[worldShape] = CreatePickerCell(shapeGrid.transform, F_Utility_Helper_Gui.FormatDisplayName(worldShape.ToString()),
                shapeSettings != null ? shapeSettings.shapeSprite : null, () => SelectWorldShape(buttonShape), out Image shapeBorder);
            guiWorldShapeBorders[worldShape] = shapeBorder;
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

    // Creates an icon-and-name picker button; outputs its border so selection can be shown.
    // iconLabel is drawn over the icon, mirroring the label the prefab shows in the world.
    private static Button CreatePickerCell(Transform grid, string cellLabel, Sprite cellIcon, UnityEngine.Events.UnityAction onClick, out Image cellBorder, string iconLabel = null)
    {
        float border = F_Utility_Config_LevelEditor.cfgLevelEditorGuiBorderThickness;
        float padding = F_Utility_Config_LevelEditor.cfgLevelEditorGuiPadding * 0.5f;
        float labelHeight = F_Utility_Config_LevelEditor.cfgLevelEditorGuiPickerLabelHeight;

        Button cellButton = F_Utility_Helper_Gui.CreateBorderedOptionButton("Picker_Cell", grid, border, string.Empty, 0f, onClick, out cellBorder);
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
        return cellButton;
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
        guiCursorText = CreateOverlayLabel("CursorLabel", TextAlignmentOptions.TopLeft, guiAnchorTopLeft, F_Utility_Config_LevelEditor.cfgLevelEditorGuiCursorTextWidth);
        guiAreaWidthText = CreateOverlayLabel("AreaWidthLabel", TextAlignmentOptions.Top, guiAnchorTopCentre, F_Utility_Config_LevelEditor.cfgLevelEditorGuiAreaLabelWidth);
        guiAreaHeightText = CreateOverlayLabel("AreaHeightLabel", TextAlignmentOptions.Right, guiAnchorMiddleRight, F_Utility_Config_LevelEditor.cfgLevelEditorGuiAreaLabelWidth);
    }

    // Outlined text floating over the world, positioned each frame; lines past its box overflow instead of being cut off
    private TMP_Text CreateOverlayLabel(string labelName, TextAlignmentOptions alignment, Vector2 pivot, float labelWidth)
    {
        TMP_Text label = F_Utility_Helper_Gui.CreateText(labelName, guiCanvasRect, string.Empty, F_Utility_Config_LevelEditor.cfgLevelEditorGuiFontSize, alignment);
        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = guiAnchorCentre;
        labelRect.anchorMax = guiAnchorCentre;
        labelRect.pivot = pivot;
        labelRect.sizeDelta = new Vector2(labelWidth, F_Utility_Config_LevelEditor.cfgLevelEditorGuiOptionHeight);
        label.fontStyle = FontStyles.Bold;
        label.outlineWidth = guiOverlayLabelOutlineWidth;
        label.outlineColor = F_Utility_Config_Colours.cfgColourGuiPanelFill;
        label.overflowMode = TextOverflowModes.Overflow;
        return label;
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
        if (isPlacingWorld)
        {
            // Keeps the shape and material controls in step however the world entry was chosen
            guiWorldShape = placementEntry.prefabWorldShape;
            guiWorldMaterial = placementEntry.prefabWorldMaterial;
        }

        if (guiWorldMaterialDropdown != null)
        {
            guiWorldMaterialDropdown.SetValueWithoutNotify(Mathf.Max(0, guiWorldMaterialOptions.IndexOf(guiWorldMaterial)));
        }

        foreach (KeyValuePair<enumWorldShape, Image> shapeBorder in guiWorldShapeBorders)
        {
            SetBorderSelected(shapeBorder.Value, isPlacingWorld && shapeBorder.Key == guiWorldShape);
            guiWorldShapeButtons[shapeBorder.Key].interactable = F_Utility_Config_LevelPrefabs.FindWorldEntry(shapeBorder.Key, guiWorldMaterial) != null;
        }

        string levelName = guiLevelEditor.HasLevelName ? guiLevelEditor.LevelName : F_Utility_Config_LevelEditor.cfgLevelEditorTextUntitled;
        guiLevelNameText.text = F_Utility_Config_LevelEditor.cfgLevelEditorTextLevelPrefix + levelName +
                                (guiLevelEditor.IsDirty ? F_Utility_Config_LevelEditor.cfgLevelEditorTextUnsavedMarker : string.Empty);
    }

    private static void SetBorderSelected(Image border, bool isSelected)
    {
        border.color = isSelected ? F_Utility_Config_Colours.cfgColourLevelEditorBorderSelected : F_Utility_Config_Colours.cfgColourLevelEditorBorderDefault;
    }

    private void SelectPickerTab(enumLevelEditorPickerTab pickerTab)
    {
        guiPickerTab = pickerTab;
        foreach (KeyValuePair<enumLevelEditorPickerTab, GameObject> tabPage in guiPickerTabPages)
        {
            tabPage.Value.SetActive(tabPage.Key == guiPickerTab);
        }

        foreach (KeyValuePair<enumLevelEditorPickerTab, Image> tabBorder in guiPickerTabBorders)
        {
            SetBorderSelected(tabBorder.Value, tabBorder.Key == guiPickerTab);
        }
    }

    // Shapes not made in the chosen material are disabled, so a shape click always has a matching prefab
    private void SelectWorldShape(enumWorldShape worldShape)
    {
        guiWorldShape = worldShape;
        ApplyWorldSelection();
    }

    private void SelectWorldMaterial(enumMaterialType worldMaterial)
    {
        guiWorldMaterial = worldMaterial;
        if (F_Utility_Config_LevelPrefabs.FindWorldEntry(guiWorldShape, guiWorldMaterial) == null)
        {
            // Falls back to the first shape made in this material
            foreach (enumWorldShape worldShape in guiWorldShapeButtons.Keys)
            {
                if (F_Utility_Config_LevelPrefabs.FindWorldEntry(worldShape, guiWorldMaterial) != null)
                {
                    guiWorldShape = worldShape;
                    break;
                }
            }
        }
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
        UpdateAreaLabels(isShown);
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

    // Shows the width under the middle of the drawn area's bottom edge and the height beside the middle of its left edge
    private void UpdateAreaLabels(bool isShown)
    {
        RectInt measuredArea = default;
        bool hasArea = isShown && guiLevelEditor.levelEditorCamera != null && guiLevelEditor.TryGetMeasuredArea(out measuredArea);
        guiAreaWidthText.gameObject.SetActive(hasArea);
        guiAreaHeightText.gameObject.SetActive(hasArea);
        if (!hasArea)
        {
            return;
        }

        Rect worldRect = F_Utility_Helper_Level.CellAreaToWorldRect(measuredArea);
        float labelGap = F_Utility_Config_LevelEditor.cfgLevelEditorGuiAreaLabelGap;
        SetAreaLabel(guiAreaWidthText, string.Format(F_Utility_Config_LevelEditor.cfgLevelEditorTextAreaWidthFormat, measuredArea.width),
            new Vector3(worldRect.center.x, worldRect.yMin, 0f), new Vector2(0f, -labelGap));
        SetAreaLabel(guiAreaHeightText, string.Format(F_Utility_Config_LevelEditor.cfgLevelEditorTextAreaHeightFormat, measuredArea.height),
            new Vector3(worldRect.xMin, worldRect.center.y, 0f), new Vector2(-labelGap, 0f));
    }

    private void SetAreaLabel(TMP_Text label, string labelText, Vector3 worldPoint, Vector2 labelGap)
    {
        if (label.text != labelText)
        {
            label.text = labelText;
        }

        Vector2 screenPoint = guiLevelEditor.levelEditorCamera.WorldToScreenPoint(worldPoint);
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(guiCanvasRect, screenPoint, null, out Vector2 labelLocalPosition))
        {
            label.rectTransform.anchoredPosition = labelLocalPosition + labelGap;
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
