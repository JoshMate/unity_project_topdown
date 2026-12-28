using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One placeable prefab in the level prefab registry. The ID is the prefab's asset GUID, so it never changes
/// when the prefab is renamed or moved, and saved levels keep working.
/// </summary>
[Serializable]
public class F_Utility_Config_LevelPrefabEntry
{
    [Header("Identity")]
    // Stable unique ID written into level JSON files (the prefab's asset GUID)
    public string prefabId;
    public GameObject prefabObject;

    [Header("Display")]
    public string prefabDisplayName;
    // Folder path relative to the registry source folder, used to group the picker
    public string prefabCategoryPath;
    public Sprite prefabIconSprite;
    // Text drawn over the icon, matching the label the prefab shows in the world (e.g. a point's name); empty for none
    public string prefabIconLabel;

    [Header("World")]
    // World objects are picked by shape and material instead of individually
    public bool prefabIsWorld;
    public enumWorldShape prefabWorldShape;
    public enumMaterialType prefabWorldMaterial;

    [Header("Points")]
    // Prefabs with an F_Point component are listed under the Points picker tab
    public bool prefabIsPoint;

    /// <summary>The picker tab this entry is listed under: world shapes, points, or everything else.</summary>
    public enumLevelEditorPickerTab GetPickerTab()
    {
        if (prefabIsWorld)
        {
            return enumLevelEditorPickerTab.World;
        }
        return prefabIsPoint ? enumLevelEditorPickerTab.Points : enumLevelEditorPickerTab.Stuff;
    }

    /// <summary>Whether this is a world object on the given cell layer (e.g. a wall that bounds structures).</summary>
    public bool IsWorldLayer(enumWorldShapeLayer worldLayer)
    {
        return prefabIsWorld && F_Utility_Config_WorldShapes.GetShapeLayer(prefabWorldShape) == worldLayer;
    }

    /// <summary>
    /// Whether two entries are the same type, which may never share a cell: world objects on the same shape layer
    /// (any wall with any wall), or other prefabs from the same picker folder (any NPC with any NPC).
    /// </summary>
    public bool IsSamePlacementGroup(F_Utility_Config_LevelPrefabEntry otherEntry)
    {
        if (otherEntry == null)
        {
            return false;
        }

        if (prefabIsWorld || otherEntry.prefabIsWorld)
        {
            return prefabIsWorld && otherEntry.prefabIsWorld &&
                   F_Utility_Config_WorldShapes.GetShapeLayer(prefabWorldShape) == F_Utility_Config_WorldShapes.GetShapeLayer(otherEntry.prefabWorldShape);
        }

        return string.Equals(prefabCategoryPath, otherEntry.prefabCategoryPath, StringComparison.OrdinalIgnoreCase);
    }
}

/// <summary>
/// Registry of every prefab the level editor can place, stored in a Resources folder so it is available in any scene
/// and in builds. It is rebuilt automatically by F_Editor_LevelPrefabSync whenever the source folder changes.
/// </summary>
[CreateAssetMenu(fileName = "OB_Config_LevelPrefabs", menuName = "Config/Level Prefabs")]
public class F_Utility_Config_LevelPrefabs : ScriptableObject
{
    [Header("Constants Private")]
    private const string cfgLevelPrefabsResourcePath = "OB_Config_LevelPrefabs";

    [Header("Level Prefab Config")]
    // Generated; edit the prefabs in the source folder rather than this list
    public List<F_Utility_Config_LevelPrefabEntry> cfgLevelPrefabEntries = new List<F_Utility_Config_LevelPrefabEntry>();

    [Header("Privates")]
    private static F_Utility_Config_LevelPrefabs instance;
    private Dictionary<string, F_Utility_Config_LevelPrefabEntry> levelPrefabLookup;
    // Not serialised, as Unity would otherwise restore the null cache as an empty list after a script reload
    [NonSerialized]
    private List<F_Item> levelPrefabItems;

    private void OnValidate()
    {
        ClearCaches();
    }

    /// <summary>Loads (and caches) the registry asset from Resources.</summary>
    /// <returns>The registry asset, or null if it does not exist.</returns>
    public static F_Utility_Config_LevelPrefabs Get()
    {
        if (instance == null)
        {
            instance = Resources.Load<F_Utility_Config_LevelPrefabs>(cfgLevelPrefabsResourcePath);
        }
        return instance;
    }

    /// <summary>Returns every registered entry.</summary>
    public static IReadOnlyList<F_Utility_Config_LevelPrefabEntry> GetEntries()
    {
        F_Utility_Config_LevelPrefabs config = Get();
        return config != null ? config.cfgLevelPrefabEntries : (IReadOnlyList<F_Utility_Config_LevelPrefabEntry>)Array.Empty<F_Utility_Config_LevelPrefabEntry>();
    }

    /// <summary>Returns every registered item prefab, so new items are included automatically.</summary>
    public static IReadOnlyList<F_Item> GetItems()
    {
        F_Utility_Config_LevelPrefabs config = Get();
        if (config == null)
        {
            return Array.Empty<F_Item>();
        }

        if (config.levelPrefabItems == null)
        {
            config.levelPrefabItems = new List<F_Item>();
            foreach (F_Utility_Config_LevelPrefabEntry entry in config.cfgLevelPrefabEntries)
            {
                if (entry != null && entry.prefabObject != null && entry.prefabObject.TryGetComponent(out F_Item prefabItem))
                {
                    config.levelPrefabItems.Add(prefabItem);
                }
            }
        }

        return config.levelPrefabItems;
    }

    /// <summary>Finds an entry by its stable ID.</summary>
    /// <param name="prefabId">The ID stored in a level file.</param>
    /// <returns>The matching entry, or null when the prefab no longer exists.</returns>
    public static F_Utility_Config_LevelPrefabEntry FindEntry(string prefabId)
    {
        F_Utility_Config_LevelPrefabs config = Get();
        if (config == null || string.IsNullOrEmpty(prefabId))
        {
            return null;
        }

        if (config.levelPrefabLookup == null)
        {
            config.RebuildLookup();
        }

        config.levelPrefabLookup.TryGetValue(prefabId, out F_Utility_Config_LevelPrefabEntry entry);
        return entry;
    }

    /// <summary>Finds the world prefab with a given shape and material.</summary>
    /// <returns>The matching entry, or null when no such combination exists.</returns>
    public static F_Utility_Config_LevelPrefabEntry FindWorldEntry(enumWorldShape worldShape, enumMaterialType worldMaterial)
    {
        F_Utility_Config_LevelPrefabs config = Get();
        return config == null
            ? null
            : config.cfgLevelPrefabEntries.Find(entry => entry != null && entry.prefabIsWorld &&
                                                          entry.prefabWorldShape == worldShape &&
                                                          entry.prefabWorldMaterial == worldMaterial);
    }

    /// <summary>Replaces every entry; used by the editor sync.</summary>
    public void SetEntries(List<F_Utility_Config_LevelPrefabEntry> entries)
    {
        cfgLevelPrefabEntries = entries;
        ClearCaches();
    }

    private void ClearCaches()
    {
        levelPrefabLookup = null;
        levelPrefabItems = null;
    }

    private void RebuildLookup()
    {
        levelPrefabLookup = new Dictionary<string, F_Utility_Config_LevelPrefabEntry>();
        foreach (F_Utility_Config_LevelPrefabEntry entry in cfgLevelPrefabEntries)
        {
            if (entry != null && !string.IsNullOrEmpty(entry.prefabId))
            {
                levelPrefabLookup[entry.prefabId] = entry;
            }
        }
    }
}
