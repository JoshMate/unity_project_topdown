using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>Shared helpers for building runtime GUI elements in the monochrome GUI theme.</summary>
public static class F_Utility_Helper_Gui
{
    [Header("Constants Private")]
    private const string guiFillSuffix = "_Fill";
    private const string guiLabelSuffix = "_Label";
    private const string guiViewportSuffix = "_Viewport";
    private const string guiContentSuffix = "_Content";
    private const string guiScrollbarSuffix = "_Scrollbar";
    private const string guiSlidingAreaSuffix = "_SlidingArea";
    private const string guiHandleSuffix = "_Handle";
    private const string guiTextAreaSuffix = "_TextArea";
    private const string guiPlaceholderSuffix = "_Placeholder";
    private const string guiTextSuffix = "_Text";
    private const string guiArrowSuffix = "_Arrow";
    private const string guiTemplateSuffix = "_Template";
    private const string guiItemSuffix = "_Item";
    private const string guiColouredTextFormat = "<color=#{0}>{1}</color>";
    private const float guiButtonFadeDuration = 0.05f;
    private const float guiLabelHorizontalPadding = 6f;

    /// <summary>Anchors a rect to the area a sprite occupies within its source texture, so the sprite's surrounding empty space is preserved when the parent is scaled.</summary>
    /// <param name="rect">The rect to anchor; it fills the parent, which represents the full source texture.</param>
    /// <param name="sprite">The sprite whose texture rect defines the occupied area. When null, the rect stretches to the full parent.</param>
    public static void AnchorRectToSpriteArea(RectTransform rect, Sprite sprite)
    {
        Vector2 anchorMin = Vector2.zero;
        Vector2 anchorMax = Vector2.one;

        if (sprite != null && sprite.texture != null && sprite.texture.width > 0 && sprite.texture.height > 0)
        {
            Rect spriteRect = sprite.rect;
            float textureWidth = sprite.texture.width;
            float textureHeight = sprite.texture.height;
            anchorMin = new Vector2(spriteRect.xMin / textureWidth, spriteRect.yMin / textureHeight);
            anchorMax = new Vector2(spriteRect.xMax / textureWidth, spriteRect.yMax / textureHeight);
        }

        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    /// <summary>Turns an enum or PascalCase name into spaced display text, e.g. "SinglePlace" becomes "Single Place".</summary>
    public static string FormatDisplayName(string pascalCaseName)
    {
        StringBuilder displayName = new StringBuilder(pascalCaseName.Length + 4);
        for (int characterIndex = 0; characterIndex < pascalCaseName.Length; characterIndex++)
        {
            char character = pascalCaseName[characterIndex];
            if (characterIndex > 0 && char.IsUpper(character) && !char.IsUpper(pascalCaseName[characterIndex - 1]))
            {
                displayName.Append(' ');
            }
            displayName.Append(character);
        }
        return displayName.ToString();
    }

    /// <summary>Colours text by the sign of its number: green when positive, red when negative, unchanged when zero.</summary>
    /// <param name="text">The text to colour, shown in a rich text label.</param>
    /// <param name="signedValue">The number the text describes.</param>
    public static string ColourTextBySign(string text, float signedValue)
    {
        if (Mathf.Approximately(signedValue, 0f))
        {
            return text;
        }

        Color textColour = signedValue > 0f ? F_Utility_Config_Colours.cfgColourGuiTextPositive : F_Utility_Config_Colours.cfgColourGuiTextNegative;
        return string.Format(guiColouredTextFormat, ColorUtility.ToHtmlStringRGB(textColour), text);
    }

    /// <summary>Creates an empty UI object with a RectTransform under a parent.</summary>
    public static RectTransform CreateRect(string name, Transform parent)
    {
        GameObject rectObject = new GameObject(name, typeof(RectTransform));
        rectObject.transform.SetParent(parent, false);
        return (RectTransform)rectObject.transform;
    }

    /// <summary>Stretches a rect to fill its parent, inset equally on every side.</summary>
    public static void StretchRect(RectTransform rect, float inset = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }

    /// <summary>Anchors and pivots a rect at one point of its parent with a fixed size.</summary>
    /// <param name="rect">The rect to place.</param>
    /// <param name="anchor">Normalised anchor and pivot, e.g. (0, 1) for the top left.</param>
    /// <param name="position">Offset from the anchor.</param>
    /// <param name="size">Width and height.</param>
    public static void PlaceRect(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    /// <summary>Stretches a rect across its parent's width at a fixed distance from the top.</summary>
    public static void PlaceRectTopStretch(RectTransform rect, float top, float height, float horizontalPadding)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(horizontalPadding, -(top + height));
        rect.offsetMax = new Vector2(-horizontalPadding, -top);
    }

    /// <summary>Adds a solid colour image to a rect.</summary>
    public static Image AddImage(RectTransform rect, Color colour, bool raycastTarget)
    {
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = colour;
        image.raycastTarget = raycastTarget;
        return image;
    }

    /// <summary>Creates the bordered panel used by the tooltip and menus: a border colour image with an inset fill.</summary>
    /// <param name="fillRect">The inner fill, where content should be added.</param>
    /// <returns>The outer panel rect, which carries the border image.</returns>
    public static RectTransform CreateBorderedPanel(string name, Transform parent, float borderThickness, out RectTransform fillRect)
    {
        RectTransform panelRect = CreateRect(name, parent);
        AddImage(panelRect, F_Utility_Config_Colours.cfgColourGuiPanelBorder, true);
        fillRect = CreateRect(name + guiFillSuffix, panelRect);
        StretchRect(fillRect, borderThickness);
        AddImage(fillRect, F_Utility_Config_Colours.cfgColourGuiPanelFill, false);
        return panelRect;
    }

    /// <summary>Creates a non-interactive text element in the GUI text colour.</summary>
    public static TextMeshProUGUI CreateText(string name, Transform parent, string text, float fontSize, TextAlignmentOptions alignment)
    {
        RectTransform textRect = CreateRect(name, parent);
        TextMeshProUGUI createdText = textRect.gameObject.AddComponent<TextMeshProUGUI>();
        createdText.text = text;
        createdText.fontSize = fontSize;
        createdText.alignment = alignment;
        createdText.color = F_Utility_Config_Colours.cfgColourGuiText;
        createdText.raycastTarget = false;
        createdText.textWrappingMode = TextWrappingModes.NoWrap;
        createdText.overflowMode = TextOverflowModes.Ellipsis;
        return createdText;
    }

    /// <summary>Applies the shared option tints (highlight and pressed multipliers over the base colour) to a button, scrollbar or other selectable.</summary>
    /// <param name="isHighlightedWhenSelected">Tints the selected state like the hover state. Use for selectables that are selected on hover,
    /// such as dropdown list options, since Unity shows the selected state over the hover state.</param>
    public static void ApplyOptionColours(Selectable button, bool isHighlightedWhenSelected = false)
    {
        float highlight = F_Utility_Config_Colours.cfgColourGuiOptionHighlightMultiplier;
        float pressed = F_Utility_Config_Colours.cfgColourGuiOptionPressedMultiplier;
        Color highlightColour = new Color(highlight, highlight, highlight, 1f);
        ColorBlock optionColours = button.colors;
        optionColours.normalColor = F_Utility_Config_Colours.cfgColourWhite;
        optionColours.highlightedColor = highlightColour;
        optionColours.pressedColor = new Color(pressed, pressed, pressed, 1f);
        optionColours.selectedColor = isHighlightedWhenSelected ? highlightColour : F_Utility_Config_Colours.cfgColourWhite;
        optionColours.fadeDuration = guiButtonFadeDuration;
        button.colors = optionColours;
    }

    /// <summary>Creates an option button in the shared style, optionally with a centred label.</summary>
    /// <param name="label">Label text; no label is created when empty.</param>
    /// <param name="onClick">Click callback; may be null.</param>
    public static Button CreateOptionButton(string name, Transform parent, string label, float fontSize, UnityAction onClick)
    {
        RectTransform buttonRect = CreateRect(name, parent);
        Image background = AddImage(buttonRect, F_Utility_Config_Colours.cfgColourGuiOptionBackground, true);
        Button button = buttonRect.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        ApplyOptionColours(button);
        if (onClick != null)
        {
            button.onClick.AddListener(onClick);
        }

        if (!string.IsNullOrEmpty(label))
        {
            TextMeshProUGUI labelText = CreateText(name + guiLabelSuffix, buttonRect, label, fontSize, TextAlignmentOptions.Center);
            StretchRect(labelText.rectTransform);
            labelText.rectTransform.offsetMin = new Vector2(guiLabelHorizontalPadding, 0f);
            labelText.rectTransform.offsetMax = new Vector2(-guiLabelHorizontalPadding, 0f);
        }

        return button;
    }

    /// <summary>Creates an option button inside a border whose colour can show a selected state.</summary>
    /// <param name="borderImage">The border image; recolour it to show selection.</param>
    /// <returns>The button on the inner fill. Its parent is the outer rect to size and position.</returns>
    public static Button CreateBorderedOptionButton(string name, Transform parent, float borderThickness, string label, float fontSize, UnityAction onClick, out Image borderImage)
    {
        RectTransform borderRect = CreateRect(name, parent);
        borderImage = AddImage(borderRect, F_Utility_Config_Colours.cfgColourLevelEditorBorderDefault, false);
        Button button = CreateOptionButton(name + guiFillSuffix, borderRect, label, fontSize, onClick);
        StretchRect((RectTransform)button.transform, borderThickness);
        return button;
    }

    /// <summary>Creates a vertical scroll view whose content grows with its children; mouse wheel scrolling glides smoothly.</summary>
    /// <param name="scrollSensitivity">Pixels scrolled per mouse wheel notch.</param>
    /// <param name="contentRect">The content rect; add children here. It has a VerticalLayoutGroup.</param>
    /// <param name="scrollbarWidth">Width of a vertical scrollbar on the right, shown only when the content overflows; 0 for none.</param>
    /// <param name="scrollSmoothSpeed">How quickly wheel scrolling glides to its target; higher is faster.</param>
    /// <returns>The scroll view rect to size and position.</returns>
    public static RectTransform CreateVerticalScrollView(string name, Transform parent, float padding, float spacing, float scrollSensitivity, out RectTransform contentRect,
        float scrollbarWidth = 0f, float scrollSmoothSpeed = F_GUI_SmoothScrollRect.scrollSmoothSpeedDefault)
    {
        RectTransform scrollRectTransform = CreateRect(name, parent);
        F_GUI_SmoothScrollRect scrollRect = scrollRectTransform.gameObject.AddComponent<F_GUI_SmoothScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = scrollSensitivity;
        scrollRect.scrollSmoothSpeed = scrollSmoothSpeed;

        RectTransform viewportRect = CreateRect(name + guiViewportSuffix, scrollRectTransform);
        StretchRect(viewportRect);
        AddImage(viewportRect, F_Utility_Config_Colours.cfgColourLevelEditorInvisible, true);
        viewportRect.gameObject.AddComponent<RectMask2D>();

        contentRect = CreateRect(name + guiContentSuffix, viewportRect);
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.offsetMin = Vector2.zero;
        contentRect.offsetMax = Vector2.zero;

        VerticalLayoutGroup contentLayout = contentRect.gameObject.AddComponent<VerticalLayoutGroup>();
        int paddingPixels = Mathf.RoundToInt(padding);
        contentLayout.padding = new RectOffset(paddingPixels, paddingPixels, paddingPixels, paddingPixels);
        contentLayout.spacing = spacing;
        contentLayout.childControlWidth = true;
        contentLayout.childControlHeight = true;
        contentLayout.childForceExpandWidth = true;
        contentLayout.childForceExpandHeight = false;

        ContentSizeFitter contentFitter = contentRect.gameObject.AddComponent<ContentSizeFitter>();
        contentFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scrollRect.viewport = viewportRect;
        scrollRect.content = contentRect;

        if (scrollbarWidth > 0f)
        {
            // The scroll rect narrows the viewport to make room for the scrollbar, and widens it again when nothing overflows
            scrollRect.verticalScrollbar = CreateVerticalScrollbar(name + guiScrollbarSuffix, scrollRectTransform, scrollbarWidth);
            scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
            scrollRect.verticalScrollbarSpacing = 0f;
        }

        return scrollRectTransform;
    }

    /// <summary>Creates a vertical scrollbar in the shared style, anchored to the right edge of its parent.</summary>
    public static Scrollbar CreateVerticalScrollbar(string name, Transform parent, float width)
    {
        RectTransform scrollbarRect = CreateRect(name, parent);
        scrollbarRect.anchorMin = new Vector2(1f, 0f);
        scrollbarRect.anchorMax = Vector2.one;
        scrollbarRect.pivot = new Vector2(1f, 0.5f);
        scrollbarRect.anchoredPosition = Vector2.zero;
        scrollbarRect.sizeDelta = new Vector2(width, 0f);
        AddImage(scrollbarRect, F_Utility_Config_Colours.cfgColourGuiOptionBackground, true);

        RectTransform slidingAreaRect = CreateRect(name + guiSlidingAreaSuffix, scrollbarRect);
        StretchRect(slidingAreaRect);
        RectTransform handleRect = CreateRect(name + guiHandleSuffix, slidingAreaRect);
        StretchRect(handleRect);
        Image handleImage = AddImage(handleRect, F_Utility_Config_Colours.cfgColourGuiSeparator, true);

        Scrollbar scrollbar = scrollbarRect.gameObject.AddComponent<Scrollbar>();
        scrollbar.handleRect = handleRect;
        scrollbar.targetGraphic = handleImage;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.navigation = new Navigation { mode = Navigation.Mode.None };
        ApplyOptionColours(scrollbar);
        return scrollbar;
    }

    /// <summary>Adds a fixed preferred height to an element inside a layout group.</summary>
    public static void SetPreferredHeight(Component element, float preferredHeight)
    {
        LayoutElement layoutElement = element.GetComponent<LayoutElement>();
        if (layoutElement == null)
        {
            layoutElement = element.gameObject.AddComponent<LayoutElement>();
        }
        layoutElement.preferredHeight = preferredHeight;
        layoutElement.minHeight = preferredHeight;
    }

    /// <summary>Creates a fixed-column grid for use inside a vertical layout group.</summary>
    public static GridLayoutGroup CreateGrid(string name, Transform parent, Vector2 cellSize, float spacing, int columnCount)
    {
        RectTransform gridRect = CreateRect(name, parent);
        GridLayoutGroup grid = gridRect.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = cellSize;
        grid.spacing = new Vector2(spacing, spacing);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = columnCount;
        return grid;
    }

    /// <summary>Creates a dropdown in the shared option style; its list opens below and scrolls when taller than the maximum height.</summary>
    /// <param name="optionLabels">Display text for each option, in order.</param>
    /// <param name="arrowText">Text drawn at the right edge to show it opens a list.</param>
    /// <param name="arrowWidth">Width reserved for the arrow text.</param>
    /// <param name="optionHeight">Height of each option in the open list.</param>
    /// <param name="listMaxHeight">Tallest the open list may grow before scrolling.</param>
    /// <param name="scrollSensitivity">Pixels scrolled per mouse wheel notch in the open list.</param>
    /// <param name="onValueChanged">Called with the chosen option index; may be null.</param>
    /// <returns>The dropdown; size and position its RectTransform.</returns>
    /// <param name="borderThickness">Border around the open list.</param>
    public static TMP_Dropdown CreateDropdown(string name, Transform parent, List<string> optionLabels, float fontSize, string arrowText,
        float arrowWidth, float optionHeight, float listMaxHeight, float scrollSensitivity, float borderThickness, UnityAction<int> onValueChanged)
    {
        RectTransform dropdownRect = CreateRect(name, parent);
        // Built inactive so the dropdown initialises only once its parts are assigned
        dropdownRect.gameObject.SetActive(false);
        Image background = AddImage(dropdownRect, F_Utility_Config_Colours.cfgColourGuiOptionBackground, true);

        TextMeshProUGUI captionText = CreateText(name + guiLabelSuffix, dropdownRect, string.Empty, fontSize, TextAlignmentOptions.MidlineLeft);
        StretchRect(captionText.rectTransform);
        captionText.rectTransform.offsetMin = new Vector2(guiLabelHorizontalPadding, 0f);
        captionText.rectTransform.offsetMax = new Vector2(-arrowWidth, 0f);

        TextMeshProUGUI arrow = CreateText(name + guiArrowSuffix, dropdownRect, arrowText, fontSize, TextAlignmentOptions.Center);
        arrow.rectTransform.anchorMin = new Vector2(1f, 0f);
        arrow.rectTransform.anchorMax = Vector2.one;
        arrow.rectTransform.pivot = new Vector2(1f, 0.5f);
        arrow.rectTransform.anchoredPosition = Vector2.zero;
        arrow.rectTransform.sizeDelta = new Vector2(arrowWidth, 0f);

        // The list template hangs below the dropdown; TMP_Dropdown clones it when opened and shrinks it to fit fewer options
        RectTransform templateRect = CreateBorderedPanel(name + guiTemplateSuffix, dropdownRect, borderThickness, out RectTransform templateFill);
        templateRect.anchorMin = Vector2.zero;
        templateRect.anchorMax = new Vector2(1f, 0f);
        templateRect.pivot = new Vector2(0.5f, 1f);
        templateRect.anchoredPosition = Vector2.zero;
        templateRect.sizeDelta = new Vector2(0f, listMaxHeight);

        F_GUI_SmoothScrollRect listScroll = templateRect.gameObject.AddComponent<F_GUI_SmoothScrollRect>();
        listScroll.horizontal = false;
        listScroll.movementType = ScrollRect.MovementType.Clamped;
        listScroll.scrollSensitivity = scrollSensitivity;

        RectTransform viewportRect = CreateRect(name + guiViewportSuffix, templateFill);
        StretchRect(viewportRect);
        AddImage(viewportRect, F_Utility_Config_Colours.cfgColourLevelEditorInvisible, true);
        viewportRect.gameObject.AddComponent<RectMask2D>();

        RectTransform contentRect = CreateRect(name + guiContentSuffix, viewportRect);
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = Vector2.one;
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = new Vector2(0f, optionHeight);
        listScroll.viewport = viewportRect;
        listScroll.content = contentRect;

        RectTransform itemRect = CreateRect(name + guiItemSuffix, contentRect);
        itemRect.anchorMin = new Vector2(0f, 0.5f);
        itemRect.anchorMax = new Vector2(1f, 0.5f);
        itemRect.sizeDelta = new Vector2(0f, optionHeight);
        Image itemBackground = AddImage(itemRect, F_Utility_Config_Colours.cfgColourGuiOptionBackground, true);
        Toggle itemToggle = itemRect.gameObject.AddComponent<Toggle>();
        itemToggle.targetGraphic = itemBackground;
        itemToggle.navigation = new Navigation { mode = Navigation.Mode.None };
        // Options are selected as the pointer enters them, so the selected tint doubles as the hover highlight
        ApplyOptionColours(itemToggle, true);

        TextMeshProUGUI itemText = CreateText(name + guiItemSuffix + guiLabelSuffix, itemRect, string.Empty, fontSize, TextAlignmentOptions.MidlineLeft);
        StretchRect(itemText.rectTransform);
        itemText.rectTransform.offsetMin = new Vector2(guiLabelHorizontalPadding, 0f);
        itemText.rectTransform.offsetMax = new Vector2(-guiLabelHorizontalPadding, 0f);
        templateRect.gameObject.SetActive(false);

        TMP_Dropdown dropdown = dropdownRect.gameObject.AddComponent<TMP_Dropdown>();
        dropdown.targetGraphic = background;
        dropdown.navigation = new Navigation { mode = Navigation.Mode.None };
        ApplyOptionColours(dropdown);
        dropdown.template = templateRect;
        dropdown.captionText = captionText;
        dropdown.itemText = itemText;
        dropdown.AddOptions(optionLabels);
        if (onValueChanged != null)
        {
            dropdown.onValueChanged.AddListener(onValueChanged);
        }

        dropdownRect.gameObject.SetActive(true);
        return dropdown;
    }

    /// <summary>Creates a single-line text input in the shared style.</summary>
    public static TMP_InputField CreateInputField(string name, Transform parent, string placeholderText, float fontSize, float textPadding, int characterLimit)
    {
        RectTransform inputRect = CreateRect(name, parent);
        // Built inactive so the input field initialises only once its text components are assigned
        inputRect.gameObject.SetActive(false);
        Image background = AddImage(inputRect, F_Utility_Config_Colours.cfgColourGuiOptionBackground, true);

        RectTransform textAreaRect = CreateRect(name + guiTextAreaSuffix, inputRect);
        StretchRect(textAreaRect, textPadding);
        textAreaRect.gameObject.AddComponent<RectMask2D>();

        TextMeshProUGUI placeholder = CreateText(name + guiPlaceholderSuffix, textAreaRect, placeholderText, fontSize, TextAlignmentOptions.MidlineLeft);
        StretchRect(placeholder.rectTransform);
        placeholder.color = F_Utility_Config_Colours.cfgColourLevelEditorPlaceholderText;
        placeholder.fontStyle = FontStyles.Italic;

        TextMeshProUGUI inputText = CreateText(name + guiTextSuffix, textAreaRect, string.Empty, fontSize, TextAlignmentOptions.MidlineLeft);
        StretchRect(inputText.rectTransform);
        inputText.overflowMode = TextOverflowModes.Overflow;

        TMP_InputField inputField = inputRect.gameObject.AddComponent<TMP_InputField>();
        inputField.targetGraphic = background;
        inputField.textViewport = textAreaRect;
        inputField.textComponent = inputText;
        inputField.placeholder = placeholder;
        inputField.lineType = TMP_InputField.LineType.SingleLine;
        inputField.characterLimit = characterLimit;
        inputField.customCaretColor = true;
        inputField.caretColor = F_Utility_Config_Colours.cfgColourGuiText;
        inputField.navigation = new Navigation { mode = Navigation.Mode.None };

        inputRect.gameObject.SetActive(true);
        return inputField;
    }
}
