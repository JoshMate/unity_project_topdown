using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class F_Utility_Helper_Inventory
{
    [Header("Constants Private")]
    private const int cfgInventorySingleTransferCount = 1;
    private const int cfgInventoryHalfStackDivisor = 2;

    /// <summary>Checks whether an item is compatible with an inventory slot.</summary>
    /// <param name="slotToCheck">The inventory slot to validate.</param>
    /// <param name="itemToCheck">The item being placed.</param>
    /// <returns>True when the slot accepts the item's type.</returns>
    public static bool CheckIfItemTypeMatchesSlotType(F_GUI_Inventory_Slot slotToCheck, F_Item itemToCheck)
    {
        if (slotToCheck == null || itemToCheck == null || slotToCheck.isSlotLocked)
        {
            return false;
        }

        if (slotToCheck.slotType == enumSlotType.MiscAny)
        {
            return true;
        }

        if (slotToCheck.slotType == enumSlotType.GearAccessory)
        {
            return itemToCheck.itemType == enumItemType.GearAccessory;
        }

        if (slotToCheck.slotType == enumSlotType.GearBack)
        {
            return itemToCheck.itemType == enumItemType.GearBack;
        }

        if (slotToCheck.slotType == enumSlotType.GearBoots)
        {
            return itemToCheck.itemType == enumItemType.GearBoots;
        }

        if (slotToCheck.slotType == enumSlotType.GearChest)
        {
            return itemToCheck.itemType == enumItemType.GearChest;
        }

        if (slotToCheck.slotType == enumSlotType.GearFace)
        {
            return itemToCheck.itemType == enumItemType.GearFace;
        }

        if (slotToCheck.slotType == enumSlotType.GearGloves)
        {
            return itemToCheck.itemType == enumItemType.GearGloves;
        }

        if (slotToCheck.slotType == enumSlotType.GearHelmet)
        {
            return itemToCheck.itemType == enumItemType.GearHelmet;
        }

        if (slotToCheck.slotType == enumSlotType.GearLegs)
        {
            return itemToCheck.itemType == enumItemType.GearLegs;
        }

        if (slotToCheck.slotType == enumSlotType.MiscActive)
        {
            return IsConsumableItemType(itemToCheck.itemType);
        }

        if (slotToCheck.slotType == enumSlotType.WeaponPrimary)
        {
            return itemToCheck.itemType == enumItemType.WeaponFirearmLongArm ||
                   itemToCheck.itemType == enumItemType.WeaponMeleeTwoHanded;
        }

        if (slotToCheck.slotType == enumSlotType.WeaponSecondary)
        {
            return itemToCheck.itemType == enumItemType.WeaponFirearmSmallArm ||
                   itemToCheck.itemType == enumItemType.WeaponMeleeOneHanded;
        }

        return false;
    }

    /// <summary>Returns whether the item type is a consumable type, which can be placed in quick slots.</summary>
    public static bool IsConsumableItemType(enumItemType itemType)
    {
        return itemType == enumItemType.ConsumableFood ||
               itemType == enumItemType.ConsumableDrink ||
               itemType == enumItemType.ConsumableMedicine ||
               itemType == enumItemType.ConsumableUtility;
    }

    /// <summary>Creates new item instances from a template, stacks them where possible, and drops any remainder at the player.</summary>
    /// <param name="itemTemplate">The item prefab or scene item used as the instance template.</param>
    /// <param name="count">The number of items to add.</param>
    /// <param name="playerInventory">The inventory that receives the new item instances.</param>
    /// <returns>True when all requested items were added or dropped as the full-inventory fallback.</returns>
    public static bool AddItemToInventory(F_Item itemTemplate, int count, F_PlayerInventory playerInventory)
    {
        if (itemTemplate == null || playerInventory == null || count <= 0)
        {
            return false;
        }

        List<F_GUI_Inventory_Slot> inventorySlots = playerInventory.invSlotInventory;
        int remainingCount = count;

        if (inventorySlots != null)
        {
            for (int slotIndex = 0; slotIndex < inventorySlots.Count && remainingCount > 0; slotIndex++)
            {
                F_GUI_Inventory_Slot slot = inventorySlots[slotIndex];
                if (slot == null || slot.isSlotLocked || !AreStackCompatible(itemTemplate, slot.slotItemObj))
                {
                    continue;
                }

                remainingCount -= AddToStack(slot.slotItemObj, remainingCount);
            }

            int maximumStackCount = Mathf.Max(1, itemTemplate.ItemCountMaxValue);
            for (int slotIndex = 0; slotIndex < inventorySlots.Count && remainingCount > 0; slotIndex++)
            {
                F_GUI_Inventory_Slot slot = inventorySlots[slotIndex];
                if (slot == null || slot.isSlotLocked || slot.slotItemObj != null ||
                    !CheckIfItemTypeMatchesSlotType(slot, itemTemplate))
                {
                    continue;
                }

                int stackCount = Mathf.Min(remainingCount, maximumStackCount);
                F_Item newItem = CreateItemInstance(itemTemplate, playerInventory.transform.position, stackCount);
                if (newItem == null)
                {
                    return false;
                }

                slot.slotItemObj = newItem;
                newItem.SetInventoryStoredState(true);
                remainingCount -= stackCount;
            }
        }

        if (remainingCount > 0)
        {
            F_Item remainderItem = CreateItemInstance(itemTemplate, playerInventory.transform.position, remainingCount);
            if (remainderItem == null)
            {
                return false;
            }

            DropItemFromInventory(remainderItem, playerInventory);
        }

        return true;
    }

    /// <summary>Creates new item instances inside a container, stacking onto compatible items first and then filling empty slots. Anything that does not fit in a finite container is discarded.</summary>
    /// <param name="itemTemplate">The item prefab used as the instance template.</param>
    /// <param name="count">The number of items to add.</param>
    /// <param name="container">The container that receives the new item instances.</param>
    /// <param name="onItemCreated">Called with each new item instance, e.g. to roll its durability; not called for stacks that only grow.</param>
    /// <returns>The number of items actually added.</returns>
    public static int AddItemToContainer(F_Item itemTemplate, int count, F_Ent_Container container, System.Action<F_Item> onItemCreated = null)
    {
        if (itemTemplate == null || container == null || count <= 0)
        {
            return 0;
        }

        List<F_Item> containerItems = container.ContainerItems;
        int remainingCount = count;

        for (int slotIndex = 0; slotIndex < containerItems.Count && remainingCount > 0; slotIndex++)
        {
            if (AreStackCompatible(itemTemplate, containerItems[slotIndex]))
            {
                remainingCount -= AddToStack(containerItems[slotIndex], remainingCount);
            }
        }

        int maximumStackCount = Mathf.Max(1, itemTemplate.ItemCountMaxValue);
        int nextSlotIndex = 0;
        while (remainingCount > 0)
        {
            while (nextSlotIndex < containerItems.Count && remainingCount > 0)
            {
                int slotIndex = nextSlotIndex++;
                if (containerItems[slotIndex] != null)
                {
                    continue;
                }

                int stackCount = Mathf.Min(remainingCount, maximumStackCount);
                F_Item newItem = CreateItemInstance(itemTemplate, container.transform.position, stackCount);
                if (newItem == null)
                {
                    return count - remainingCount;
                }

                // Containers can fill while their scene is still loading, when another scene is active; keep the item
                // in the container's scene so it is not destroyed when the active (loading) scene unloads
                SceneManager.MoveGameObjectToScene(newItem.gameObject, container.gameObject.scene);
                newItem.SetInventoryStoredState(true);
                onItemCreated?.Invoke(newItem);
                containerItems[slotIndex] = newItem;
                remainingCount -= stackCount;
            }

            if (remainingCount <= 0 || !container.containerIsInfiniteSize)
            {
                break;
            }

            container.EnsureContainerSlotCount(containerItems.Count + F_Ent_Container.containerSlotsPerRow);
        }

        return count - remainingCount;
    }

    /// <summary>Drops every item held by a container onto free grid cells around it, one item per cell, and empties the container.</summary>
    /// <param name="container">The container releasing its items.</param>
    /// <param name="searchRadiusMax">How many rings of grid cells to search for free space; items beyond that drop on the container itself.</param>
    public static void DropContainerContents(F_Ent_Container container, int searchRadiusMax)
    {
        if (container == null)
        {
            return;
        }

        List<F_Item> containerItems = container.ContainerItems;
        List<F_Item> itemsToDrop = new List<F_Item>();
        for (int slotIndex = 0; slotIndex < containerItems.Count; slotIndex++)
        {
            if (containerItems[slotIndex] != null)
            {
                itemsToDrop.Add(containerItems[slotIndex]);
            }

            containerItems[slotIndex] = null;
        }

        Vector3 containerPosition = container.transform.position;
        List<Vector2> freeCells = F_Utility_Helper_Physics.FindFreeGridCells(
            containerPosition, itemsToDrop.Count, searchRadiusMax, container.gameObject);

        for (int itemIndex = 0; itemIndex < itemsToDrop.Count; itemIndex++)
        {
            Vector3 dropPosition = itemIndex < freeCells.Count
                ? new Vector3(freeCells[itemIndex].x, freeCells[itemIndex].y, containerPosition.z)
                : containerPosition;
            DropItemFromInventoryInternal(itemsToDrop[itemIndex], null, dropPosition, false);
        }
    }

    /// <summary>Removes the loaded ammo from a weapon and adds it to the inventory as new ammo items.</summary>
    /// <param name="weapon">The weapon to unload.</param>
    /// <param name="playerInventory">The inventory that receives the ammo (overflow drops under the player).</param>
    /// <returns>The number of rounds moved into the inventory; 0 when nothing could be unloaded.</returns>
    public static int UnloadWeaponAmmoToInventory(F_Item_Weapon_Firearm weapon, F_PlayerInventory playerInventory)
    {
        if (weapon == null || playerInventory == null || !weapon.CanUnloadAmmo)
        {
            return 0;
        }

        F_Item ammoTemplate = weapon.WeaponAmmoItem;
        int unloadedAmmo = weapon.TakeLoadedAmmo();
        if (unloadedAmmo <= 0)
        {
            return 0;
        }

        AddItemToInventory(ammoTemplate, unloadedAmmo, playerInventory);
        return unloadedAmmo;
    }

    /// <summary>Returns how many items from a stack can fit in unlocked inventory slots without dropping any remainder.</summary>
    /// <param name="itemTemplate">The item definition used to check stack and slot compatibility.</param>
    /// <param name="playerInventory">The inventory that would receive the items.</param>
    /// <param name="requestedCount">The maximum number of items to fit.</param>
    /// <returns>The number of items that can be added safely.</returns>
    public static int GetInventoryItemCapacity(F_Item itemTemplate, F_PlayerInventory playerInventory, int requestedCount)
    {
        if (itemTemplate == null || playerInventory == null || playerInventory.invSlotInventory == null || requestedCount <= 0)
        {
            return 0;
        }

        int remainingCapacity = requestedCount;
        List<F_GUI_Inventory_Slot> inventorySlots = playerInventory.invSlotInventory;
        for (int slotIndex = 0; slotIndex < inventorySlots.Count && remainingCapacity > 0; slotIndex++)
        {
            F_GUI_Inventory_Slot slot = inventorySlots[slotIndex];
            if (slot == null || slot.isSlotLocked || !AreStackCompatible(itemTemplate, slot.slotItemObj))
            {
                continue;
            }

            int availableStackSpace = Mathf.Max(0, slot.slotItemObj.ItemCountMaxValue - slot.slotItemObj.itemCount);
            remainingCapacity -= Mathf.Min(remainingCapacity, availableStackSpace);
        }

        if (remainingCapacity <= 0)
        {
            return requestedCount;
        }

        int maximumStackCount = Mathf.Max(1, itemTemplate.ItemCountMaxValue);
        for (int slotIndex = 0; slotIndex < inventorySlots.Count && remainingCapacity > 0; slotIndex++)
        {
            F_GUI_Inventory_Slot slot = inventorySlots[slotIndex];
            if (slot == null || slot.isSlotLocked || slot.slotItemObj != null ||
                !CheckIfItemTypeMatchesSlotType(slot, itemTemplate))
            {
                continue;
            }

            remainingCapacity -= Mathf.Min(remainingCapacity, maximumStackCount);
        }

        return requestedCount - remainingCapacity;
    }

    /// <summary>Moves an existing item into the player's inventory, stacking it or dropping it under the player if no slot accepts it.</summary>
    /// <param name="itemToMove">The existing item instance to move.</param>
    /// <param name="playerInventory">The inventory that receives the item.</param>
    /// <returns>True when the item was already stored, moved, merged, or dropped as a fallback.</returns>
    public static bool MoveItemToInventory(F_Item itemToMove, F_PlayerInventory playerInventory)
    {
        if (itemToMove == null || playerInventory == null || itemToMove.itemCount <= 0)
        {
            return false;
        }

        List<F_GUI_Inventory_Slot> allSlots = GetAllSlots(playerInventory);
        for (int slotIndex = 0; slotIndex < allSlots.Count; slotIndex++)
        {
            F_GUI_Inventory_Slot slot = allSlots[slotIndex];
            if (slot != null && !slot.isSlotLocked && slot.slotItemObj == itemToMove)
            {
                return true;
            }
        }

        bool transferredToExistingStack = false;
        List<F_GUI_Inventory_Slot> inventorySlots = playerInventory.invSlotInventory;
        if (inventorySlots != null)
        {
            for (int slotIndex = 0; slotIndex < inventorySlots.Count; slotIndex++)
            {
                F_GUI_Inventory_Slot slot = inventorySlots[slotIndex];
                if (slot == null || slot.isSlotLocked || slot.slotItemObj == null)
                {
                    continue;
                }

                int transferredCount = MergeItemStacks(itemToMove, slot.slotItemObj);
                transferredToExistingStack |= transferredCount > 0;
                if (itemToMove.itemCount <= 0)
                {
                    PlayPickupSound(itemToMove);
                    RemoveItemFromInventory(itemToMove, playerInventory);
                    return true;
                }
            }

            for (int slotIndex = 0; slotIndex < inventorySlots.Count; slotIndex++)
            {
                F_GUI_Inventory_Slot slot = inventorySlots[slotIndex];
                if (slot == null || slot.isSlotLocked || slot.slotItemObj != null ||
                    !CheckIfItemTypeMatchesSlotType(slot, itemToMove))
                {
                    continue;
                }

                ClearItemReferences(itemToMove, playerInventory);
                slot.slotItemObj = itemToMove;
                itemToMove.SetInventoryStoredState(true);
                PlayPickupSound(itemToMove);
                return true;
            }
        }

        if (transferredToExistingStack)
        {
            PlayPickupSound(itemToMove);
        }

        DropItemFromInventoryInternal(itemToMove, playerInventory, null, false);
        return true;
    }

    /// <summary>Moves an existing floor item into the cursor-held inventory position.</summary>
    /// <param name="itemToMove">The existing item instance to pick up.</param>
    /// <param name="cursor">The cursor that will hold the item.</param>
    /// <returns>True if the cursor was empty or already held this item.</returns>
    public static bool MoveItemToInventory(F_Item itemToMove, F_Logic_Cursor cursor)
    {
        if (itemToMove == null || cursor == null ||
            (cursor.cursorHeldItemObj != null && cursor.cursorHeldItemObj != itemToMove))
        {
            return false;
        }

        if (cursor.cursorHeldItemObj == itemToMove)
        {
            return true;
        }

        F_PlayerInventory playerInventory = cursor.playerController != null
            ? cursor.playerController.playerInventory
            : null;
        if (playerInventory != null)
        {
            ClearItemReferences(itemToMove, playerInventory);
        }

        cursor.cursorHeldItemObj = itemToMove;
        itemToMove.SetInventoryStoredState(true);
        PlayPickupSound(itemToMove);
        return true;
    }

    /// <summary>Moves an inventory item into the first eligible open-container slot, or drops it when no destination is available.</summary>
    /// <param name="itemToMove">The existing item instance to move.</param>
    /// <param name="sourceSlot">The inventory slot currently holding the item.</param>
    /// <param name="playerInventory">The inventory whose item references should be updated.</param>
    /// <param name="containerScreen">The screen that may have an open destination container.</param>
    /// <returns>True when the item was moved or dropped.</returns>
    public static bool MoveItemToContainerOrDrop(
        F_Item itemToMove,
        F_GUI_Inventory_Slot sourceSlot,
        F_PlayerInventory playerInventory,
        F_GUI_Container containerScreen)
    {
        if (itemToMove == null || sourceSlot == null || playerInventory == null ||
            sourceSlot.slotItemObj != itemToMove || itemToMove.itemCount <= 0)
        {
            return false;
        }

        if (containerScreen != null && containerScreen.IsOpen &&
            containerScreen.OpenedContainer != null && playerInventory.invSlotContainer != null)
        {
            List<F_GUI_Inventory_Slot> containerSlots = playerInventory.invSlotContainer;
            for (int slotIndex = 0; slotIndex < containerSlots.Count; slotIndex++)
            {
                F_GUI_Inventory_Slot destinationSlot = containerSlots[slotIndex];
                if (destinationSlot == null || destinationSlot == sourceSlot || destinationSlot.isSlotLocked ||
                    destinationSlot.slotItemObj != null || !CheckIfItemTypeMatchesSlotType(destinationSlot, itemToMove))
                {
                    continue;
                }

                sourceSlot.slotItemObj = null;
                destinationSlot.slotItemObj = itemToMove;
                itemToMove.SetInventoryStoredState(true);
                PlayDropSound(itemToMove);
                return true;
            }
        }

        return DropItemFromInventory(itemToMove, playerInventory);
    }

    /// <summary>Moves an item from an open container into the first compatible empty player inventory slot.</summary>
    /// <param name="itemToMove">The existing item instance to move.</param>
    /// <param name="sourceSlot">The container slot currently holding the item.</param>
    /// <param name="playerInventory">The inventory that receives the item.</param>
    /// <returns>True if the item moved; otherwise false, leaving it in the container.</returns>
    public static bool MoveItemFromContainerToInventory(
        F_Item itemToMove,
        F_GUI_Inventory_Slot sourceSlot,
        F_PlayerInventory playerInventory)
    {
        if (itemToMove == null || sourceSlot == null || playerInventory == null ||
            sourceSlot.slotItemObj != itemToMove || itemToMove.itemCount <= 0 ||
            playerInventory.invSlotContainer == null || !playerInventory.invSlotContainer.Contains(sourceSlot) ||
            playerInventory.invSlotInventory == null)
        {
            return false;
        }

        List<F_GUI_Inventory_Slot> inventorySlots = playerInventory.invSlotInventory;
        for (int slotIndex = 0; slotIndex < inventorySlots.Count; slotIndex++)
        {
            F_GUI_Inventory_Slot destinationSlot = inventorySlots[slotIndex];
            if (destinationSlot == null || destinationSlot.isSlotLocked || destinationSlot.slotItemObj != null ||
                !CheckIfItemTypeMatchesSlotType(destinationSlot, itemToMove))
            {
                continue;
            }

            sourceSlot.slotItemObj = null;
            destinationSlot.slotItemObj = itemToMove;
            itemToMove.SetInventoryStoredState(true);
            PlayPickupSound(itemToMove);
            return true;
        }

        return false;
    }

    /// <summary>Drops an inventory item at the cursor position, or beneath the player when no position is provided.</summary>
    /// <param name="itemToDrop">The existing item instance to drop.</param>
    /// <param name="playerInventory">The inventory whose references should be cleared.</param>
    /// <param name="cursorWorldPosition">Optional world position for the drop; omitted values fall back to the player.</param>
    /// <returns>True when the item was released to the world.</returns>
    public static bool DropItemFromInventory(
        F_Item itemToDrop,
        F_PlayerInventory playerInventory,
        Vector3? cursorWorldPosition = null)
    {
        return DropItemFromInventoryInternal(itemToDrop, playerInventory, cursorWorldPosition, true);
    }

    private static bool DropItemFromInventoryInternal(
        F_Item itemToDrop,
        F_PlayerInventory playerInventory,
        Vector3? cursorWorldPosition,
        bool playDropSound)
    {
        if (itemToDrop == null)
        {
            return false;
        }

        Vector3 fallbackPosition = playerInventory != null
            ? playerInventory.transform.position
            : itemToDrop.transform.position;
        Vector3 dropPosition = cursorWorldPosition ?? fallbackPosition;
        if (!IsFinite(dropPosition))
        {
            dropPosition = fallbackPosition;
        }

        ClearItemReferences(itemToDrop, playerInventory);
        itemToDrop.SetInventoryStoredState(false);
        itemToDrop.transform.position = dropPosition;

        if (playDropSound)
        {
            PlayDropSound(itemToDrop);
        }

        return true;
    }

    /// <summary>Plays the pickup sound configured on an item, when available.</summary>
    /// <param name="item">The item whose pickup sound should play.</param>
    public static void PlayPickupSound(F_Item item)
    {
        if (item != null && item.itemSoundPickup != null)
        {
            F_Logic_Audio.PlaySound(
                item.itemSoundPickup,
                EnumSoundType.Direct);
        }
    }

    /// <summary>Plays the drop sound configured on an item, when available.</summary>
    /// <param name="item">The item whose drop sound should play.</param>
    public static void PlayDropSound(F_Item item)
    {
        if (item != null && item.itemSoundDrop != null)
        {
            F_Logic_Audio.PlaySound(
                item.itemSoundDrop,
                EnumSoundType.Direct);
        }
    }

    /// <summary>Removes an item from all inventory references and permanently destroys its instance.</summary>
    /// <param name="itemToRemove">The item instance to delete.</param>
    /// <param name="playerInventory">The inventory whose references should be cleared.</param>
    /// <returns>True if the item instance was removed.</returns>
    public static bool RemoveItemFromInventory(F_Item itemToRemove, F_PlayerInventory playerInventory)
    {
        if (itemToRemove == null)
        {
            return false;
        }

        if (!itemToRemove.gameObject.scene.IsValid())
        {
            return false;
        }

        ClearItemReferences(itemToRemove, playerInventory);
        itemToRemove.SetInventoryStoredState(false);
        Object.Destroy(itemToRemove.gameObject);
        return true;
    }

    /// <summary>Transfers as much of one compatible item stack as the destination can hold.</summary>
    /// <param name="sourceItem">The item whose count is reduced.</param>
    /// <param name="destinationStack">The item stack whose count is increased.</param>
    /// <returns>The number of items transferred.</returns>
    public static int MergeItemStacks(F_Item sourceItem, F_Item destinationStack)
    {
        if (sourceItem == null || destinationStack == null || sourceItem == destinationStack ||
            !AreStackCompatible(sourceItem, destinationStack) || sourceItem.itemCount <= 0)
        {
            return 0;
        }

        int transferredCount = AddToStack(destinationStack, sourceItem.itemCount);
        sourceItem.itemCount -= transferredCount;
        return transferredCount;
    }

    /// <summary>Works out how many items a click should move from a stack based on the held modifier keys.</summary>
    /// <param name="controls">The shared controls used to read the modifier keys.</param>
    /// <param name="stackCount">The number of items in the stack being clicked or held.</param>
    /// <returns>1 with the control modifier, half rounded up with the shift modifier, otherwise the whole stack.</returns>
    public static int GetModifierTransferCount(F_Logic_Controls controls, int stackCount)
    {
        if (controls == null)
        {
            return stackCount;
        }

        if (controls.IsControlModifierHeld())
        {
            return Mathf.Min(stackCount, cfgInventorySingleTransferCount);
        }

        if (controls.IsShiftModifierHeld())
        {
            return (stackCount + cfgInventoryHalfStackDivisor - 1) / cfgInventoryHalfStackDivisor;
        }

        return stackCount;
    }

    /// <summary>Splits part of a slot's stack into a new item instance held by the cursor.</summary>
    /// <param name="sourceSlot">The slot whose stack is reduced.</param>
    /// <param name="cursor">The empty cursor that receives the split stack.</param>
    /// <param name="splitCount">How many items to take; must be lower than the slot's stack count.</param>
    /// <returns>True when the split stack is now held by the cursor.</returns>
    public static bool TrySplitSlotStackToCursor(F_GUI_Inventory_Slot sourceSlot, F_Logic_Cursor cursor, int splitCount)
    {
        F_Item sourceItem = sourceSlot != null ? sourceSlot.slotItemObj : null;
        F_PlayerInventory playerInventory = GetCursorInventory(cursor);
        if (sourceItem == null || playerInventory == null || cursor.cursorHeldItemObj != null ||
            splitCount <= 0 || splitCount >= sourceItem.itemCount)
        {
            return false;
        }

        F_Item splitItem = CreateItemInstance(sourceItem, playerInventory.transform.position, splitCount);
        if (splitItem == null)
        {
            return false;
        }

        sourceItem.itemCount -= splitCount;
        splitItem.SetInventoryStoredState(true);
        cursor.cursorHeldItemObj = splitItem;
        PlayPickupSound(splitItem);
        return true;
    }

    /// <summary>Places part of the cursor-held stack into an empty or stack-compatible slot.</summary>
    /// <param name="targetSlot">The slot that receives the items.</param>
    /// <param name="cursor">The cursor holding the source stack.</param>
    /// <param name="placeCount">How many items to place; must be lower than the held stack count.</param>
    /// <returns>True when at least one item was placed.</returns>
    public static bool TryPlacePartialCursorStack(F_GUI_Inventory_Slot targetSlot, F_Logic_Cursor cursor, int placeCount)
    {
        F_Item heldItem = cursor != null ? cursor.cursorHeldItemObj : null;
        F_PlayerInventory playerInventory = GetCursorInventory(cursor);
        if (heldItem == null || targetSlot == null || playerInventory == null ||
            placeCount <= 0 || placeCount >= heldItem.itemCount ||
            !CheckIfItemTypeMatchesSlotType(targetSlot, heldItem))
        {
            return false;
        }

        if (targetSlot.slotItemObj == null)
        {
            F_Item placedItem = CreateItemInstance(heldItem, playerInventory.transform.position, placeCount);
            if (placedItem == null)
            {
                return false;
            }

            heldItem.itemCount -= placeCount;
            placedItem.SetInventoryStoredState(true);
            targetSlot.slotItemObj = placedItem;
            return true;
        }

        if (!AreStackCompatible(heldItem, targetSlot.slotItemObj))
        {
            return false;
        }

        int transferredCount = AddToStack(targetSlot.slotItemObj, placeCount);
        heldItem.itemCount -= transferredCount;
        return transferredCount > 0;
    }

    /// <summary>Moves one item from a slot's stack onto the compatible stack held by the cursor.</summary>
    /// <param name="sourceSlot">The slot the item is taken from; emptied when its last item moves.</param>
    /// <param name="cursor">The cursor holding the stack that grows.</param>
    /// <returns>True when one item was added to the held stack.</returns>
    public static bool TryTakeOneFromSlotToCursorStack(F_GUI_Inventory_Slot sourceSlot, F_Logic_Cursor cursor)
    {
        F_Item sourceItem = sourceSlot != null ? sourceSlot.slotItemObj : null;
        F_Item heldItem = cursor != null ? cursor.cursorHeldItemObj : null;
        if (sourceItem == null || heldItem == null || !AreStackCompatible(heldItem, sourceItem) ||
            AddToStack(heldItem, cfgInventorySingleTransferCount) <= 0)
        {
            return false;
        }

        sourceItem.itemCount -= cfgInventorySingleTransferCount;
        if (sourceItem.itemCount <= 0)
        {
            sourceSlot.slotItemObj = null;
            RemoveItemFromInventory(sourceItem, GetCursorInventory(cursor));
        }

        PlayPickupSound(sourceItem);
        return true;
    }

    private static F_PlayerInventory GetCursorInventory(F_Logic_Cursor cursor)
    {
        return cursor != null && cursor.playerController != null ? cursor.playerController.playerInventory : null;
    }

    private static F_Item CreateItemInstance(
        F_Item itemTemplate,
        Vector3 spawnPosition,
        int itemCount)
    {
        GameObject itemInstance = Object.Instantiate(
            itemTemplate.gameObject,
            spawnPosition,
            itemTemplate.transform.rotation);
        F_Item createdItem = itemInstance.GetComponent<F_Item>();
        if (createdItem == null)
        {
            Object.Destroy(itemInstance);
            return null;
        }

        createdItem.itemCount = itemCount;
        createdItem.SetInventoryStoredState(false);
        return createdItem;
    }

    private static int AddToStack(F_Item destinationStack, int requestedCount)
    {
        if (destinationStack == null || requestedCount <= 0)
        {
            return 0;
        }

        int availableStackSpace = destinationStack.ItemCountMaxValue - destinationStack.itemCount;
        int transferredCount = Mathf.Min(Mathf.Max(0, availableStackSpace), requestedCount);
        destinationStack.itemCount += transferredCount;
        return transferredCount;
    }

    private static bool AreStackCompatible(F_Item firstItem, F_Item secondItem)
    {
        return firstItem != secondItem && IsSameItemDefinition(firstItem, secondItem);
    }

    private static bool IsSameItemDefinition(F_Item firstItem, F_Item secondItem)
    {
        return firstItem != null && secondItem != null &&
               firstItem.itemType == secondItem.itemType && firstItem.itemName == secondItem.itemName;
    }

    /// <summary>Returns how many of a matching item template are currently stacked across the inventory slots.</summary>
    /// <param name="playerInventory">The inventory to search.</param>
    /// <param name="itemTemplate">The item definition (e.g. an ammo type) to match by type and name.</param>
    public static int GetItemCountInInventory(F_PlayerInventory playerInventory, F_Item itemTemplate)
    {
        if (playerInventory == null || itemTemplate == null || playerInventory.invSlotInventory == null)
        {
            return 0;
        }

        int totalCount = 0;
        List<F_GUI_Inventory_Slot> inventorySlots = playerInventory.invSlotInventory;
        for (int slotIndex = 0; slotIndex < inventorySlots.Count; slotIndex++)
        {
            F_GUI_Inventory_Slot slot = inventorySlots[slotIndex];
            if (slot != null && slot.slotItemObj != null && IsSameItemDefinition(slot.slotItemObj, itemTemplate))
            {
                totalCount += slot.slotItemObj.itemCount;
            }
        }

        return totalCount;
    }

    /// <summary>Permanently removes up to the requested amount of a matching item template from the inventory, destroying emptied stacks.</summary>
    /// <param name="playerInventory">The inventory to consume from.</param>
    /// <param name="itemTemplate">The item definition (e.g. an ammo type) to match by type and name.</param>
    /// <param name="amountToConsume">The requested amount to remove.</param>
    /// <returns>The number of items actually consumed.</returns>
    public static int ConsumeItemFromInventory(F_PlayerInventory playerInventory, F_Item itemTemplate, int amountToConsume)
    {
        if (playerInventory == null || itemTemplate == null || playerInventory.invSlotInventory == null || amountToConsume <= 0)
        {
            return 0;
        }

        int remainingToConsume = amountToConsume;
        List<F_GUI_Inventory_Slot> inventorySlots = playerInventory.invSlotInventory;
        for (int slotIndex = 0; slotIndex < inventorySlots.Count && remainingToConsume > 0; slotIndex++)
        {
            F_GUI_Inventory_Slot slot = inventorySlots[slotIndex];
            F_Item stackItem = slot != null ? slot.slotItemObj : null;
            if (stackItem == null || !IsSameItemDefinition(stackItem, itemTemplate))
            {
                continue;
            }

            int consumedFromStack = Mathf.Min(remainingToConsume, stackItem.itemCount);
            stackItem.itemCount -= consumedFromStack;
            remainingToConsume -= consumedFromStack;

            if (stackItem.itemCount <= 0)
            {
                RemoveItemFromInventory(stackItem, playerInventory);
            }
        }

        return amountToConsume - remainingToConsume;
    }

    private static List<F_GUI_Inventory_Slot> GetAllSlots(F_PlayerInventory playerInventory)
    {
        List<F_GUI_Inventory_Slot> slots = new List<F_GUI_Inventory_Slot>();
        if (playerInventory == null)
        {
            return slots;
        }

        AddSlot(slots, playerInventory.invSlotClothingHead);
        AddSlot(slots, playerInventory.invSlotClothingTorso);
        AddSlot(slots, playerInventory.invSlotClothingLegs);
        AddSlot(slots, playerInventory.invSlotClothingHands);
        AddSlot(slots, playerInventory.invSlotClothingFeet);
        AddSlot(slots, playerInventory.invSlotClothingBack);
        AddSlot(slots, playerInventory.invSlotAccessory01);
        AddSlot(slots, playerInventory.invSlotAccessory02);
        AddSlot(slots, playerInventory.invSlotAccessory03);
        AddSlot(slots, playerInventory.invSlotAccessory04);
        AddSlots(slots, playerInventory.invSlotWeapons);
        AddSlots(slots, playerInventory.invSlotQuickSlots);
        AddSlots(slots, playerInventory.invSlotInventory);
        AddSlots(slots, playerInventory.invSlotContainer);

        return slots;
    }

    private static void AddSlots(List<F_GUI_Inventory_Slot> slots, List<F_GUI_Inventory_Slot> slotsToAdd)
    {
        if (slotsToAdd == null)
        {
            return;
        }

        for (int slotIndex = 0; slotIndex < slotsToAdd.Count; slotIndex++)
        {
            AddSlot(slots, slotsToAdd[slotIndex]);
        }
    }

    private static void AddSlot(List<F_GUI_Inventory_Slot> slots, F_GUI_Inventory_Slot slot)
    {
        if (slot != null && !slots.Contains(slot))
        {
            slots.Add(slot);
        }
    }

    private static void ClearItemReferences(F_Item item, F_PlayerInventory playerInventory)
    {
        if (item == null || playerInventory == null)
        {
            return;
        }

        List<F_GUI_Inventory_Slot> slots = GetAllSlots(playerInventory);
        for (int slotIndex = 0; slotIndex < slots.Count; slotIndex++)
        {
            if (slots[slotIndex].slotItemObj == item)
            {
                slots[slotIndex].slotItemObj = null;
            }
        }

        F_PlayerController playerController = playerInventory.GetComponent<F_PlayerController>();
        if (playerController != null && playerController.playerCursor != null &&
            playerController.playerCursor.cursorHeldItemObj == item)
        {
            playerController.playerCursor.cursorHeldItemObj = null;
        }
    }

    private static bool IsFinite(Vector3 position)
    {
        return !float.IsNaN(position.x) && !float.IsInfinity(position.x) &&
               !float.IsNaN(position.y) && !float.IsInfinity(position.y) &&
               !float.IsNaN(position.z) && !float.IsInfinity(position.z);
    }
}
