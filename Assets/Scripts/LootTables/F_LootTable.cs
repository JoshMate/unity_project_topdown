using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A reusable loot table asset. Defines the chance of producing anything and how the loot is selected (individual entries, item type or
/// item rarity). Manual entries each have their own durability; item type and item rarity selection share one.
/// Spawn points and containers reference loot tables and roll them to decide what to create.
/// The inspector (F_Editor_LootTable) only shows the settings used by the chosen selection type.
/// </summary>
[CreateAssetMenu(fileName = "OB_LootTable_New", menuName = "Loot/Loot Table")]
public class F_LootTable : ScriptableObject
{
    [Header("Constants Private")]
    private const float lootTableChanceMin = 0f;
    private const float lootTableChanceMax = 100f;

    [Header("Loot Table Settings")]
    // How the loot is chosen; settings belonging to the other selection types are ignored
    public enumLootSelectionType lootTableSelectionType = enumLootSelectionType.ManualSelection;
    // Percentage chance that a roll of this table produces anything
    [Range(lootTableChanceMin, lootTableChanceMax)]
    public float lootTableChance = lootTableChanceMax;

    [Header("Item Type Selection")]
    // One item of this type is picked, weighted by the rarity weights in F_Utility_Config_Loot
    public enumItemType lootTableItemType = enumItemType.Junk;

    [Header("Item Rarity Selection")]
    // One item of this rarity is picked, with every item equally likely
    public enumItemRarity lootTableItemRarity = enumItemRarity.Rarity00Junk;

    [Header("Selection Count (% Of The Picked Item's Max Count)")]
    // Lowest and highest count for items picked by type or rarity; always creates at least one. Manual entries use their own counts instead
    [Range(F_Utility_Config_Loot.cfgLootCountPercentLowest, F_Utility_Config_Loot.cfgLootCountPercentHighest)]
    public float lootTableSelectionCountMinPercent = F_Utility_Config_Loot.cfgLootCountPercentLowest;
    [Range(F_Utility_Config_Loot.cfgLootCountPercentLowest, F_Utility_Config_Loot.cfgLootCountPercentHighest)]
    public float lootTableSelectionCountMaxPercent = F_Utility_Config_Loot.cfgLootCountPercentLowest;
    // How the count is distributed between min and max
    public enumRandomCurve lootTableSelectionCountType = enumRandomCurve.Random;

    // Durability rolled for items picked by type or rarity; manual entries use their own instead
    public F_LootTable_Durability lootTableSelectionDurability = new F_LootTable_Durability();

    [Header("Manual Selection")]
    // Weighted options; one is picked when the chance succeeds
    public List<F_LootTable_Entry> lootTableEntries = new List<F_LootTable_Entry>();

    private void OnValidate()
    {
        lootTableSelectionCountMaxPercent = Mathf.Max(lootTableSelectionCountMinPercent, lootTableSelectionCountMaxPercent);
        lootTableSelectionDurability.ValidateDurability();
        foreach (F_LootTable_Entry lootEntry in lootTableEntries)
        {
            lootEntry?.ValidateLootCounts();
            lootEntry?.lootEntryDurability.ValidateDurability();
        }
    }

    /// <summary>Rolls this table's chance, then picks the loot, its count and its durability ranges using the table's selection type.</summary>
    /// <param name="lootObject">The prefab to create, or null when nothing was rolled.</param>
    /// <param name="lootCount">Items: the total item count. Anything else: the number of instances. Zero when nothing was rolled.</param>
    /// <param name="lootDurability">The ranges to roll for each created item, or null when nothing was rolled.</param>
    /// <returns>True when the roll produced something.</returns>
    public bool RollLoot(out GameObject lootObject, out int lootCount, out F_LootTable_Durability lootDurability)
    {
        lootObject = null;
        lootCount = 0;
        lootDurability = null;
        if (lootTableChance <= lootTableChanceMin || Random.value * lootTableChanceMax > lootTableChance)
        {
            return false;
        }

        if (lootTableSelectionType == enumLootSelectionType.ManualSelection)
        {
            F_LootTable_Entry lootEntry = F_Utility_Helper_Random.PickWeighted(
                lootTableEntries,
                entry => entry != null && entry.IsLootable ? entry.lootEntryWeight : 0f);
            if (lootEntry == null)
            {
                return false;
            }

            lootObject = lootEntry.lootEntryObject;
            lootCount = lootEntry.RollLootCount();
            lootDurability = lootEntry.lootEntryDurability;
            return true;
        }

        F_Item lootItem = F_Utility_Helper_Random.PickWeighted(F_Utility_Config_LevelPrefabs.GetItems(), GetRegisteredItemWeight);
        if (lootItem == null)
        {
            Debug.LogWarning($"F_LootTable: {name} found no lootable items matching its {lootTableSelectionType}.", this);
            return false;
        }

        lootObject = lootItem.gameObject;
        lootCount = F_Utility_Helper_Random.RollIntegerInRange(
            GetSelectionCount(lootItem, lootTableSelectionCountMinPercent),
            GetSelectionCount(lootItem, lootTableSelectionCountMaxPercent),
            lootTableSelectionCountType);
        lootDurability = lootTableSelectionDurability;
        return true;
    }

    // Converts a percentage of the item's max count to a whole count, never below the lowest loot count
    private static int GetSelectionCount(F_Item lootItem, float countPercent)
    {
        float countFraction = countPercent / F_Utility_Config_Loot.cfgLootCountPercentHighest;
        return Mathf.Max(F_Utility_Config_Loot.cfgLootCountLowest, Mathf.RoundToInt(lootItem.ItemCountMaxValue * countFraction));
    }

    // Items that do not match the selection weigh nothing, so they are never picked
    private float GetRegisteredItemWeight(F_Item candidateItem)
    {
        if (!candidateItem.itemIsLootable)
        {
            return 0f;
        }

        if (lootTableSelectionType == enumLootSelectionType.ItemTypeSelection)
        {
            return candidateItem.itemType == lootTableItemType ? F_Utility_Config_Loot.GetRarityWeight(candidateItem.itemRarity) : 0f;
        }

        return candidateItem.itemRarity == lootTableItemRarity ? F_Utility_Config_Loot.cfgLootEvenWeight : 0f;
    }
}
