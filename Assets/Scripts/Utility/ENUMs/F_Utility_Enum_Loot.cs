/// <summary>How a loot table decides which loot it can produce.</summary>
public enum enumLootSelectionType
{
    // Picks from the table's individually configured entries
    ManualSelection,
    // Picks from every item of one item type, weighted by each item's rarity
    ItemTypeSelection,
    // Picks evenly from every item of one rarity
    ItemRaritySelection
}
