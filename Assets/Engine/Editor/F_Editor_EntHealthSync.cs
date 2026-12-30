using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Writes the health configured for each material (OB_Config_EntMaterials) into the health fields of every ent prefab under
/// the level prefab source folder. Characters are skipped, as their health is set by hand.
/// Runs automatically on editor load and whenever the config is saved or a prefab in that folder is added or changed.
/// </summary>
public class F_Editor_EntHealthSync : AssetPostprocessor
{
    [Header("Constants Private")]
    private const string syncMenuPath = "Tools/Ents/Sync Material Health";
    private const string syncPrefabFilter = "t:Prefab";
    private const string syncPrefabExtension = ".prefab";
    private const string syncPathSeparator = "/";

    [Header("Privates")]
    private static bool syncIsQueued;

    [InitializeOnLoadMethod]
    private static void SyncOnEditorLoad()
    {
        QueueSync();
    }

    private static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths)
    {
        if (importedAssets.Any(AffectsEntHealth) || movedAssets.Any(AffectsEntHealth))
        {
            QueueSync();
        }
    }

    /// <summary>Sets the health of every non-character ent prefab to its material's configured health, saving only prefabs that differ.</summary>
    [MenuItem(syncMenuPath)]
    public static void SyncPrefabHealth()
    {
        syncIsQueued = false;
        // Base prefabs go first, so variants that share the base's health do not gain an override
        List<string> prefabPaths = AssetDatabase.FindAssets(syncPrefabFilter, new[] { F_Utility_Config_LevelEditor.cfgLevelPrefabsSourceFolder })
            .Select(AssetDatabase.GUIDToAssetPath)
            .OrderBy(IsVariant)
            .ToList();
        int updatedCount = prefabPaths.Count(TrySyncPrefab);
        if (updatedCount > 0)
        {
            Debug.Log($"F_Editor_EntHealthSync: updated the health of {updatedCount} ent prefabs from their material config.");
        }
    }

    // Defers the sync until imports finish, collapsing many changes into one pass
    private static void QueueSync()
    {
        if (syncIsQueued)
        {
            return;
        }

        syncIsQueued = true;
        EditorApplication.delayCall += SyncPrefabHealth;
    }

    private static bool AffectsEntHealth(string assetPath)
    {
        bool isSourcePrefab = assetPath.EndsWith(syncPrefabExtension, StringComparison.OrdinalIgnoreCase) &&
            assetPath.StartsWith(F_Utility_Config_LevelEditor.cfgLevelPrefabsSourceFolder + syncPathSeparator, StringComparison.Ordinal);
        return isSourcePrefab || AssetDatabase.GetMainAssetTypeAtPath(assetPath) == typeof(F_Utility_Config_EntMaterials);
    }

    private static bool IsVariant(string prefabPath)
    {
        return PrefabUtility.GetPrefabAssetType(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath)) == PrefabAssetType.Variant;
    }

    // Returns true when the prefab's health differed from its material's and was saved
    private static bool TrySyncPrefab(string prefabPath)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null || !prefab.TryGetComponent(out F_Ent ent) || ent is F_Character)
        {
            return false;
        }

        F_Ent_MaterialSettings settings = F_Utility_Config_EntMaterials.GetSettings(ent.entFeatureMaterial);
        if (settings == null)
        {
            return false;
        }

        SerializedObject serializedEnt = new SerializedObject(ent);
        serializedEnt.FindProperty(nameof(F_Ent.entStatHealth)).floatValue = settings.materialHealthMax;
        serializedEnt.FindProperty(nameof(F_Ent.entStatHealthMax)).floatValue = settings.materialHealthMax;
        if (!serializedEnt.ApplyModifiedPropertiesWithoutUndo())
        {
            return false;
        }

        PrefabUtility.SavePrefabAsset(prefab);
        return true;
    }
}
