using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Character screen panel showing the slots of the currently open container. Slots are standard inventory slots,
/// so items move in and out exactly like the player's own inventory. While open, the slots are bound to the
/// container's items and written back every frame; the panel closes when the container dies or moves out of range.
/// </summary>
public class F_GUI_Container : MonoBehaviour
{
    [Header("Constants Private")]
    private const int containerGuiColumnCount = F_Ent_Container.containerSlotsPerRow;
    private const string containerGuiSlotNamePrefix = "Inventory_Slot_Container_";
    private const string containerGuiSizeTextName = "Text_Container_Size";
    private const string containerGuiWeightTextName = "Text_Container_Weight";
    private const string containerGuiHeaderPaddingName = "Container_HeaderPadding";
    private const string containerGuiTakeAllButtonName = "Button_Container_TakeAll";
    private const string containerGuiTakeAllPaddingName = "Container_TakeAllPadding";
    private const string containerGuiSizeFormat = "Size: {0}";
    private const string containerGuiWeightFormat = "Weight: {0:0.##}";
    private const string containerGuiSizeInfiniteLabel = "Infinite";
    private const string containerGuiTakeAllLabel = "Take All";

    [Header("Object Refs")]
    public F_Logic_Cursor containerGuiCursor;
    public F_GUI_Inventory_Slot containerGuiSlotPrefab;
    public GridLayoutGroup containerGuiSlotGrid;
    public TMP_Text containerGuiTitleText;

    [Header("Privates")]
    private readonly List<F_GUI_Inventory_Slot> containerGuiSlots = new List<F_GUI_Inventory_Slot>();
    private F_Ent_Container containerGuiOpenContainer;
    private TMP_Text containerGuiSizeText;
    private TMP_Text containerGuiWeightText;
    private bool containerGuiIsBuilt;
    private int containerGuiBoundSlotCount;

    /// <summary>Whether a container is currently shown.</summary>
    public bool IsOpen => containerGuiOpenContainer != null;

    /// <summary>The container currently shown, or null.</summary>
    public F_Ent_Container OpenedContainer => containerGuiOpenContainer;

    private void Awake()
    {
        EnsureBuilt();
    }

    /// <summary>Shows a container's slots and binds them to its items. Closes any other open container first.</summary>
    /// <param name="container">The container to show.</param>
    public void OpenContainer(F_Ent_Container container)
    {
        if (container == null || container.IsDead || container == containerGuiOpenContainer)
        {
            return;
        }

        CloseContainer();
        containerGuiOpenContainer = container;
        containerGuiOpenContainer.OnDied += HandleOpenContainerDied;
        UpdateInfiniteSlotRows();

        List<F_Item> containerItems = container.ContainerItems;
        EnsureSlotCount(containerItems.Count);
        RefreshContainerSlots(containerItems);

        if (containerGuiTitleText != null)
        {
            containerGuiTitleText.text = container.entInfoName;
        }

        EnsureBuilt();
        UpdateContainerSizeText();
        UpdateContainerWeightText();

        gameObject.SetActive(true);
        bool hasPlayer = containerGuiCursor != null && containerGuiCursor.playerController != null;
        container.PlayOpenSound(hasPlayer ? containerGuiCursor.playerController.gameObject : null);
    }

    /// <summary>Writes the slots back to the open container, unbinds them and hides the panel.</summary>
    public void CloseContainer()
    {
        if (containerGuiOpenContainer != null)
        {
            SyncSlotsToContainer();
            containerGuiOpenContainer.OnDied -= HandleOpenContainerDied;
        }

        containerGuiOpenContainer = null;
        containerGuiBoundSlotCount = 0;
        foreach (F_GUI_Inventory_Slot slot in containerGuiSlots)
        {
            slot.slotItemObj = null;
            slot.SetContainerTakeOnly(false);
        }

        if (containerGuiTitleText != null)
        {
            containerGuiTitleText.text = string.Empty;
        }

        if (containerGuiSizeText != null)
        {
            containerGuiSizeText.text = string.Empty;
        }

        if (containerGuiWeightText != null)
        {
            containerGuiWeightText.text = string.Empty;
        }

        GetPlayerInventory()?.invSlotContainer.Clear();
        gameObject.SetActive(false);
    }

    private void Update()
    {
        if (containerGuiOpenContainer == null)
        {
            if (gameObject.activeSelf)
            {
                CloseContainer();
            }
            return;
        }

        if (!IsContainerInRange(containerGuiOpenContainer))
        {
            CloseContainer();
        }
    }

    // Runs after the slots have handled this frame's clicks, so the container always matches what the slots show.
    // Closes straight away if that left a Destroy When Empty container empty, so nothing can be placed into it before it is removed
    private void LateUpdate()
    {
        SyncSlotsToContainer();
        if (containerGuiOpenContainer != null)
        {
            bool slotRowsChanged = UpdateInfiniteSlotRows();
            List<F_Item> containerItems = containerGuiOpenContainer.ContainerItems;
            if (slotRowsChanged || containerGuiBoundSlotCount != containerItems.Count)
            {
                RefreshContainerSlots(containerItems);
            }
            else
            {
                UpdateContainerSlotLockStates();
            }

            UpdateContainerWeightText();
        }

        if (containerGuiOpenContainer != null && containerGuiOpenContainer.TryDestroyWhenEmpty())
        {
            CloseContainer();
        }
    }

    /// <summary>Whether a container is close enough to the player to be opened or kept open.</summary>
    /// <param name="container">The container to check.</param>
    public bool IsContainerInRange(F_Ent_Container container)
    {
        if (container == null || containerGuiCursor == null || containerGuiCursor.playerController == null)
        {
            return false;
        }

        float distanceToPlayer = Vector2.Distance(container.transform.position, containerGuiCursor.playerController.transform.position);
        return distanceToPlayer <= containerGuiCursor.CursorInteractMaxDistance;
    }

    // Copies each bound slot's item into the matching container slot
    private void SyncSlotsToContainer()
    {
        if (containerGuiOpenContainer == null)
        {
            return;
        }

        List<F_Item> containerItems = containerGuiOpenContainer.ContainerItems;
        for (int slotIndex = 0; slotIndex < containerItems.Count && slotIndex < containerGuiSlots.Count; slotIndex++)
        {
            containerItems[slotIndex] = containerGuiSlots[slotIndex].slotItemObj;
        }
    }

    // Transfers container items in slot order, moving a partial final stack when that fills the inventory
    private void TakeAllItems()
    {
        F_PlayerInventory playerInventory = GetPlayerInventory();
        if (containerGuiOpenContainer == null || playerInventory == null)
        {
            return;
        }

        SyncSlotsToContainer();
        List<F_Item> containerItems = containerGuiOpenContainer.ContainerItems;
        int slotCount = Mathf.Min(containerItems.Count, containerGuiSlots.Count);
        bool pickupSoundPlayed = false;
        for (int slotIndex = 0; slotIndex < slotCount; slotIndex++)
        {
            F_Item itemToMove = containerItems[slotIndex];
            if (itemToMove == null)
            {
                continue;
            }

            int requestedCount = itemToMove.itemCount;
            int transferCount = F_Utility_Helper_Inventory.GetInventoryItemCapacity(
                itemToMove, playerInventory, requestedCount);
            if (transferCount <= 0)
            {
                break;
            }

            int inventoryItemCountBefore = F_Utility_Helper_Inventory.GetItemCountInInventory(playerInventory, itemToMove);
            bool addSucceeded = F_Utility_Helper_Inventory.AddItemToInventory(itemToMove, transferCount, playerInventory);
            int inventoryItemCountAfter = F_Utility_Helper_Inventory.GetItemCountInInventory(playerInventory, itemToMove);
            int transferredCount = Mathf.Clamp(inventoryItemCountAfter - inventoryItemCountBefore, 0, transferCount);
            if (transferredCount <= 0)
            {
                break;
            }

            if (!pickupSoundPlayed)
            {
                F_Utility_Helper_Inventory.PlayPickupSound(itemToMove);
                pickupSoundPlayed = true;
            }

            itemToMove.itemCount -= transferredCount;
            if (itemToMove.itemCount <= 0)
            {
                containerItems[slotIndex] = null;
                containerGuiSlots[slotIndex].slotItemObj = null;
                containerGuiSlots[slotIndex].SetContainerTakeOnly(containerGuiOpenContainer.containerTakeOnly);
                F_Utility_Helper_Inventory.RemoveItemFromInventory(itemToMove, playerInventory);
            }

            if (!addSucceeded || transferredCount < requestedCount)
            {
                break;
            }
        }

        bool slotRowsChanged = UpdateInfiniteSlotRows();
        if (slotRowsChanged || containerGuiBoundSlotCount != containerItems.Count)
        {
            RefreshContainerSlots(containerItems);
        }

        UpdateContainerWeightText();
    }

    private bool UpdateInfiniteSlotRows()
    {
        if (containerGuiOpenContainer == null || !containerGuiOpenContainer.containerIsInfiniteSize)
        {
            return false;
        }

        List<F_Item> containerItems = containerGuiOpenContainer.ContainerItems;
        bool slotCountChanged = containerItems.Count < containerGuiColumnCount;
        containerGuiOpenContainer.EnsureContainerSlotCount(containerGuiColumnCount);

        int rowCount;
        bool rowRemoved;
        do
        {
            rowRemoved = false;
            rowCount = containerItems.Count / containerGuiColumnCount;
            for (int rowIndex = rowCount - 1; rowIndex > 0; rowIndex--)
            {
                if (!IsContainerSlotRowEmpty(containerItems, rowIndex))
                {
                    continue;
                }

                bool isTrailingRow = rowIndex == rowCount - 1;
                int rowStartIndex = rowIndex * containerGuiColumnCount;
                if (isTrailingRow && AreContainerSlotsFilledBeforeIndex(containerItems, rowStartIndex))
                {
                    continue;
                }

                if (containerGuiOpenContainer.RemoveEmptyContainerSlotRow(containerGuiColumnCount, rowIndex))
                {
                    slotCountChanged = true;
                    rowRemoved = true;
                    break;
                }
            }
        }
        while (rowRemoved);

        if (AreAllContainerSlotsFilled(containerItems))
        {
            containerGuiOpenContainer.EnsureContainerSlotCount(containerItems.Count + containerGuiColumnCount);
            slotCountChanged = true;
        }

        return slotCountChanged;
    }

    private bool AreAllContainerSlotsFilled(List<F_Item> containerItems)
    {
        if (containerItems.Count == 0)
        {
            return false;
        }

        foreach (F_Item containerItem in containerItems)
        {
            if (containerItem == null)
            {
                return false;
            }
        }

        return true;
    }

    private bool IsContainerSlotRowEmpty(List<F_Item> containerItems, int rowIndex)
    {
        int rowStartIndex = rowIndex * containerGuiColumnCount;
        for (int slotIndex = rowStartIndex; slotIndex < rowStartIndex + containerGuiColumnCount; slotIndex++)
        {
            if (containerItems[slotIndex] != null)
            {
                return false;
            }
        }

        return true;
    }

    private bool AreContainerSlotsFilledBeforeIndex(List<F_Item> containerItems, int endIndex)
    {
        for (int slotIndex = 0; slotIndex < endIndex; slotIndex++)
        {
            if (containerItems[slotIndex] == null)
            {
                return false;
            }
        }

        return true;
    }

    private void RefreshContainerSlots(List<F_Item> containerItems)
    {
        EnsureSlotCount(containerItems.Count);
        F_PlayerInventory playerInventory = GetPlayerInventory();
        playerInventory?.invSlotContainer.Clear();

        for (int slotIndex = 0; slotIndex < containerGuiSlots.Count; slotIndex++)
        {
            F_GUI_Inventory_Slot slot = containerGuiSlots[slotIndex];
            bool isUsed = slotIndex < containerItems.Count;
            slot.slotItemObj = isUsed ? containerItems[slotIndex] : null;
            slot.SetContainerTakeOnly(isUsed && containerGuiOpenContainer.containerTakeOnly);
            slot.gameObject.SetActive(isUsed);
            if (isUsed)
            {
                playerInventory?.invSlotContainer.Add(slot);
            }
        }

        containerGuiBoundSlotCount = containerItems.Count;
    }

    private void UpdateContainerSlotLockStates()
    {
        if (containerGuiOpenContainer == null)
        {
            return;
        }

        int slotCount = Mathf.Min(containerGuiOpenContainer.ContainerItems.Count, containerGuiSlots.Count);
        for (int slotIndex = 0; slotIndex < containerGuiSlots.Count; slotIndex++)
        {
            F_GUI_Inventory_Slot slot = containerGuiSlots[slotIndex];
            bool isUsed = slotIndex < slotCount;
            slot.SetContainerTakeOnly(isUsed && containerGuiOpenContainer.containerTakeOnly);
        }
    }

    // Closes before the container drops its items, so the drop sees every item the player left inside
    private void HandleOpenContainerDied(F_Ent deadEnt)
    {
        CloseContainer();
    }

    // Creates slots until there are enough for the container; extra slots are hidden rather than destroyed
    private void EnsureSlotCount(int slotCount)
    {
        while (containerGuiSlots.Count < slotCount)
        {
            F_GUI_Inventory_Slot slot = Instantiate(containerGuiSlotPrefab, containerGuiSlotGrid.transform);
            slot.name = containerGuiSlotNamePrefix + containerGuiSlots.Count;
            slot.cursorObj = containerGuiCursor;
            slot.slotType = enumSlotType.MiscAny;
            containerGuiSlots.Add(slot);
        }
    }

    // Updates the size label to reflect whether the container has a fixed slot count or infinite capacity
    private void UpdateContainerSizeText()
    {
        if (containerGuiSizeText == null || containerGuiOpenContainer == null)
        {
            return;
        }

        string sizeValue = containerGuiOpenContainer.containerIsInfiniteSize
            ? containerGuiSizeInfiniteLabel
            : containerGuiOpenContainer.containerSlotCount.ToString();
        containerGuiSizeText.text = string.Format(containerGuiSizeFormat, sizeValue);
    }

    // Uses the player's item-weight calculation so stack and loaded-ammunition weight match carried weight rules
    private void UpdateContainerWeightText()
    {
        if (containerGuiWeightText == null || containerGuiOpenContainer == null)
        {
            return;
        }

        F_PlayerInventory playerInventory = GetPlayerInventory();
        float containerWeight = playerInventory != null
            ? playerInventory.CalculateWeightForItems(containerGuiOpenContainer.ContainerItems)
            : 0f;
        containerGuiWeightText.text = string.Format(containerGuiWeightFormat, containerWeight);
    }

    // Adds the size and weight labels, spacing and Take All button around the title and slot grid from the prefab.
    // Also called when a container opens, as that happens before the panel first wakes
    private void EnsureBuilt()
    {
        if (containerGuiIsBuilt)
        {
            return;
        }

        containerGuiIsBuilt = true;
        int padding = Mathf.RoundToInt(F_Utility_Config_Gui.cfgGuiSpacingLarge);
        VerticalLayoutGroup panelLayout = GetComponent<VerticalLayoutGroup>();
        panelLayout.padding = new RectOffset(padding, padding, padding, padding);
        panelLayout.spacing = F_Utility_Config_Gui.cfgGuiSpacingSmall;
        containerGuiSlotGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        containerGuiSlotGrid.constraintCount = containerGuiColumnCount;

        int nextSiblingIndex = containerGuiTitleText.transform.GetSiblingIndex() + 1;
        containerGuiSizeText = CreateInfoText(containerGuiSizeTextName, nextSiblingIndex);
        containerGuiWeightText = CreateInfoText(containerGuiWeightTextName, nextSiblingIndex + 1);
        CreateSpacer(containerGuiHeaderPaddingName).SetSiblingIndex(nextSiblingIndex + 2);

        CreateSpacer(containerGuiTakeAllPaddingName);
        Button takeAllButton = F_Utility_Helper_Gui.CreateButton(containerGuiTakeAllButtonName, transform, enumGuiFrameStyle.Button,
            containerGuiTakeAllLabel, F_Utility_Config_Gui.cfgGuiFontSizeBody, TakeAllItems);
        F_Utility_Helper_Gui.SetPreferredHeight(takeAllButton, F_Utility_Config_Gui.cfgGuiOptionHeight);
        takeAllButton.GetComponent<LayoutElement>().preferredWidth = F_Utility_Config_Gui.cfgGuiButtonWidth;
    }

    private TMP_Text CreateInfoText(string textName, int siblingIndex)
    {
        TMP_Text infoText = F_Utility_Helper_Gui.CreateText(textName, transform, string.Empty, enumGuiTextStyle.Body, TextAlignmentOptions.Center);
        F_Utility_Helper_Gui.SetPreferredHeight(infoText, F_Utility_Config_Gui.cfgGuiHeaderHeight);
        infoText.GetComponent<LayoutElement>().flexibleWidth = 1f;
        infoText.transform.SetSiblingIndex(siblingIndex);
        return infoText;
    }

    // Extra gap between the header, slots and button on top of the layout's own spacing
    private RectTransform CreateSpacer(string spacerName)
    {
        RectTransform spacerRect = F_Utility_Helper_Gui.CreateRect(spacerName, transform);
        F_Utility_Helper_Gui.SetPreferredHeight(spacerRect, F_Utility_Config_Gui.cfgGuiSpacingSmall);
        return spacerRect;
    }

    private F_PlayerInventory GetPlayerInventory()
    {
        return containerGuiCursor != null && containerGuiCursor.playerController != null
            ? containerGuiCursor.playerController.playerInventory
            : null;
    }
}
