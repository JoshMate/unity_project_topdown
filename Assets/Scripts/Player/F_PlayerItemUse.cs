using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Runs the timed use of usable inventory items (such as consumables) for the player. While an item is being used the
/// player's hands are busy; cancelling (or the item leaving the inventory) stops the use without applying its effects
/// or consuming it. Created automatically on the player by <see cref="F_PlayerController.PlayerItemUse"/>.
/// </summary>
public class F_PlayerItemUse : MonoBehaviour
{
    [Header("Constants Private")]
    private const int itemUseConsumeCount = 1;
    private const int itemUseEmptyStackCount = 0;
    private const float itemUseProgressComplete = 1f;

    [Header("Privates")]
    private F_PlayerStats playerStats;
    private F_PlayerInventory playerInventory;
    private F_PlayerController playerController;
    private F_Item itemUseActiveItem;
    private float itemUseStartTime;
    private float itemUseEndTime;

    /// <summary>Whether an item is currently being used, keeping the player's hands busy.</summary>
    public bool IsUsingItem => itemUseActiveItem != null;

    /// <summary>The item currently being used, or null.</summary>
    public F_Item ActiveItem => itemUseActiveItem;

    /// <summary>Progress from 0 to 1 of the current item use, or 0 when no item is being used.</summary>
    public float UseProgress
    {
        get
        {
            if (!IsUsingItem)
            {
                return 0f;
            }

            float useDuration = itemUseEndTime - itemUseStartTime;
            return useDuration <= 0f ? itemUseProgressComplete : Mathf.Clamp01((Time.time - itemUseStartTime) / useDuration);
        }
    }

    private void Awake()
    {
        playerStats = GetComponent<F_PlayerStats>();
        playerInventory = GetComponent<F_PlayerInventory>();
        playerController = GetComponent<F_PlayerController>();
    }

    private void Update()
    {
        if (!IsUsingItem)
        {
            return;
        }

        if (!CanUseItem(itemUseActiveItem))
        {
            CancelItemUse();
            return;
        }

        if (Time.time >= itemUseEndTime)
        {
            CompleteItemUse();
        }
    }

    /// <summary>Starts using an item from the player's inventory, cancelling any use already in progress.</summary>
    /// <param name="item">The usable item to start using.</param>
    /// <returns>True when the use started.</returns>
    public bool TryStartItemUse(F_Item item)
    {
        CancelItemUse();
        if (item == null || !item.IsUsable || !CanUseItem(item) || IsHeldFirearmReloading())
        {
            return false;
        }

        itemUseActiveItem = item;
        itemUseStartTime = Time.time;
        itemUseEndTime = itemUseStartTime + item.ItemUseDelay;
        item.OnItemUseStarted(playerStats);
        return true;
    }

    /// <summary>Stops the current item use without applying its effects or consuming the item.</summary>
    public void CancelItemUse()
    {
        itemUseActiveItem = null;
    }

    // Applies the item's effects and removes one from its stack, destroying the stack once empty
    private void CompleteItemUse()
    {
        F_Item usedItem = itemUseActiveItem;
        itemUseActiveItem = null;
        if (!usedItem.ApplyUseEffects(playerStats))
        {
            return;
        }

        usedItem.itemCount -= itemUseConsumeCount;
        if (usedItem.itemCount <= itemUseEmptyStackCount)
        {
            F_Utility_Helper_Inventory.RemoveItemFromInventory(usedItem, playerInventory);
        }
    }

    // The item must stay stored in the player's own slots (not on the cursor or in an open container) for the whole use
    private bool CanUseItem(F_Item item)
    {
        return item != null &&
               item.IsInInventorySlot &&
               item.itemCount > itemUseEmptyStackCount &&
               playerStats != null &&
               !playerStats.IsDead &&
               !IsHeldOnCursor(item) &&
               !IsInOpenContainer(item);
    }

    private bool IsHeldOnCursor(F_Item item)
    {
        return playerController != null &&
               playerController.playerCursor != null &&
               playerController.playerCursor.cursorHeldItemObj == item;
    }

    private bool IsInOpenContainer(F_Item item)
    {
        List<F_GUI_Inventory_Slot> containerSlots = playerInventory != null ? playerInventory.invSlotContainer : null;
        if (containerSlots == null)
        {
            return false;
        }

        for (int slotIndex = 0; slotIndex < containerSlots.Count; slotIndex++)
        {
            if (containerSlots[slotIndex] != null && containerSlots[slotIndex].slotItemObj == item)
            {
                return true;
            }
        }

        return false;
    }

    // The player's hands are already busy while reloading a firearm
    private bool IsHeldFirearmReloading()
    {
        F_Item_Weapon_Firearm heldFirearm = playerController != null && playerController.playerHeldWeapon != null
            ? playerController.playerHeldWeapon.SelectedWeaponItem as F_Item_Weapon_Firearm
            : null;
        return heldFirearm != null && heldFirearm.IsReloading;
    }
}
