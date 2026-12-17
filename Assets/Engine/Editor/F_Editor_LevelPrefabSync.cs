using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Keeps the level prefab registry (OB_Config_LevelPrefabs) in step with the prefabs under the registry source folder.
/// Runs automatically whenever anything in that folder is added, changed, moved or deleted, and on editor load.
/// Each entry's ID is the prefab's asset GUID, so renaming or moving a prefab never breaks saved levels.
/// </summary>
public class F_Editor_LevelPrefabSync : AssetPostprocessor
{
    [Header("Constants Private")]
    private const string syncMenuPath = "Tools/Level Editor/Sync Prefab Registry";
    private const string syncPrefabFilter = "t:Prefab";
    private const char syncPathSeparator = '/';
    private const string syncDisplaySeparator = " ";

    [Header("Privates")]
    private static bool syncIsQueued;

    [InitializeOnLoadMethod]
    private static void SyncOnEditorLoad()
    {
        QueueSync();
    }

    private static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths)
    {
        if (TouchesSourceFolder(importedAssets) || TouchesSourceFolder(deletedAssets) ||
            TouchesSourceFolder(movedAssets) || TouchesSourceFolder(movedFromAssetPaths))
        {
            QueueSync();
        }
    }

    /// <summary>Rebuilds the registry from the prefabs in the source folder, creating the asset if needed.</summary>
    [MenuItem(syncMenuPath)]
    public static void SyncRegistry()
    {
        syncIsQueued = false;
        F_Utility_Config_LevelPrefabs registry = LoadOrCreateRegistry();
        List<F_Utility_Config_LevelPrefabEntry> entries = BuildEntries();
        if (AreEntriesEqual(registry.cfgLevelPrefabEntries, entries))
        {
            return;
        }

        registry.SetEntries(entries);
        EditorUtility.SetDirty(registry);
        AssetDatabase.SaveAssetIfDirty(registry);
        Debug.Log($"F_Editor_LevelPrefabSync: level prefab registry updated with {entries.Count} prefabs.");
    }

    // Defers the sync until imports finish, collapsing many changes into one rebuild
    private static void QueueSync()
    {
        if (syncIsQueued)
        {
            return;
        }

        syncIsQueued = true;
        EditorApplication.delayCall += SyncRegistry;
    }

    private static bool TouchesSourceFolder(string[] assetPaths)
    {
        foreach (string assetPath in assetPaths)
        {
            if (assetPath.StartsWith(F_Utility_Config_LevelEditor.cfgLevelPrefabsSourceFolder + syncPathSeparator, StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    private static F_Utility_Config_LevelPrefabs LoadOrCreateRegistry()
    {
        string registryPath = F_Utility_Config_LevelEditor.cfgLevelPrefabsRegistryAssetPath;
        F_Utility_Config_LevelPrefabs registry = AssetDatabase.LoadAssetAtPath<F_Utility_Config_LevelPrefabs>(registryPath);
        if (registry != null)
        {
            return registry;
        }

        registry = ScriptableObject.CreateInstance<F_Utility_Config_LevelPrefabs>();
        AssetDatabase.CreateAsset(registry, registryPath);
        return registry;
    }

    private static List<F_Utility_Config_LevelPrefabEntry> BuildEntries()
    {
        List<F_Utility_Config_LevelPrefabEntry> entries = new List<F_Utility_Config_LevelPrefabEntry>();
        string sourceFolder = F_Utility_Config_LevelEditor.cfgLevelPrefabsSourceFolder;
        if (!AssetDatabase.IsValidFolder(sourceFolder))
        {
            Debug.LogWarning($"F_Editor_LevelPrefabSync: source folder {sourceFolder} does not exist.");
            return entries;
        }

        foreach (string prefabGuid in AssetDatabase.FindAssets(syncPrefabFilter, new[] { sourceFolder }))
        {
            string prefabPath = AssetDatabase.GUIDToAssetPath(prefabGuid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null || IsExcluded(prefab.name))
            {
                continue;
            }

            F_World prefabWorld = prefab.GetComponent<F_World>();
            F_Point prefabPoint = prefab.GetComponent<F_Point>();
            entries.Add(new F_Utility_Config_LevelPrefabEntry
            {
                prefabId = prefabGuid,
                prefabObject = prefab,
                prefabCategoryPath = GetCategoryPath(prefabPath, sourceFolder),
                prefabIconSprite = GetIconSprite(prefab),
                prefabIconLabel = prefabPoint != null ? prefabPoint.pointName : string.Empty,
                prefabIsWorld = prefabWorld != null,
                prefabWorldShape = prefabWorld != null ? prefabWorld.worldShape : default,
                prefabWorldMaterial = prefabWorld != null ? prefabWorld.entFeatureMaterial : default,
                prefabIsPoint = prefabPoint != null
            });
        }

        AssignDisplayNames(entries);
        entries.Sort((firstEntry, secondEntry) =>
        {
            int categoryComparison = string.Compare(firstEntry.prefabCategoryPath, secondEntry.prefabCategoryPath, StringComparison.OrdinalIgnoreCase);
            return categoryComparison != 0
                ? categoryComparison
                : string.Compare(firstEntry.prefabDisplayName, secondEntry.prefabDisplayName, StringComparison.OrdinalIgnoreCase);
        });
        return entries;
    }

    private static bool IsExcluded(string prefabName)
    {
        foreach (string excludedSuffix in F_Utility_Config_LevelEditor.cfgLevelPrefabsExcludedNameSuffixes)
        {
            if (prefabName.EndsWith(excludedSuffix, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    // Drops the leading name words shared by every prefab in the same category, then spaces out PascalCase words:
    // in Items/Ammo "OB_Item_Ammo_Pistol" becomes "Pistol"; in Points/ItemSpawns "OB_Spawn_Item_TestRandomAmmo" becomes "Test Random Ammo"
    private static void AssignDisplayNames(List<F_Utility_Config_LevelPrefabEntry> entries)
    {
        foreach (IGrouping<string, F_Utility_Config_LevelPrefabEntry> category in entries.GroupBy(entry => entry.prefabCategoryPath))
        {
            List<string[]> categoryNameWords = category
                .Select(entry => entry.prefabObject.name.Split(F_Utility_Config_LevelEditor.cfgLevelPrefabsNameWordSeparator, StringSplitOptions.RemoveEmptyEntries))
                .ToList();
            int sharedWordCount = GetSharedLeadingWordCount(categoryNameWords);

            int entryIndex = 0;
            foreach (F_Utility_Config_LevelPrefabEntry entry in category)
            {
                string[] nameWords = categoryNameWords[entryIndex++];
                int skippedWordCount = Mathf.Clamp(sharedWordCount, 0, nameWords.Length - F_Utility_Config_LevelEditor.cfgLevelPrefabsDisplayNameMinWords);
                entry.prefabDisplayName = string.Join(syncDisplaySeparator, nameWords.Skip(skippedWordCount).Select(F_Utility_Helper_Gui.FormatDisplayName));
            }
        }
    }

    private static int GetSharedLeadingWordCount(List<string[]> nameWordLists)
    {
        int sharedWordCount = nameWordLists.Min(nameWords => nameWords.Length);
        foreach (string[] nameWords in nameWordLists)
        {
            for (int wordIndex = 0; wordIndex < sharedWordCount; wordIndex++)
            {
                if (!string.Equals(nameWords[wordIndex], nameWordLists[0][wordIndex], StringComparison.OrdinalIgnoreCase))
                {
                    sharedWordCount = wordIndex;
                    break;
                }
            }
        }
        return sharedWordCount;
    }

    // "Assets/Objects/External/Items/Ammo/OB_Item_Ammo_Pistol.prefab" becomes "Items/Ammo"
    private static string GetCategoryPath(string prefabPath, string sourceFolder)
    {
        string folderPath = Path.GetDirectoryName(prefabPath)?.Replace('\\', syncPathSeparator) ?? string.Empty;
        return folderPath.Length > sourceFolder.Length ? folderPath.Substring(sourceFolder.Length + 1) : string.Empty;
    }

    // Uses the first enabled sprite in the prefab, falling back to any sprite
    private static Sprite GetIconSprite(GameObject prefab)
    {
        Sprite fallbackSprite = null;
        foreach (SpriteRenderer spriteRenderer in prefab.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (spriteRenderer.sprite == null)
            {
                continue;
            }

            if (spriteRenderer.enabled && spriteRenderer.gameObject.activeSelf)
            {
                return spriteRenderer.sprite;
            }

            fallbackSprite ??= spriteRenderer.sprite;
        }
        return fallbackSprite;
    }

    private static bool AreEntriesEqual(List<F_Utility_Config_LevelPrefabEntry> currentEntries, List<F_Utility_Config_LevelPrefabEntry> newEntries)
    {
        if (currentEntries == null || currentEntries.Count != newEntries.Count)
        {
            return false;
        }

        for (int entryIndex = 0; entryIndex < newEntries.Count; entryIndex++)
        {
            F_Utility_Config_LevelPrefabEntry currentEntry = currentEntries[entryIndex];
            F_Utility_Config_LevelPrefabEntry newEntry = newEntries[entryIndex];
            if (currentEntry == null || currentEntry.prefabId != newEntry.prefabId || currentEntry.prefabObject != newEntry.prefabObject ||
                currentEntry.prefabDisplayName != newEntry.prefabDisplayName || currentEntry.prefabCategoryPath != newEntry.prefabCategoryPath ||
                currentEntry.prefabIconSprite != newEntry.prefabIconSprite || currentEntry.prefabIconLabel != newEntry.prefabIconLabel ||
                currentEntry.prefabIsWorld != newEntry.prefabIsWorld || currentEntry.prefabIsPoint != newEntry.prefabIsPoint ||
                currentEntry.prefabWorldShape != newEntry.prefabWorldShape || currentEntry.prefabWorldMaterial != newEntry.prefabWorldMaterial)
            {
                return false;
            }
        }
        return true;
    }
}
