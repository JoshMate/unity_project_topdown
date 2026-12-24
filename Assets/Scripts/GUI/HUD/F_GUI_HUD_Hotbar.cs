using System.Collections.Generic;
using UnityEngine;

/// <summary>Bottom-centre HUD hotbar that shows display-only mirrors of the player's weapon slots and quick slots.</summary>
/// <remarks>Each mirror is a clone of its source inventory slot, so it shows exactly the same art, item, count,
/// durability and key hint. Mirrors ignore the pointer entirely. The hotbar rebuilds itself automatically whenever
/// the player's weapon or quick slot lists change, so new slots need no manual wiring.</remarks>
public class F_GUI_HUD_Hotbar : MonoBehaviour
{
    [Header("Constants Private")]
    private const float hotbarScreenEdgePadding = F_Utility_Config_Gui.cfgGuiSpacingScreenEdge;
    private const float hotbarSlotSize = F_Utility_Config_Gui.cfgGuiSlotSize;
    private const float hotbarSlotSpacing = F_Utility_Config_Gui.cfgGuiSlotSpacing;
    private const float hotbarGroupSpacing = F_Utility_Config_Gui.cfgGuiSlotGroupSpacing;
    private const string hotbarMirrorNamePrefix = "HUD_Hotbar_";

    [Header("Object Refs")]
    public F_PlayerInventory playerInventory;

    [Header("Privates")]
    private readonly List<F_GUI_Inventory_Slot> hotbarBuiltSourceSlots = new List<F_GUI_Inventory_Slot>();
    private readonly List<F_GUI_Inventory_Slot> hotbarMirrorSlots = new List<F_GUI_Inventory_Slot>();
    private RectTransform hotbarRect;

    private void Awake()
    {
        hotbarRect = GetComponent<RectTransform>();
        hotbarRect.anchorMin = new Vector2(0.5f, 0f);
        hotbarRect.anchorMax = new Vector2(0.5f, 0f);
        hotbarRect.pivot = new Vector2(0.5f, 0f);
        hotbarRect.anchoredPosition = new Vector2(0f, hotbarScreenEdgePadding);
    }

    private void Update()
    {
        if (playerInventory == null)
        {
            playerInventory = FindFirstObjectByType<F_PlayerInventory>();
        }

        if (HaveSourceSlotsChanged())
        {
            RebuildHotbar();
        }
    }

    // Slot groups shown left to right, separated by the group spacing
    private List<F_GUI_Inventory_Slot>[] GetSourceSlotGroups()
    {
        return playerInventory == null
            ? new List<F_GUI_Inventory_Slot>[0]
            : new[] { playerInventory.invSlotWeapons, playerInventory.invSlotQuickSlots };
    }

    private bool HaveSourceSlotsChanged()
    {
        int builtIndex = 0;
        if (playerInventory != null)
        {
            if (!MatchesBuiltSlots(playerInventory.invSlotWeapons, ref builtIndex) ||
                !MatchesBuiltSlots(playerInventory.invSlotQuickSlots, ref builtIndex))
            {
                return true;
            }
        }

        return builtIndex != hotbarBuiltSourceSlots.Count;
    }

    private bool MatchesBuiltSlots(List<F_GUI_Inventory_Slot> sourceSlots, ref int builtIndex)
    {
        if (sourceSlots == null)
        {
            return true;
        }

        for (int slotIndex = 0; slotIndex < sourceSlots.Count; slotIndex++)
        {
            if (sourceSlots[slotIndex] == null)
            {
                continue;
            }

            if (builtIndex >= hotbarBuiltSourceSlots.Count || hotbarBuiltSourceSlots[builtIndex] != sourceSlots[slotIndex])
            {
                return false;
            }

            builtIndex++;
        }

        return true;
    }

    private void RebuildHotbar()
    {
        for (int mirrorIndex = 0; mirrorIndex < hotbarMirrorSlots.Count; mirrorIndex++)
        {
            if (hotbarMirrorSlots[mirrorIndex] != null)
            {
                Destroy(hotbarMirrorSlots[mirrorIndex].gameObject);
            }
        }

        hotbarMirrorSlots.Clear();
        hotbarBuiltSourceSlots.Clear();

        float nextSlotX = 0f;
        bool hasPlacedGroup = false;
        foreach (List<F_GUI_Inventory_Slot> sourceSlots in GetSourceSlotGroups())
        {
            if (sourceSlots == null)
            {
                continue;
            }

            bool isFirstSlotInGroup = true;
            for (int slotIndex = 0; slotIndex < sourceSlots.Count; slotIndex++)
            {
                F_GUI_Inventory_Slot sourceSlot = sourceSlots[slotIndex];
                if (sourceSlot == null)
                {
                    continue;
                }

                if (isFirstSlotInGroup)
                {
                    nextSlotX += hasPlacedGroup ? hotbarGroupSpacing : 0f;
                    hasPlacedGroup = true;
                    isFirstSlotInGroup = false;
                }
                else
                {
                    nextSlotX += hotbarSlotSpacing;
                }

                CreateMirrorSlot(sourceSlot, nextSlotX);
                nextSlotX += hotbarSlotSize;
            }
        }

        hotbarRect.sizeDelta = new Vector2(nextSlotX, hotbarSlotSize);
    }

    private void CreateMirrorSlot(F_GUI_Inventory_Slot sourceSlot, float slotPositionX)
    {
        F_GUI_Inventory_Slot mirrorSlot = Instantiate(sourceSlot, hotbarRect);
        mirrorSlot.name = hotbarMirrorNamePrefix + sourceSlot.name;
        mirrorSlot.gameObject.SetActive(true);

        RectTransform mirrorRect = mirrorSlot.GetComponent<RectTransform>();
        mirrorRect.anchorMin = Vector2.zero;
        mirrorRect.anchorMax = Vector2.zero;
        mirrorRect.pivot = Vector2.zero;
        mirrorRect.localScale = Vector3.one;
        mirrorRect.sizeDelta = new Vector2(hotbarSlotSize, hotbarSlotSize);
        mirrorRect.anchoredPosition = new Vector2(slotPositionX, 0f);

        mirrorSlot.ConfigureAsMirror(sourceSlot);
        hotbarMirrorSlots.Add(mirrorSlot);
        hotbarBuiltSourceSlots.Add(sourceSlot);
    }
}
