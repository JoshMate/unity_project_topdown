using UnityEngine;

/// <summary>The durability ranges rolled for each item a loot table creates; items without durability ignore them.</summary>
[System.Serializable]
public class F_LootTable_Durability
{
    [Header("Loot Durability (Ignored By Items Without Durability)")]
    // Range of durability the item has left, limited by what remains after its lost durability
    [Range(F_Utility_Config_Loot.cfgLootDurabilityLowest, F_Utility_Config_Loot.cfgLootDurabilityHighest)]
    public int lootDurabilityCurrentMin = F_Utility_Config_Loot.cfgLootDurabilityHighest;
    [Range(F_Utility_Config_Loot.cfgLootDurabilityLowest, F_Utility_Config_Loot.cfgLootDurabilityHighest)]
    public int lootDurabilityCurrentMax = F_Utility_Config_Loot.cfgLootDurabilityHighest;
    // Range of durability the item has permanently lost from its maximum
    [Range(F_Utility_Config_Loot.cfgLootDurabilityMaxLostLowest, F_Utility_Config_Loot.cfgLootDurabilityHighest)]
    public int lootDurabilityLostMin = F_Utility_Config_Loot.cfgLootDurabilityMaxLostLowest;
    [Range(F_Utility_Config_Loot.cfgLootDurabilityMaxLostLowest, F_Utility_Config_Loot.cfgLootDurabilityHighest)]
    public int lootDurabilityLostMax = F_Utility_Config_Loot.cfgLootDurabilityMaxLostLowest;

    /// <summary>Rolls durability from these ranges and applies it to a created item; items without durability are unchanged.</summary>
    /// <param name="lootItem">The created item instance, never the prefab.</param>
    public void RollItemDurability(F_Item lootItem)
    {
        int durabilityCurrent = F_Utility_Helper_Random.RollIntegerInRange(lootDurabilityCurrentMin, lootDurabilityCurrentMax, enumRandomCurve.Random);
        int durabilityMaxLost = F_Utility_Helper_Random.RollIntegerInRange(lootDurabilityLostMin, lootDurabilityLostMax, enumRandomCurve.Random);
        lootItem.SetItemDurability(durabilityCurrent, durabilityMaxLost);
    }

    /// <summary>Keeps the ranges valid after editing, so max is never below min.</summary>
    public void ValidateDurability()
    {
        // The slider cannot go this low, so the values were never set: Unity zeroes the first entry added to an empty list
        if (lootDurabilityCurrentMax < F_Utility_Config_Loot.cfgLootDurabilityLowest)
        {
            lootDurabilityCurrentMin = F_Utility_Config_Loot.cfgLootDurabilityHighest;
        }

        lootDurabilityCurrentMax = Mathf.Max(lootDurabilityCurrentMin, lootDurabilityCurrentMax);
        lootDurabilityLostMax = Mathf.Max(lootDurabilityLostMin, lootDurabilityLostMax);
    }
}
