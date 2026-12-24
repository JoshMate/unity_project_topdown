using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Displays a dynamic right-click context menu of actions available for an inventory item.</summary>
/// <remarks>The option list comes from <see cref="F_Item.GetContextMenuActions"/> so new item types can
/// expose additional actions without any change to this component; clicking an option routes through
/// <see cref="F_Utility_Helper_ContextMenu"/> so the executed behavior stays centralized and reusable.</remarks>
public class F_GUI_ItemContextMenu : MonoBehaviour
{
    [Header("Constants Private")]
    private const float contentPadding = F_Utility_Config_Gui.cfgGuiSpacingMedium;
    private const float borderThickness = F_Utility_Config_Gui.cfgGuiBorderThickness;
    private const float headerHeight = F_Utility_Config_Gui.cfgGuiHeaderHeight;
    private const float optionHeight = F_Utility_Config_Gui.cfgGuiOptionHeight;
    private const float optionSpacing = F_Utility_Config_Gui.cfgGuiSpacingTiny;
    private const float autoCloseDistance = 400f;
    // Space occupied by the item name header and its divider before the option list begins
    private const float separatorTop = contentPadding + headerHeight + contentPadding;
    private const float headerBlockHeight = separatorTop + borderThickness + contentPadding;

    [Header("Context Menu References")]
    public Canvas contextMenuCanvas;
    public RectTransform contextMenuRect;
    public CanvasGroup contextMenuCanvasGroup;

    [Header("Context Action Sounds")]
    public AudioClip unloadActionSound;

    [Header("Privates")]
    private RectTransform contentRect;
    private TMP_Text headerLabel;
    private GameObject backdropObj;
    private F_Item displayedItem;
    private F_PlayerInventory ownerInventory;
    private Vector2 openPointerScreenPosition;
    private readonly List<GameObject> spawnedOptionObjs = new List<GameObject>();

    /// <summary>True while the context menu is currently visible.</summary>
    public bool IsOpen { get; private set; }

    private void Awake()
    {
        BuildMenu();
        Hide();
    }

    /// <summary>Builds and shows the context menu for an item's available actions, positioned beside the pointer.</summary>
    /// <param name="item">The item whose context menu actions should be listed.</param>
    /// <param name="pointerScreenPosition">The screen position that triggered the menu (e.g. a right-click).</param>
    /// <param name="playerInventory">The inventory that currently owns the item.</param>
    public void Show(F_Item item, Vector2 pointerScreenPosition, F_PlayerInventory playerInventory)
    {
        if (item == null)
        {
            Hide();
            return;
        }

        displayedItem = item;
        ownerInventory = playerInventory;
        openPointerScreenPosition = pointerScreenPosition;
        // The stack count is only shown when above one
        headerLabel.text = item.itemCount > 1 ? $"{item.itemName} ({item.itemCount})" : item.itemName;
        BuildOptions(item.GetContextMenuActions());

        SetVisible(true);
        F_Utility_Helper_Gui.PlacePopupBesidePointer(contextMenuRect, contextMenuCanvas, pointerScreenPosition, F_Utility_Config_Gui.cfgGuiContextMenuCursorGap);
    }

    /// <summary>Hides the context menu and clears its dynamically built options.</summary>
    public void Hide()
    {
        displayedItem = null;
        ownerInventory = null;
        ClearOptions();
        SetVisible(false);
    }

    /// <summary>Closes the menu once the pointer strays far enough from where it was opened.</summary>
    /// <param name="currentPointerScreenPosition">The pointer's current screen position, in pixels.</param>
    public void CloseIfPointerMovedAway(Vector2 currentPointerScreenPosition)
    {
        if (IsOpen && Vector2.Distance(currentPointerScreenPosition, openPointerScreenPosition) > autoCloseDistance)
        {
            Hide();
        }
    }

    private void SetVisible(bool isVisible)
    {
        IsOpen = isVisible;
        contextMenuCanvasGroup.alpha = isVisible ? 1f : 0f;
        contextMenuCanvasGroup.interactable = isVisible;
        contextMenuCanvasGroup.blocksRaycasts = isVisible;
        backdropObj.SetActive(isVisible);
    }

    // The panel's frame is part of the prefab; the header, divider and backdrop are added here
    private void BuildMenu()
    {
        contentRect = F_Utility_Helper_Gui.CreateRect("ContextMenu_Content", contextMenuRect);
        F_Utility_Helper_Gui.StretchRect(contentRect, borderThickness);

        headerLabel = F_Utility_Helper_Gui.CreateText("ContextMenu_Header", contentRect, string.Empty, F_Utility_Config_Gui.cfgGuiFontSizeBody, TextAlignmentOptions.MidlineLeft);
        headerLabel.fontStyle = FontStyles.Bold;
        F_Utility_Helper_Gui.PlaceRectTopStretch(headerLabel.rectTransform, contentPadding, headerHeight, contentPadding);

        RectTransform separatorRect = F_Utility_Helper_Gui.CreateSeparator("ContextMenu_HeaderSeparator", contentRect);
        F_Utility_Helper_Gui.PlaceRectTopStretch(separatorRect, separatorTop, borderThickness, contentPadding);

        backdropObj = F_Utility_Helper_Gui.CreateBackdropButton("ContextMenu_Backdrop", contextMenuRect.parent, Hide).gameObject;
        backdropObj.transform.SetAsFirstSibling();
    }

    private void ClearOptions()
    {
        foreach (GameObject optionObj in spawnedOptionObjs)
        {
            Destroy(optionObj);
        }

        spawnedOptionObjs.Clear();
    }

    private void BuildOptions(List<enumItemContextAction> actions)
    {
        ClearOptions();
        int optionCount = actions != null ? actions.Count : 0;
        for (int optionIndex = 0; optionIndex < optionCount; optionIndex++)
        {
            enumItemContextAction action = actions[optionIndex];
            Button optionButton = F_Utility_Helper_Gui.CreateButton($"ContextMenu_Option_{action}", contentRect, enumGuiFrameStyle.Option,
                F_Utility_Helper_ContextMenu.GetActionLabel(action), F_Utility_Config_Gui.cfgGuiFontSizeBody, () => OnOptionClicked(action), TextAlignmentOptions.MidlineLeft);
            F_Utility_Helper_Gui.PlaceRectTopStretch((RectTransform)optionButton.transform,
                headerBlockHeight + optionIndex * (optionHeight + optionSpacing), optionHeight, contentPadding);
            spawnedOptionObjs.Add(optionButton.gameObject);
        }

        float contentHeight = headerBlockHeight + optionCount * optionHeight + Mathf.Max(0, optionCount - 1) * optionSpacing + contentPadding;
        contextMenuRect.sizeDelta = new Vector2(F_Utility_Config_Gui.cfgGuiContextMenuWidth, contentHeight + borderThickness * 2f);
    }

    private AudioClip GetActionSound(enumItemContextAction action)
    {
        switch (action)
        {
            case enumItemContextAction.Unload:
                return unloadActionSound;
            default:
                return null;
        }
    }

    private void OnOptionClicked(enumItemContextAction action)
    {
        F_Item item = displayedItem;
        F_PlayerInventory playerInventory = ownerInventory;
        Hide();
        F_Utility_Helper_ContextMenu.ExecuteAction(action, item, playerInventory, GetActionSound(action));
    }
}
