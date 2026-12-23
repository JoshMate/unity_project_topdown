using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The shared tooltip shown beside the pointer for hovered items and buffs.</summary>
public class F_GUI_ItemTooltip : MonoBehaviour
{
    [Header("Constants Private")]
    private const float tooltipWidth = 360f;
    private const float contentPadding = 14f;
    private const float borderThickness = 2f;
    private const float iconSize = 56f;
    private const float sectionSpacing = 10f;
    // Must clear the custom cursor sprite's on-screen radius (~45px at the reference resolution) so the
    // tooltip never overlaps the cursor, which always renders on top of other Layer_Cursor UI.
    private const float cursorGap = 52f;
    private const float screenEdgePadding = 12f;
    private const float minimumDetailFontSize = 11f;
    private const float minimumDescriptionFontSize = 11f;
    private const float buffRowSize = 40f;
    private const float buffRowSpacing = 6f;
    private const string buffRowNamePrefix = "Tooltip_Buff_";
    private const string buffRowTextSuffix = "_Text";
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
    private float defaultDescriptionFontSize;
    private float defaultDetailsFontSize;
    private float currentTooltipWidth = tooltipWidth;
    // Buff rows are created on demand and reused; each text is a child of its icon
    private readonly List<F_GUI_BuffIcon> buffRowIcons = new List<F_GUI_BuffIcon>();
    private readonly List<TMP_Text> buffRowTexts = new List<TMP_Text>();
    private RectTransform buffSeparatorRect;
    private IReadOnlyList<F_Buff_Change> displayedBuffChanges;
    private int displayedBuffRowCount;

    private void Awake()
    {
        if (tooltipRect == null)
        {
            tooltipRect = GetComponent<RectTransform>();
        }

        if (tooltipCanvasGroup == null)
        {
            tooltipCanvasGroup = GetComponent<CanvasGroup>();
        }

        if (tooltipCanvas == null)
        {
            tooltipCanvas = GetComponentInParent<Canvas>();
        }

        if (itemDescriptionText != null)
        {
            defaultDescriptionFontSize = itemDescriptionText.fontSize;
        }

        if (itemDetailsText != null)
        {
            defaultDetailsFontSize = itemDetailsText.fontSize;
        }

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

    private void ShowContent(string title, string description, Sprite icon, IReadOnlyList<F_ItemTooltipDetail> details,
        IReadOnlyList<F_Buff_Change> buffChanges, Vector2 pointerScreenPosition)
    {
        if (tooltipCanvas == null || tooltipRect == null || tooltipCanvasGroup == null)
        {
            Hide();
            return;
        }

        RefreshContent(title ?? string.Empty, description ?? string.Empty, icon, details, buffChanges);

        tooltipCanvasGroup.alpha = 1f;
        tooltipCanvasGroup.interactable = false;
        tooltipCanvasGroup.blocksRaycasts = false;
        PositionBesidePointer(pointerScreenPosition);
    }

    /// <summary>Hides the tooltip without disabling its reusable UI hierarchy.</summary>
    public void Hide()
    {
        hasDisplayedContent = false;
        if (tooltipCanvasGroup != null)
        {
            tooltipCanvasGroup.alpha = 0f;
            tooltipCanvasGroup.interactable = false;
            tooltipCanvasGroup.blocksRaycasts = false;
        }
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
        itemDescriptionText.fontSize = defaultDescriptionFontSize;
        itemDetailsText.fontSize = defaultDetailsFontSize;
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

    // Copies the look of the existing separator and details text, so the section follows the tooltip's style
    private void CreateBuffRow()
    {
        if (buffSeparatorRect == null)
        {
            buffSeparatorRect = Instantiate(separatorRect, separatorRect.parent);
        }

        string rowName = buffRowNamePrefix + buffRowIcons.Count;
        RectTransform iconRect = F_Utility_Helper_Gui.CreateRect(rowName, itemDetailsRect.parent);
        buffRowIcons.Add(iconRect.gameObject.AddComponent<F_GUI_BuffIcon>());

        TextMeshProUGUI rowText = F_Utility_Helper_Gui.CreateText(rowName + buffRowTextSuffix, iconRect, string.Empty, defaultDetailsFontSize, TextAlignmentOptions.Left);
        rowText.font = itemDetailsText.font;
        rowText.color = itemDetailsText.color;
        buffRowTexts.Add(rowText);
    }

    // Places the buff section below the details and returns where the tooltip's content ends
    private float LayoutBuffRows(float contentBottom, float contentWidth)
    {
        if (displayedBuffRowCount == 0)
        {
            return contentBottom;
        }

        float separatorTop = contentBottom + sectionSpacing;
        buffSeparatorRect.anchoredPosition = new Vector2(contentPadding, -separatorTop);
        buffSeparatorRect.sizeDelta = new Vector2(contentWidth, borderThickness);

        float rowsTop = separatorTop + sectionSpacing;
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

    private void LayoutTooltipContent()
    {
        RectTransform canvasRect = tooltipCanvas.GetComponent<RectTransform>();
        currentTooltipWidth = Mathf.Max(1f, Mathf.Min(tooltipWidth, canvasRect.rect.width - screenEdgePadding * 2f));
        itemDescriptionText.fontSize = defaultDescriptionFontSize;
        itemDetailsText.fontSize = defaultDetailsFontSize;
        float contentWidth = Mathf.Max(1f, currentTooltipWidth - contentPadding * 2f);
        float descriptionTop = contentPadding + iconSize + sectionSpacing;
        itemDescriptionRect.anchoredPosition = new Vector2(contentPadding, -descriptionTop);
        itemDescriptionRect.sizeDelta = new Vector2(contentWidth, 0f);
        itemDescriptionText.ForceMeshUpdate();
        float descriptionHeight = GetPreferredHeight(itemDescriptionText, contentWidth);
        itemDescriptionRect.sizeDelta = new Vector2(contentWidth, descriptionHeight);

        float detailsTop = descriptionTop + descriptionHeight + sectionSpacing;
        separatorRect.anchoredPosition = new Vector2(contentPadding, -detailsTop);
        separatorRect.sizeDelta = new Vector2(contentWidth, borderThickness);

        float detailTextTop = detailsTop + sectionSpacing;
        itemDetailsRect.anchoredPosition = new Vector2(contentPadding, -detailTextTop);
        itemDetailsRect.sizeDelta = new Vector2(contentWidth, 0f);
        itemDetailsText.ForceMeshUpdate();
        float detailsHeight = GetPreferredHeight(itemDetailsText, contentWidth);
        itemDetailsRect.sizeDelta = new Vector2(contentWidth, detailsHeight);

        float tooltipHeight = LayoutBuffRows(detailTextTop + detailsHeight, contentWidth) + contentPadding;
        float maximumHeight = Mathf.Max(1f, canvasRect.rect.height - screenEdgePadding * 2f);
        if (tooltipHeight > maximumHeight)
        {
            float heightScale = maximumHeight / tooltipHeight;
            itemDescriptionText.fontSize = Mathf.Max(minimumDescriptionFontSize, itemDescriptionText.fontSize * heightScale);
            itemDetailsText.fontSize = Mathf.Max(minimumDetailFontSize, itemDetailsText.fontSize * heightScale);

            itemDescriptionText.ForceMeshUpdate();
            descriptionHeight = GetPreferredHeight(itemDescriptionText, contentWidth);
            itemDescriptionRect.sizeDelta = new Vector2(contentWidth, descriptionHeight);

            detailsTop = descriptionTop + descriptionHeight + sectionSpacing;
            separatorRect.anchoredPosition = new Vector2(contentPadding, -detailsTop);
            detailTextTop = detailsTop + sectionSpacing;
            itemDetailsRect.anchoredPosition = new Vector2(contentPadding, -detailTextTop);
            itemDetailsText.ForceMeshUpdate();
            detailsHeight = GetPreferredHeight(itemDetailsText, contentWidth);
            itemDetailsRect.sizeDelta = new Vector2(contentWidth, detailsHeight);
            tooltipHeight = LayoutBuffRows(detailTextTop + detailsHeight, contentWidth) + contentPadding;
        }

        tooltipRect.sizeDelta = new Vector2(currentTooltipWidth, tooltipHeight);
    }

    private static float GetPreferredHeight(TMP_Text text, float width)
    {
        if (string.IsNullOrEmpty(text.text))
        {
            return 0f;
        }

        return Mathf.Ceil(text.GetPreferredValues(text.text, width, Mathf.Infinity).y);
    }

    private void PositionBesidePointer(Vector2 pointerScreenPosition)
    {
        RectTransform canvasRect = tooltipCanvas.GetComponent<RectTransform>();
        float availableWidth = canvasRect.rect.width - screenEdgePadding * 2f;
        float maximumHeight = canvasRect.rect.height - screenEdgePadding * 2f;
        if (Mathf.Abs(currentTooltipWidth - Mathf.Min(tooltipWidth, availableWidth)) > 0.5f || tooltipRect.rect.height > maximumHeight)
        {
            LayoutTooltipContent();
        }

        Camera eventCamera = tooltipCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : tooltipCanvas.worldCamera;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, pointerScreenPosition, eventCamera, out Vector2 pointerLocalPosition))
        {
            return;
        }

        Rect canvasBounds = canvasRect.rect;
        float pointerX = pointerLocalPosition.x - canvasBounds.xMin;
        float pointerFromTop = canvasBounds.yMax - pointerLocalPosition.y;
        float tooltipHeight = tooltipRect.rect.height;
        float tooltipX = pointerX + cursorGap;

        if (tooltipX + currentTooltipWidth > canvasBounds.width - screenEdgePadding)
        {
            tooltipX = pointerX - cursorGap - currentTooltipWidth;
        }

        tooltipX = Mathf.Clamp(tooltipX, screenEdgePadding, canvasBounds.width - currentTooltipWidth - screenEdgePadding);
        float tooltipTop = Mathf.Clamp(pointerFromTop - cursorGap, screenEdgePadding, canvasBounds.height - tooltipHeight - screenEdgePadding);
        tooltipRect.anchoredPosition = new Vector2(tooltipX, -tooltipTop);
    }
}
