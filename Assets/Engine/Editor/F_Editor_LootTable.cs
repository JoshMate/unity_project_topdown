using System;
using UnityEditor;
using UnityEngine;

/// <summary>Draws loot tables showing only the settings used by the chosen selection type.</summary>
[CustomEditor(typeof(F_LootTable))]
[CanEditMultipleObjects]
public sealed class F_Editor_LootTable : Editor
{
    [Header("Privates")]
    private static readonly string[] manualHiddenProperties =
    {
        nameof(F_LootTable.lootTableItemType), nameof(F_LootTable.lootTableItemRarity),
        nameof(F_LootTable.lootTableSelectionCountMinPercent), nameof(F_LootTable.lootTableSelectionCountMaxPercent),
        nameof(F_LootTable.lootTableSelectionCountType), nameof(F_LootTable.lootTableSelectionDurability)
    };
    private static readonly string[] itemTypeHiddenProperties = { nameof(F_LootTable.lootTableItemRarity), nameof(F_LootTable.lootTableEntries) };
    private static readonly string[] itemRarityHiddenProperties = { nameof(F_LootTable.lootTableItemType), nameof(F_LootTable.lootTableEntries) };

    /// <summary>Draws the loot table's settings, leaving out those the selection type ignores.</summary>
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        DrawPropertiesExcluding(serializedObject, GetHiddenProperties());
        serializedObject.ApplyModifiedProperties();
    }

    // Shows everything when several tables with different selection types are selected
    private string[] GetHiddenProperties()
    {
        SerializedProperty selectionTypeProperty = serializedObject.FindProperty(nameof(F_LootTable.lootTableSelectionType));
        if (selectionTypeProperty.hasMultipleDifferentValues)
        {
            return Array.Empty<string>();
        }

        switch ((enumLootSelectionType)selectionTypeProperty.intValue)
        {
            case enumLootSelectionType.ManualSelection:
                return manualHiddenProperties;
            case enumLootSelectionType.ItemTypeSelection:
                return itemTypeHiddenProperties;
            case enumLootSelectionType.ItemRaritySelection:
                return itemRarityHiddenProperties;
            default:
                return Array.Empty<string>();
        }
    }
}
