using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Shows a title and description below any GUI element while the pointer is over it. Add it with <see cref="AddTo"/>.
/// The panel is built the first time it is needed, and never blocks the pointer.
/// </summary>
public class F_GUI_HoverTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Constants Private")]
    private const string tooltipPanelSuffix = "_Tooltip";
    private const string tooltipTitleName = "Tooltip_Title";
    private const string tooltipDescriptionName = "Tooltip_Description";
    private const float tooltipPadding = F_Utility_Config_Gui.cfgGuiSpacingLarge;
    private const float tooltipTextSpacing = F_Utility_Config_Gui.cfgGuiSpacingSmall;

    [Header("Privates")]
    private string tooltipTitle;
    private string tooltipDescription;
    private RectTransform tooltipPanelRect;
    private CanvasGroup tooltipCanvasGroup;

    /// <summary>Adds a hover tooltip to a GUI element that receives pointer events, such as a button.</summary>
    /// <param name="element">The element to describe; it must be under a canvas when hovered.</param>
    /// <param name="title">Heading of the tooltip.</param>
    /// <param name="description">Text below the heading; left out when empty.</param>
    public static void AddTo(Component element, string title, string description)
    {
        F_GUI_HoverTooltip hoverTooltip = element.gameObject.AddComponent<F_GUI_HoverTooltip>();
        hoverTooltip.tooltipTitle = title;
        hoverTooltip.tooltipDescription = description;
    }

    /// <summary>Shows the tooltip when the pointer moves onto the element.</summary>
    public void OnPointerEnter(PointerEventData eventData)
    {
        Canvas rootCanvas = GetComponentInParent<Canvas>().rootCanvas;
        if (tooltipPanelRect == null)
        {
            BuildPanel(rootCanvas);
        }

        // Placed on every hover, so it stays correct after the screen is resized
        F_Utility_Helper_Gui.PlacePopupBelowElement(tooltipPanelRect, rootCanvas, (RectTransform)transform, F_Utility_Config_Gui.cfgGuiSpacingMedium);
        tooltipPanelRect.SetAsLastSibling();
        tooltipCanvasGroup.alpha = 1f;
    }

    /// <summary>Hides the tooltip when the pointer leaves the element.</summary>
    public void OnPointerExit(PointerEventData eventData)
    {
        Hide();
    }

    private void OnDisable()
    {
        Hide();
    }

    private void OnDestroy()
    {
        if (tooltipPanelRect != null)
        {
            Destroy(tooltipPanelRect.gameObject);
        }
    }

    private void Hide()
    {
        if (tooltipCanvasGroup != null)
        {
            tooltipCanvasGroup.alpha = 0f;
        }
    }

    private void BuildPanel(Canvas rootCanvas)
    {
        tooltipPanelRect = F_Utility_Helper_Gui.CreateBorderedPanel(name + tooltipPanelSuffix, rootCanvas.transform, out RectTransform contentRect);
        tooltipCanvasGroup = tooltipPanelRect.gameObject.AddComponent<CanvasGroup>();
        tooltipCanvasGroup.interactable = false;
        tooltipCanvasGroup.blocksRaycasts = false;

        float contentHeight = AddText(tooltipTitleName, contentRect, tooltipTitle, enumGuiTextStyle.Heading, tooltipPadding);
        if (!string.IsNullOrEmpty(tooltipDescription))
        {
            contentHeight = AddText(tooltipDescriptionName, contentRect, tooltipDescription, enumGuiTextStyle.BodyMuted, contentHeight + tooltipTextSpacing);
        }

        float panelHeight = contentHeight + tooltipPadding + F_Utility_Config_Gui.cfgGuiBorderThickness * 2f;
        tooltipPanelRect.sizeDelta = new Vector2(F_Utility_Config_Gui.cfgGuiTooltipWidth, panelHeight);
    }

    // Adds wrapped text at a distance from the top and returns where it ends
    private static float AddText(string textName, RectTransform contentRect, string text, enumGuiTextStyle textStyle, float top)
    {
        TMP_Text createdText = F_Utility_Helper_Gui.CreateText(textName, contentRect, text, textStyle, TextAlignmentOptions.TopLeft);
        createdText.textWrappingMode = TextWrappingModes.Normal;
        createdText.overflowMode = TextOverflowModes.Overflow;

        float textWidth = F_Utility_Config_Gui.cfgGuiTooltipWidth - (tooltipPadding + F_Utility_Config_Gui.cfgGuiBorderThickness) * 2f;
        float textHeight = Mathf.Ceil(createdText.GetPreferredValues(text, textWidth, Mathf.Infinity).y);
        F_Utility_Helper_Gui.PlaceRectTopStretch(createdText.rectTransform, top, textHeight, tooltipPadding);
        return top + textHeight;
    }
}
