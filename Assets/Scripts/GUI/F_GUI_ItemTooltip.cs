using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The shared tooltip shown beside the pointer for hovered items, buffs and GUI elements with a tooltip trigger.</summary>
public class F_GUI_ItemTooltip : MonoBehaviour
{
    [Header("Constants Private")]
    private const float contentPadding = F_Utility_Config_Gui.cfgGuiSpacingLarge;
    private const float sectionSpacing = F_Utility_Config_Gui.cfgGuiSpacingLarge;
    private const float borderThickness = F_Utility_Config_Gui.cfgGuiBorderThickness;
    private const float screenEdgePadding = F_Utility_Config_Gui.cfgGuiSpacingLarge;
    private const float iconSize = F_Utility_Config_Gui.cfgGuiIconSizeMedium;
    private const float textFontSize = F_Utility_Config_Gui.cfgGuiFontSizeBody;
    private const float minimumTextFontSize = F_Utility_Config_Gui.cfgGuiFontSizeTiny;
    private const float buffRowSize = F_Utility_Config_Gui.cfgGuiIconSizeSmall;
    private const float buffRowSpacing = F_Utility_Config_Gui.cfgGuiSpacingMedium;
    private const string buffRowNamePrefix = "Tooltip_Buff_";
    private const string buffRowTextSuffix = "_Text";
    private const string buffSeparatorName = "Tooltip_BuffSeparator";
    private static readonly Vector2 anchorTopLeft = new Vector2(0f, 1f);

    [Header("Tooltip References")]
    public Canvas tooltipCanvas;
    public RectTransform tooltipRect;
    public CanvasGroup tooltipCanvasGroup;
    public Image itemIconImage;
    public TMP_Text itemNameText;
    public TMP_Text itemDescriptionText;
    public TMP_Text itemDetailsText;
    public RectTransform itemDescriptionRect;
    public RectTransform itemDetailsRect;
    public RectTransform separatorRect;

    [Header("Privates")]
    private bool hasDisplayedContent;
    private float currentTooltipWidth = F_Utility_Config_Gui.cfgGuiTooltipWidth;
    // Buff rows are created on demand and reused; each text is a child of its icon
    private readonly List<F_GUI_BuffIcon> buffRowIcons = new List<F_GUI_BuffIcon>();
    private readonly List<TMP_Text> buffRowTexts = new List<TMP_Text>();
    private RectTransform buffSeparatorRect;
    private IReadOnlyList<F_Buff_Change> displayedBuffChanges;
    private int displayedBuffRowCount;

    private void Awake()
    {
        F_Utility_Helper_Gui.ApplyTextStyle(itemNameText, enumGuiTextStyle.Heading);
        F_Utility_Helper_Gui.ApplyTextStyle(itemDescriptionText, enumGuiTextStyle.BodyMuted);
        F_Utility_Helper_Gui.ApplyTextStyle(itemDetailsText, enumGuiTextStyle.Body);
        separatorRect.GetComponent<Image>().color = F_Utility_Config_Gui.cfgGuiColourSeparator;

        Hide();
    }

    /// <summary>Displays an item's data and positions the tooltip beside the pointer.</summary>
    public void Show(F_Item item, Vector2 pointerScreenPosition)
    {
        if (item == null)
        {
            Hide();
            return;
        }

        ShowContent(item.itemName, item.itemDescription, item.ItemSprite, item.GetTooltipDetails(), item.GetTooltipBuffChanges(), pointerScreenPosition);
    }

    /// <summary>Displays an active buff's data and positions the tooltip beside the pointer.</summary>
    /// <param name="activeBuff">The buff to describe; null hides the tooltip.</param>
    /// <param name="pointerScreenPosition">The pointer position in screen pixels.</param>
    public void Show(F_Buff_Active activeBuff, Vector2 pointerScreenPosition)
    {
        if (activeBuff == null)
        {
            Hide();
            return;
        }

        F_Buff buff = activeBuff.Definition;
        ShowContent(buff.buffName, buff.buffDescription, buff.buffArtIcon, activeBuff.GetTooltipDetails(), System.Array.Empty<F_Buff_Change>(), pointerScreenPosition);
    }

    /// <summary>Displays a hovered GUI element's tooltip and positions it beside the pointer.</summary>
    /// <param name="tooltipTrigger">The hovered element; null hides the tooltip.</param>
    /// <param name="pointerScreenPosition">The pointer position in screen pixels.</param>
    public void Show(F_GUI_TooltipTrigger tooltipTrigger, Vector2 pointerScreenPosition)
    {
        if (tooltipTrigger == null)
        {
            Hide();
            return;
        }

        ShowContent(tooltipTrigger.Title, tooltipTrigger.Description, null, tooltipTrigger.GetDetails(), System.Array.Empty<F_Buff_Change>(), pointerScreenPosition);
    }

    private void ShowContent(string title, string description, Sprite icon, IReadOnlyList<F_ItemTooltipDetail> details,
        IReadOnlyList<F_Buff_Change> buffChanges, Vector2 pointerScreenPosition)
    {
        RefreshContent(title ?? string.Empty, description ?? string.Empty, icon, details, buffChanges);
        SetVisible(true);
        PositionBesidePointer(pointerScreenPosition);
    }

    /// <summary>Hides the tooltip without disabling its reusable UI hierarchy.</summary>
    public void Hide()
    {
        hasDisplayedContent = false;
        SetVisible(false);
    }

    // The tooltip never blocks the pointer, even while shown
    private void SetVisible(bool isVisible)
    {
        tooltipCanvasGroup.alpha = isVisible ? 1f : 0f;
        tooltipCanvasGroup.interactable = false;
        tooltipCanvasGroup.blocksRaycasts = false;
    }

    // Only redoes the layout when something shown has changed
    private void RefreshContent(string title, string description, Sprite icon, IReadOnlyList<F_ItemTooltipDetail> details, IReadOnlyList<F_Buff_Change> buffChanges)
    {
        StringBuilder detailsBuilder = new StringBuilder();
        for (int detailIndex = 0; detailIndex < details.Count; detailIndex++)
        {
            if (detailIndex > 0)
            {
                detailsBuilder.Append('\n');
            }

            detailsBuilder.Append(details[detailIndex].Label);
            detailsBuilder.Append(": ");
            detailsBuilder.Append(details[detailIndex].Value);
        }

        string detailsText = detailsBuilder.ToString();
        if (hasDisplayedContent && itemNameText.text == title && itemDescriptionText.text == description &&
            itemDetailsText.text == detailsText && itemIconImage.sprite == icon && displayedBuffChanges == buffChanges)
        {
            return;
        }

        hasDisplayedContent = true;
        itemNameText.text = title;
        itemDescriptionText.text = description;
        itemIconImage.sprite = icon;
        itemIconImage.enabled = icon != null;
        itemDetailsText.text = detailsText;
        RefreshBuffRows(buffChanges);
        LayoutTooltipContent();
    }

    // Fills one row per buff change, skipping changes with no buff assigned, and hides the rows left over
    private void RefreshBuffRows(IReadOnlyList<F_Buff_Change> buffChanges)
    {
        displayedBuffChanges = buffChanges;
        displayedBuffRowCount = 0;
        foreach (F_Buff_Change buffChange in buffChanges)
        {
            if (buffChange.buffChangeBuff == null)
            {
                continue;
            }

            if (displayedBuffRowCount == buffRowIcons.Count)
            {
                CreateBuffRow();
            }

            buffRowIcons[displayedBuffRowCount].Refresh(buffChange.buffChangeBuff);
            buffRowTexts[displayedBuffRowCount].text = buffChange.GetTooltipText();
            displayedBuffRowCount++;
        }

        for (int rowIndex = 0; rowIndex < buffRowIcons.Count; rowIndex++)
        {
            buffRowIcons[rowIndex].gameObject.SetActive(rowIndex < displayedBuffRowCount);
        }

        if (buffSeparatorRect != null)
        {
            buffSeparatorRect.gameObject.SetActive(displayedBuffRowCount > 0);
        }
    }

    private void CreateBuffRow()
    {
        if (buffSeparatorRect == null)
        {
            buffSeparatorRect = F_Utility_Helper_Gui.CreateSeparator(buffSeparatorName, tooltipRect);
        }

        string rowName = buffRowNamePrefix + buffRowIcons.Count;
        RectTransform iconRect = F_Utility_Helper_Gui.CreateRect(rowName, tooltipRect);
        buffRowIcons.Add(iconRect.gameObject.AddComponent<F_GUI_BuffIcon>());
        buffRowTexts.Add(F_Utility_Helper_Gui.CreateText(rowName + buffRowTextSuffix, iconRect, string.Empty, enumGuiTextStyle.Body, TextAlignmentOptions.Left));
    }

    private void LayoutTooltipContent()
    {
        Rect canvasBounds = ((RectTransform)tooltipCanvas.transform).rect;
        currentTooltipWidth = GetTooltipWidth(canvasBounds);
        itemDescriptionText.fontSize = textFontSize;
        itemDetailsText.fontSize = textFontSize;

        float tooltipHeight = LayoutSections();
        float maximumHeight = GetMaximumHeight(canvasBounds);
        if (tooltipHeight > maximumHeight)
        {
            float fittedFontSize = Mathf.Max(minimumTextFontSize, textFontSize * maximumHeight / tooltipHeight);
            itemDescriptionText.fontSize = fittedFontSize;
            itemDetailsText.fontSize = fittedFontSize;
            tooltipHeight = LayoutSections();
        }

        tooltipRect.sizeDelta = new Vector2(currentTooltipWidth, tooltipHeight);
    }

    // Stacks the header, description, details and buff rows, and returns the height they need
    private float LayoutSections()
    {
        float contentWidth = Mathf.Max(1f, currentTooltipWidth - contentPadding * 2f);
        // Without an icon the name uses the full width
        float nameLeft = itemIconImage.enabled ? iconSize + sectionSpacing : 0f;
        F_Utility_Helper_Gui.PlaceRect(itemIconImage.rectTransform, anchorTopLeft, new Vector2(contentPadding, -contentPadding), Vector2.one * iconSize);
        F_Utility_Helper_Gui.PlaceRect(itemNameText.rectTransform, anchorTopLeft, new Vector2(contentPadding + nameLeft, -contentPadding),
            new Vector2(contentWidth - nameLeft, iconSize));

        float sectionTop = contentPadding + iconSize + sectionSpacing;
        sectionTop = LayoutText(itemDescriptionText, itemDescriptionRect, sectionTop, contentWidth) + sectionSpacing;
        sectionTop = LayoutSeparator(separatorRect, sectionTop, contentWidth);
        sectionTop = LayoutText(itemDetailsText, itemDetailsRect, sectionTop, contentWidth);
        return LayoutBuffRows(sectionTop, contentWidth) + contentPadding;
    }

    // Each layout method places its section at the given distance from the top and returns where the next one starts
    private static float LayoutText(TMP_Text text, RectTransform textRect, float top, float contentWidth)
    {
        float textHeight = string.IsNullOrEmpty(text.text) ? 0f : Mathf.Ceil(text.GetPreferredValues(text.text, contentWidth, Mathf.Infinity).y);
        F_Utility_Helper_Gui.PlaceRect(textRect, anchorTopLeft, new Vector2(contentPadding, -top), new Vector2(contentWidth, textHeight));
        return top + textHeight;
    }

    private static float LayoutSeparator(RectTransform separator, float top, float contentWidth)
    {
        F_Utility_Helper_Gui.PlaceRect(separator, anchorTopLeft, new Vector2(contentPadding, -top), new Vector2(contentWidth, borderThickness));
        return top + borderThickness + sectionSpacing;
    }

    private float LayoutBuffRows(float top, float contentWidth)
    {
        if (displayedBuffRowCount == 0)
        {
            return top;
        }

        float rowsTop = LayoutSeparator(buffSeparatorRect, top + sectionSpacing, contentWidth);
        float textLeft = buffRowSize + sectionSpacing;
        for (int rowIndex = 0; rowIndex < displayedBuffRowCount; rowIndex++)
        {
            float rowTop = rowsTop + rowIndex * (buffRowSize + buffRowSpacing);
            F_Utility_Helper_Gui.PlaceRect((RectTransform)buffRowIcons[rowIndex].transform, anchorTopLeft,
                new Vector2(contentPadding, -rowTop), Vector2.one * buffRowSize);
            F_Utility_Helper_Gui.PlaceRect(buffRowTexts[rowIndex].rectTransform, anchorTopLeft,
                new Vector2(textLeft, 0f), new Vector2(contentWidth - textLeft, buffRowSize));
        }

        return rowsTop + displayedBuffRowCount * (buffRowSize + buffRowSpacing) - buffRowSpacing;
    }

    private static float GetTooltipWidth(Rect canvasBounds)
    {
        return Mathf.Max(1f, Mathf.Min(F_Utility_Config_Gui.cfgGuiTooltipWidth, canvasBounds.width - screenEdgePadding * 2f));
    }

    private static float GetMaximumHeight(Rect canvasBounds)
    {
        return Mathf.Max(1f, canvasBounds.height - screenEdgePadding * 2f);
    }

    private void PositionBesidePointer(Vector2 pointerScreenPosition)
    {
        // Lays out again if the screen was resized while the tooltip was open
        Rect canvasBounds = ((RectTransform)tooltipCanvas.transform).rect;
        if (Mathf.Abs(currentTooltipWidth - GetTooltipWidth(canvasBounds)) > 0.5f || tooltipRect.rect.height > GetMaximumHeight(canvasBounds))
        {
            LayoutTooltipContent();
        }

        F_Utility_Helper_Gui.PlacePopupBesidePointer(tooltipRect, tooltipCanvas, pointerScreenPosition, F_Utility_Config_Gui.cfgGuiTooltipCursorGap);
    }
}
