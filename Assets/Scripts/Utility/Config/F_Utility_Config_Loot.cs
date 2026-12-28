/// <summary>Global configuration for loot tables.</summary>
public static class F_Utility_Config_Loot
{
    // ---------------------------------------------------------------------------------------------
    // Rarity weights: relative chance of each item being picked when a loot table selects by item type
    // ---------------------------------------------------------------------------------------------

    public const float cfgLootRarityWeightJunk = 60f;
    public const float cfgLootRarityWeightCommon = 100f;
    public const float cfgLootRarityWeightUncommon = 60f;
    public const float cfgLootRarityWeightRare = 30f;
    public const float cfgLootRarityWeightEpic = 10f;
    public const float cfgLootRarityWeightLegendary = 1f;

    // ---------------------------------------------------------------------------------------------
    // Item type and item rarity selection
    // ---------------------------------------------------------------------------------------------

    // Weight shared by every item when a loot table selects by rarity, so all are equally likely
    public const float cfgLootEvenWeight = 1f;
    // How many of the chosen item are created; manual entries configure their own counts instead
    public const int cfgLootSelectionItemCount = 1;

    // ---------------------------------------------------------------------------------------------
    // Durability slider limits
    // ---------------------------------------------------------------------------------------------

    public const int cfgLootDurabilityLowest = 1;
    // Lost durability can be zero, so loot can keep its full maximum
    public const int cfgLootDurabilityMaxLostLowest = 0;
    public const int cfgLootDurabilityHighest = 100;

    /// <summary>Returns the relative chance of an item of the given rarity being picked.</summary>
    /// <param name="itemRarity">The rarity to look up.</param>
    /// <returns>The configured weight, or zero (never picked) for a rarity without one.</returns>
    public static float GetRarityWeight(enumItemRarity itemRarity)
    {
        switch (itemRarity)
        {
            case enumItemRarity.Rarity00Junk:
                return cfgLootRarityWeightJunk;
            case enumItemRarity.Rarity01Common:
                return cfgLootRarityWeightCommon;
            case enumItemRarity.Rarity02Uncommon:
                return cfgLootRarityWeightUncommon;
            case enumItemRarity.Rarity03Rare:
                return cfgLootRarityWeightRare;
            case enumItemRarity.Rarity04Epic:
                return cfgLootRarityWeightEpic;
            case enumItemRarity.Rarity05Legendary:
                return cfgLootRarityWeightLegendary;
            default:
                return 0f;
        }
    }
}
