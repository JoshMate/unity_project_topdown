using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>Shared helpers for building runtime GUI elements in the monochrome theme from F_Utility_Config_Gui.</summary>
public static class F_Utility_Helper_Gui
{
    [Header("Constants Private")]
    private const string guiContentSuffix = "_Content";
    private const string guiLabelSuffix = "_Label";
    private const string guiViewportSuffix = "_Viewport";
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
    private const float guiLabelPadding = F_Utility_Config_Gui.cfgGuiSpacingMedium;

    [Header("Privates")]
    private static TMP_FontAsset guiFont;

    // ---------- Styles ----------

    /// <summary>The fill colour for a frame style.</summary>
    public static Color GetFrameFillColour(enumGuiFrameStyle frameStyle)
    {
        switch (frameStyle)
        {
            case enumGuiFrameStyle.Option:
            case enumGuiFrameStyle.Button:
            case enumGuiFrameStyle.Slot:
                return F_Utility_Config_Gui.cfgGuiColourOptionFill;
            case enumGuiFrameStyle.Screen:
                return F_Utility_Config_Gui.cfgGuiColourScreenFill;
            default:
                return F_Utility_Config_Gui.cfgGuiColourPanelFill;
        }
    }

    /// <summary>The outline colour for a frame style.</summary>
    public static Color GetFrameBorderColour(enumGuiFrameStyle frameStyle)
    {
        switch (frameStyle)
        {
            // Matches the fill, so the outline only shows once an option is selected
            case enumGuiFrameStyle.Option:
                return F_Utility_Config_Gui.cfgGuiColourOptionFill;
            case enumGuiFrameStyle.Button:
                return F_Utility_Config_Gui.cfgGuiColourSeparator;
            case enumGuiFrameStyle.Slot:
                return F_Utility_Config_Gui.cfgGuiColourSlotBorderDefault;
            case enumGuiFrameStyle.Bar:
            case enumGuiFrameStyle.BarSmall:
                return F_Utility_Config_Gui.cfgGuiColourBarBorder;
            default:
                return F_Utility_Config_Gui.cfgGuiColourPanelBorder;
        }
    }

    /// <summary>The outline thickness for a frame style.</summary>
    public static float GetFrameBorderThickness(enumGuiFrameStyle frameStyle)
    {
        switch (frameStyle)
        {
            case enumGuiFrameStyle.BarSmall:
                return F_Utility_Config_Gui.cfgGuiBorderThicknessThin;
            case enumGuiFrameStyle.Screen:
                return 0f;
            default:
                return F_Utility_Config_Gui.cfgGuiBorderThickness;
        }
    }

    /// <summary>Applies the shared font and a style's size, weight and colour to a text element.</summary>
    public static void ApplyTextStyle(TMP_Text text, enumGuiTextStyle textStyle)
    {
        ApplyFont(text);
        text.fontSize = GetFontSize(textStyle);
        text.fontStyle = textStyle == enumGuiTextStyle.Body || textStyle == enumGuiTextStyle.BodyMuted ? FontStyles.Normal : FontStyles.Bold;
        text.color = textStyle == enumGuiTextStyle.BodyMuted ? F_Utility_Config_Gui.cfgGuiColourTextMuted : F_Utility_Config_Gui.cfgGuiColourText;
    }

    private static float GetFontSize(enumGuiTextStyle textStyle)
    {
        switch (textStyle)
        {
            case enumGuiTextStyle.Heading:
                return F_Utility_Config_Gui.cfgGuiFontSizeHeading;
            case enumGuiTextStyle.Title:
                return F_Utility_Config_Gui.cfgGuiFontSizeTitle;
            case enumGuiTextStyle.Display:
                return F_Utility_Config_Gui.cfgGuiFontSizeDisplay;
            default:
                return F_Utility_Config_Gui.cfgGuiFontSizeBody;
        }
    }

    private static void ApplyFont(TMP_Text text)
    {
        if (guiFont == null)
        {
            guiFont = Resources.Load<TMP_FontAsset>(F_Utility_Config_Gui.cfgGuiFontResourcePath);
        }

        if (guiFont != null && text.font != guiFont)
        {
            text.font = guiFont;
        }
    }

    /// <summary>Applies the shared option tints (highlight and pressed multipliers over the base colour) to a button, scrollbar or other selectable.</summary>
    /// <param name="selectable">The control to tint.</param>
    /// <param name="isHighlightedWhenSelected">Tints the selected state like the hover state. Use for selectables that are selected on hover,
    /// such as dropdown list options, since Unity shows the selected state over the hover state.</param>
    public static void ApplyOptionColours(Selectable selectable, bool isHighlightedWhenSelected = false)
    {
        float highlight = F_Utility_Config_Gui.cfgGuiOptionHighlightMultiplier;
        float pressed = F_Utility_Config_Gui.cfgGuiOptionPressedMultiplier;
        Color highlightColour = new Color(highlight, highlight, highlight, 1f);
        ColorBlock optionColours = selectable.colors;
        optionColours.normalColor = Color.white;
        optionColours.highlightedColor = highlightColour;
        optionColours.pressedColor = new Color(pressed, pressed, pressed, 1f);
        optionColours.selectedColor = isHighlightedWhenSelected ? highlightColour : Color.white;
        optionColours.fadeDuration = F_Utility_Config_Gui.cfgGuiButtonFadeDuration;
        selectable.colors = optionColours;
    }

    /// <summary>Shows or hides the selected outline on an option button.</summary>
    /// <param name="optionButton">A button made with <see cref="CreateButton"/>.</param>
    public static void SetOptionSelected(Button optionButton, bool isSelected)
    {
        ((F_GUI_Frame)optionButton.targetGraphic).SetBorderColour(isSelected
            ? F_Utility_Config_Gui.cfgGuiColourPanelBorder
            : F_Utility_Config_Gui.cfgGuiColourOptionFill);
    }

    // ---------- Text formatting ----------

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

        Color textColour = signedValue > 0f ? F_Utility_Config_Gui.cfgGuiColourTextPositive : F_Utility_Config_Gui.cfgGuiColourTextNegative;
        return string.Format(guiColouredTextFormat, ColorUtility.ToHtmlStringRGB(textColour), text);
    }

    // ---------- Layout ----------

    /// <summary>Creates an empty UI object with a RectTransform under a parent, on the parent's layer.</summary>
    public static RectTransform CreateRect(string name, Transform parent)
    {
        GameObject rectObject = new GameObject(name, typeof(RectTransform));
        rectObject.transform.SetParent(parent, false);
        rectObject.layer = parent.gameObject.layer;
        return (RectTransform)rectObject.transform;
    }

    /// <summary>Stretches a rect to fill its parent, inset equally on every side.</summary>
    public static void StretchRect(RectTransform rect, float inset = 0f)
    {
        StretchRect(rect, inset, inset);
    }

    /// <summary>Stretches a rect to fill its parent with separate horizontal and vertical insets.</summary>
    public static void StretchRect(RectTransform rect, float horizontalInset, float verticalInset)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(horizontalInset, verticalInset);
        rect.offsetMax = new Vector2(-horizontalInset, -verticalInset);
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

    /// <summary>Stretches a rect across its parent's width at a fixed distance from the bottom.</summary>
    public static void PlaceRectBottomStretch(RectTransform rect, float bottom, float height, float horizontalPadding)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.offsetMin = new Vector2(horizontalPadding, bottom);
        rect.offsetMax = new Vector2(-horizontalPadding, bottom + height);
    }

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

    /// <summary>Places a popup (anchored and pivoted at the top left) to the right of the pointer, or to its left when there is no room, kept on screen.</summary>
    /// <param name="popupRect">The popup to place; its size must already be set.</param>
    /// <param name="popupCanvas">The canvas the popup is positioned within.</param>
    /// <param name="pointerScreenPosition">The pointer position in screen pixels.</param>
    /// <param name="cursorGap">Distance kept between the pointer and the popup.</param>
    public static void PlacePopupBesidePointer(RectTransform popupRect, Canvas popupCanvas, Vector2 pointerScreenPosition, float cursorGap)
    {
        RectTransform canvasRect = (RectTransform)popupCanvas.transform;
        Camera eventCamera = popupCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : popupCanvas.worldCamera;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, pointerScreenPosition, eventCamera, out Vector2 pointerLocalPosition))
        {
            return;
        }

        float edgePadding = F_Utility_Config_Gui.cfgGuiSpacingLarge;
        Rect canvasBounds = canvasRect.rect;
        Vector2 popupSize = popupRect.rect.size;
        float pointerX = pointerLocalPosition.x - canvasBounds.xMin;
        float pointerFromTop = canvasBounds.yMax - pointerLocalPosition.y;
        float popupX = pointerX + cursorGap;
        if (popupX + popupSize.x > canvasBounds.width - edgePadding)
        {
            popupX = pointerX - cursorGap - popupSize.x;
        }

        popupX = Mathf.Clamp(popupX, edgePadding, canvasBounds.width - popupSize.x - edgePadding);
        float popupTop = Mathf.Clamp(pointerFromTop - cursorGap, edgePadding, canvasBounds.height - popupSize.y - edgePadding);
        popupRect.anchoredPosition = new Vector2(popupX, -popupTop);
    }

    /// <summary>Places a popup below an element with their left edges aligned, kept on screen.</summary>
    /// <param name="popupRect">The popup to place, a direct child of the canvas; its size must already be set.</param>
    /// <param name="popupCanvas">The root canvas holding both the popup and the element.</param>
    /// <param name="elementRect">The element to place the popup below.</param>
    /// <param name="gap">Distance kept between the element and the popup.</param>
    public static void PlacePopupBelowElement(RectTransform popupRect, Canvas popupCanvas, RectTransform elementRect, float gap)
    {
        RectTransform canvasRect = (RectTransform)popupCanvas.transform;
        Rect canvasBounds = canvasRect.rect;
        Vector2 elementBottomLeft = canvasRect.InverseTransformPoint(elementRect.TransformPoint(elementRect.rect.min));

        float edgePadding = F_Utility_Config_Gui.cfgGuiSpacingLarge;
        Vector2 popupSize = popupRect.sizeDelta;
        float popupX = Mathf.Clamp(elementBottomLeft.x - canvasBounds.xMin, edgePadding, canvasBounds.width - popupSize.x - edgePadding);
        float popupTop = Mathf.Clamp(canvasBounds.yMax - elementBottomLeft.y + gap, edgePadding, canvasBounds.height - popupSize.y - edgePadding);
        PlaceRect(popupRect, new Vector2(0f, 1f), new Vector2(popupX, -popupTop), popupSize);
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

    // ---------- Elements ----------

    /// <summary>Adds a solid colour image to a rect.</summary>
    public static Image AddImage(RectTransform rect, Color colour, bool raycastTarget)
    {
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = colour;
        image.raycastTarget = raycastTarget;
        return image;
    }

    /// <summary>Creates an image that shows a sprite at its own aspect ratio.</summary>
    public static Image CreateIcon(string name, Transform parent, Sprite sprite = null)
    {
        Image icon = AddImage(CreateRect(name, parent), Color.white, false);
        icon.sprite = sprite;
        icon.preserveAspect = true;
        return icon;
    }

    /// <summary>Creates a thin line that divides sections of a panel.</summary>
    public static RectTransform CreateSeparator(string name, Transform parent)
    {
        RectTransform separatorRect = CreateRect(name, parent);
        AddImage(separatorRect, F_Utility_Config_Gui.cfgGuiColourSeparator, false);
        return separatorRect;
    }

    /// <summary>Adds a code-drawn fill and outline to a rect.</summary>
    public static F_GUI_Frame AddFrame(RectTransform rect, enumGuiFrameStyle frameStyle, bool raycastTarget)
    {
        F_GUI_Frame frame = rect.gameObject.AddComponent<F_GUI_Frame>();
        frame.frameStyle = frameStyle;
        frame.raycastTarget = raycastTarget;
        return frame;
    }

    /// <summary>Creates the outlined panel used by menus and dialogs.</summary>
    /// <param name="contentRect">The area inside the outline, where content should be added.</param>
    /// <returns>The outer panel rect to size and position.</returns>
    public static RectTransform CreateBorderedPanel(string name, Transform parent, out RectTransform contentRect)
    {
        RectTransform panelRect = CreateRect(name, parent);
        F_GUI_Frame panelFrame = AddFrame(panelRect, enumGuiFrameStyle.Panel, true);
        contentRect = CreateRect(name + guiContentSuffix, panelRect);
        StretchRect(contentRect, panelFrame.BorderThickness);
        return panelRect;
    }

    /// <summary>Creates an empty outlined bar.</summary>
    /// <param name="barStyle">Bar or BarSmall.</param>
    public static F_GUI_Bar CreateBar(string name, Transform parent, enumGuiFrameStyle barStyle)
    {
        RectTransform barRect = CreateRect(name, parent);
        AddFrame(barRect, barStyle, false);
        return barRect.gameObject.AddComponent<F_GUI_Bar>();
    }

    /// <summary>Creates a non-interactive text element in the GUI font and text colour.</summary>
    public static TextMeshProUGUI CreateText(string name, Transform parent, string text, float fontSize, TextAlignmentOptions alignment)
    {
        RectTransform textRect = CreateRect(name, parent);
        TextMeshProUGUI createdText = textRect.gameObject.AddComponent<TextMeshProUGUI>();
        ApplyFont(createdText);
        createdText.text = text;
        createdText.fontSize = fontSize;
        createdText.alignment = alignment;
        createdText.color = F_Utility_Config_Gui.cfgGuiColourText;
        createdText.raycastTarget = false;
        createdText.textWrappingMode = TextWrappingModes.NoWrap;
        createdText.overflowMode = TextOverflowModes.Ellipsis;
        return createdText;
    }

    /// <summary>Creates a non-interactive text element in one of the shared text styles.</summary>
    public static TextMeshProUGUI CreateText(string name, Transform parent, string text, enumGuiTextStyle textStyle, TextAlignmentOptions alignment)
    {
        TextMeshProUGUI createdText = CreateText(name, parent, text, GetFontSize(textStyle), alignment);
        ApplyTextStyle(createdText, textStyle);
        return createdText;
    }

    /// <summary>Creates a button in the shared style, optionally with a centred label.</summary>
    /// <param name="buttonStyle">Option for entries in a list or toggle group, Button for standalone buttons.</param>
    /// <param name="label">Label text; no label is created when empty.</param>
    /// <param name="onClick">Click callback; may be null.</param>
    /// <param name="labelAlignment">Alignment of the label.</param>
    public static Button CreateButton(string name, Transform parent, enumGuiFrameStyle buttonStyle, string label, float fontSize, UnityAction onClick,
        TextAlignmentOptions labelAlignment = TextAlignmentOptions.Center)
    {
        RectTransform buttonRect = CreateRect(name, parent);
        F_GUI_Frame buttonFrame = AddFrame(buttonRect, buttonStyle, true);
        Button button = buttonRect.gameObject.AddComponent<Button>();
        button.targetGraphic = buttonFrame;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        ApplyOptionColours(button);
        if (onClick != null)
        {
            button.onClick.AddListener(onClick);
        }

        if (!string.IsNullOrEmpty(label))
        {
            TextMeshProUGUI labelText = CreateText(name + guiLabelSuffix, buttonRect, label, fontSize, labelAlignment);
            StretchRect(labelText.rectTransform, guiLabelPadding, 0f);
        }

        return button;
    }

    /// <summary>Creates an invisible full-size button that catches clicks outside a popup.</summary>
    public static Button CreateBackdropButton(string name, Transform parent, UnityAction onClick)
    {
        RectTransform backdropRect = CreateRect(name, parent);
        StretchRect(backdropRect);
        Button backdropButton = AddImage(backdropRect, F_Utility_Config_Gui.cfgGuiColourInvisible, true).gameObject.AddComponent<Button>();
        backdropButton.transition = Selectable.Transition.None;
        backdropButton.onClick.AddListener(onClick);
        return backdropButton;
    }

    /// <summary>Creates a vertical scroll view whose content grows with its children; mouse wheel scrolling glides smoothly.</summary>
    /// <param name="scrollSensitivity">Pixels scrolled per mouse wheel notch.</param>
    /// <param name="contentRect">The content rect; add children here. It has a VerticalLayoutGroup.</param>
    /// <param name="scrollbarWidth">Width of a vertical scrollbar on the right, shown only when the content overflows; 0 for none.</param>
    /// <returns>The scroll view rect to size and position.</returns>
    public static RectTransform CreateVerticalScrollView(string name, Transform parent, float padding, float spacing, float scrollSensitivity, out RectTransform contentRect,
        float scrollbarWidth = 0f)
    {
        RectTransform scrollRectTransform = CreateRect(name, parent);
        F_GUI_SmoothScrollRect scrollRect = AddScrollRect(scrollRectTransform, name, scrollRectTransform, scrollSensitivity, out contentRect);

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

        if (scrollbarWidth > 0f)
        {
            // The scroll rect narrows the viewport to make room for the scrollbar, and widens it again when nothing overflows
            scrollRect.verticalScrollbar = CreateVerticalScrollbar(name + guiScrollbarSuffix, scrollRectTransform, scrollbarWidth);
            scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
            scrollRect.verticalScrollbarSpacing = 0f;
        }

        return scrollRectTransform;
    }

    // Adds a vertical scroll rect with a masked viewport and top-anchored content
    private static F_GUI_SmoothScrollRect AddScrollRect(RectTransform scrollRectTransform, string name, Transform viewportParent, float scrollSensitivity, out RectTransform contentRect)
    {
        F_GUI_SmoothScrollRect scrollRect = scrollRectTransform.gameObject.AddComponent<F_GUI_SmoothScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = scrollSensitivity;

        RectTransform viewportRect = CreateRect(name + guiViewportSuffix, viewportParent);
        // The scroll rect narrows the viewport around its pivot, so this keeps its right edge clear of the scrollbar
        viewportRect.pivot = new Vector2(0f, 1f);
        StretchRect(viewportRect);
        AddImage(viewportRect, F_Utility_Config_Gui.cfgGuiColourInvisible, true);
        viewportRect.gameObject.AddComponent<RectMask2D>();

        contentRect = CreateRect(name + guiContentSuffix, viewportRect);
        PlaceRectTopStretch(contentRect, 0f, 0f, 0f);
        scrollRect.viewport = viewportRect;
        scrollRect.content = contentRect;
        return scrollRect;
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
        AddImage(scrollbarRect, F_Utility_Config_Gui.cfgGuiColourOptionFill, true);

        RectTransform slidingAreaRect = CreateRect(name + guiSlidingAreaSuffix, scrollbarRect);
        StretchRect(slidingAreaRect);
        RectTransform handleRect = CreateRect(name + guiHandleSuffix, slidingAreaRect);
        StretchRect(handleRect);
        Image handleImage = AddImage(handleRect, F_Utility_Config_Gui.cfgGuiColourSeparator, true);

        Scrollbar scrollbar = scrollbarRect.gameObject.AddComponent<Scrollbar>();
        scrollbar.handleRect = handleRect;
        scrollbar.targetGraphic = handleImage;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.navigation = new Navigation { mode = Navigation.Mode.None };
        ApplyOptionColours(scrollbar);
        return scrollbar;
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

    /// <summary>Creates a dropdown in the shared style; its list opens below and scrolls when taller than the configured maximum height.</summary>
    /// <param name="optionLabels">Display text for each option, in order.</param>
    /// <param name="onValueChanged">Called with the chosen option index; may be null.</param>
    /// <returns>The dropdown; size and position its RectTransform.</returns>
    public static TMP_Dropdown CreateDropdown(string name, Transform parent, List<string> optionLabels, UnityAction<int> onValueChanged)
    {
        float fontSize = F_Utility_Config_Gui.cfgGuiFontSizeBody;
        float arrowWidth = F_Utility_Config_Gui.cfgGuiDropdownArrowWidth;
        float optionHeight = F_Utility_Config_Gui.cfgGuiOptionHeight;

        RectTransform dropdownRect = CreateRect(name, parent);
        // Built inactive so the dropdown initialises only once its parts are assigned
        dropdownRect.gameObject.SetActive(false);
        F_GUI_Frame dropdownFrame = AddFrame(dropdownRect, enumGuiFrameStyle.Button, true);

        TextMeshProUGUI captionText = CreateText(name + guiLabelSuffix, dropdownRect, string.Empty, fontSize, TextAlignmentOptions.MidlineLeft);
        StretchRect(captionText.rectTransform);
        captionText.rectTransform.offsetMin = new Vector2(guiLabelPadding, 0f);
        captionText.rectTransform.offsetMax = new Vector2(-arrowWidth, 0f);

        TextMeshProUGUI arrow = CreateText(name + guiArrowSuffix, dropdownRect, F_Utility_Config_Gui.cfgGuiDropdownArrowText, fontSize, TextAlignmentOptions.Center);
        arrow.rectTransform.anchorMin = new Vector2(1f, 0f);
        arrow.rectTransform.anchorMax = Vector2.one;
        arrow.rectTransform.pivot = new Vector2(1f, 0.5f);
        arrow.rectTransform.anchoredPosition = Vector2.zero;
        arrow.rectTransform.sizeDelta = new Vector2(arrowWidth, 0f);

        // The list template hangs below the dropdown; TMP_Dropdown clones it when opened and shrinks it to fit fewer options
        RectTransform templateRect = CreateBorderedPanel(name + guiTemplateSuffix, dropdownRect, out RectTransform templateContent);
        templateRect.anchorMin = Vector2.zero;
        templateRect.anchorMax = new Vector2(1f, 0f);
        templateRect.pivot = new Vector2(0.5f, 1f);
        templateRect.anchoredPosition = Vector2.zero;
        templateRect.sizeDelta = new Vector2(0f, F_Utility_Config_Gui.cfgGuiDropdownListMaxHeight);
        AddScrollRect(templateRect, name, templateContent, F_Utility_Config_Gui.cfgGuiScrollSensitivity, out RectTransform contentRect);
        contentRect.sizeDelta = new Vector2(0f, optionHeight);

        RectTransform itemRect = CreateRect(name + guiItemSuffix, contentRect);
        itemRect.anchorMin = new Vector2(0f, 0.5f);
        itemRect.anchorMax = new Vector2(1f, 0.5f);
        itemRect.sizeDelta = new Vector2(0f, optionHeight);
        F_GUI_Frame itemFrame = AddFrame(itemRect, enumGuiFrameStyle.Option, true);
        Toggle itemToggle = itemRect.gameObject.AddComponent<Toggle>();
        itemToggle.targetGraphic = itemFrame;
        itemToggle.navigation = new Navigation { mode = Navigation.Mode.None };
        // Options are selected as the pointer enters them, so the selected tint doubles as the hover highlight
        ApplyOptionColours(itemToggle, true);

        TextMeshProUGUI itemText = CreateText(name + guiItemSuffix + guiLabelSuffix, itemRect, string.Empty, fontSize, TextAlignmentOptions.MidlineLeft);
        StretchRect(itemText.rectTransform, guiLabelPadding, 0f);
        templateRect.gameObject.SetActive(false);

        TMP_Dropdown dropdown = dropdownRect.gameObject.AddComponent<TMP_Dropdown>();
        dropdown.targetGraphic = dropdownFrame;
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
    public static TMP_InputField CreateInputField(string name, Transform parent, string placeholderText, int characterLimit)
    {
        float fontSize = F_Utility_Config_Gui.cfgGuiFontSizeBody;
        RectTransform inputRect = CreateRect(name, parent);
        // Built inactive so the input field initialises only once its text components are assigned
        inputRect.gameObject.SetActive(false);
        F_GUI_Frame inputFrame = AddFrame(inputRect, enumGuiFrameStyle.Button, true);

        RectTransform textAreaRect = CreateRect(name + guiTextAreaSuffix, inputRect);
        StretchRect(textAreaRect, guiLabelPadding);
        textAreaRect.gameObject.AddComponent<RectMask2D>();

        TextMeshProUGUI placeholder = CreateText(name + guiPlaceholderSuffix, textAreaRect, placeholderText, fontSize, TextAlignmentOptions.MidlineLeft);
        StretchRect(placeholder.rectTransform);
        placeholder.color = F_Utility_Config_Gui.cfgGuiColourTextPlaceholder;
        placeholder.fontStyle = FontStyles.Italic;

        TextMeshProUGUI inputText = CreateText(name + guiTextSuffix, textAreaRect, string.Empty, fontSize, TextAlignmentOptions.MidlineLeft);
        StretchRect(inputText.rectTransform);
        inputText.overflowMode = TextOverflowModes.Overflow;

        TMP_InputField inputField = inputRect.gameObject.AddComponent<TMP_InputField>();
        inputField.targetGraphic = inputFrame;
        inputField.textViewport = textAreaRect;
        inputField.textComponent = inputText;
        inputField.placeholder = placeholder;
        inputField.lineType = TMP_InputField.LineType.SingleLine;
        inputField.characterLimit = characterLimit;
        inputField.customCaretColor = true;
        inputField.caretColor = F_Utility_Config_Gui.cfgGuiColourText;
        inputField.navigation = new Navigation { mode = Navigation.Mode.None };

        inputRect.gameObject.SetActive(true);
        return inputField;
    }
}
