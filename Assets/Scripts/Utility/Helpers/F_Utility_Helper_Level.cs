using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Shared level helpers: JSON level files, grid conversion and creating level objects for the game or the editor.</summary>
public static class F_Utility_Helper_Level
{
    [Header("Constants Private")]
    private const float levelHalf = 0.5f;
    // Components kept on level editor previews; everything else (scripts, physics, audio) is removed so nothing runs
    private static readonly Type[] levelPreviewKeptComponentTypes =
    {
        typeof(Transform), typeof(Renderer), typeof(MeshFilter), typeof(TMP_Text),
        typeof(SortingGroup), typeof(Animator), typeof(ParticleSystem)
    };

    /// <summary>Absolute path of the folder holding the level JSON files.</summary>
    public static string GetLevelFolderPath()
    {
        return Path.Combine(Application.dataPath, F_Utility_Config_LevelEditor.cfgLevelFolderName);
    }

    /// <summary>Absolute path of a level's JSON file.</summary>
    public static string GetLevelFilePath(string levelName)
    {
        return Path.Combine(GetLevelFolderPath(), levelName + F_Utility_Config_LevelEditor.cfgLevelFileExtension);
    }

    /// <summary>Trims a typed name and removes characters that are not valid in file names.</summary>
    public static string SanitiseLevelName(string rawName)
    {
        string levelName = (rawName ?? string.Empty).Trim();
        foreach (char invalidCharacter in Path.GetInvalidFileNameChars())
        {
            levelName = levelName.Replace(invalidCharacter.ToString(), string.Empty);
        }
        return levelName;
    }

    /// <summary>Whether a level file with this name exists.</summary>
    public static bool LevelExists(string levelName)
    {
        return !string.IsNullOrEmpty(levelName) && File.Exists(GetLevelFilePath(levelName));
    }

    /// <summary>Returns the names of every saved level, sorted alphabetically.</summary>
    public static List<string> GetLevelNames()
    {
        List<string> levelNames = new List<string>();
        string levelFolder = GetLevelFolderPath();
        if (!Directory.Exists(levelFolder))
        {
            return levelNames;
        }

        foreach (string levelFile in Directory.GetFiles(levelFolder, F_Utility_Config_LevelEditor.cfgLevelFileSearchPattern))
        {
            levelNames.Add(Path.GetFileNameWithoutExtension(levelFile));
        }

        levelNames.Sort(StringComparer.OrdinalIgnoreCase);
        return levelNames;
    }

    /// <summary>Writes a level to its JSON file, named after levelData.levelName, creating the folder if needed.</summary>
    /// <returns>True when the file was written.</returns>
    public static bool SaveLevel(F_Logic_LevelData levelData)
    {
        if (levelData == null || string.IsNullOrEmpty(levelData.levelName))
        {
            return false;
        }

        try
        {
            Directory.CreateDirectory(GetLevelFolderPath());
            levelData.levelFormatVersion = F_Utility_Config_LevelEditor.cfgLevelFormatVersion;
            File.WriteAllText(GetLevelFilePath(levelData.levelName), JsonUtility.ToJson(levelData, F_Utility_Config_LevelEditor.cfgLevelFilePrettyPrint));
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError($"F_Utility_Helper_Level: could not save level '{levelData.levelName}': {exception.Message}");
            return false;
        }
    }

    /// <summary>Reads a level from its JSON file.</summary>
    /// <returns>The level data, or null when the file is missing or invalid.</returns>
    public static F_Logic_LevelData LoadLevel(string levelName)
    {
        if (!LevelExists(levelName))
        {
            Debug.LogError($"F_Utility_Helper_Level: level '{levelName}' was not found at {GetLevelFilePath(levelName)}.");
            return null;
        }

        try
        {
            F_Logic_LevelData levelData = JsonUtility.FromJson<F_Logic_LevelData>(File.ReadAllText(GetLevelFilePath(levelName)));
            if (levelData != null)
            {
                levelData.levelName = levelName;
                levelData.levelObjects ??= new List<F_Logic_LevelObjectData>();
            }
            return levelData;
        }
        catch (Exception exception)
        {
            Debug.LogError($"F_Utility_Helper_Level: could not read level '{levelName}': {exception.Message}");
            return null;
        }
    }

    /// <summary>World position of a grid cell's centre.</summary>
    /// <param name="cell">The grid cell.</param>
    /// <param name="positionZ">Depth to keep (normally the prefab's own Z).</param>
    public static Vector3 CellToWorld(Vector2Int cell, float positionZ)
    {
        float cellSize = F_Utility_Config_LevelEditor.cfgLevelEditorCellSize;
        float cellOffset = F_Utility_Config_LevelEditor.cfgLevelEditorCellOffset;
        return new Vector3(cell.x * cellSize + cellOffset, cell.y * cellSize + cellOffset, positionZ);
    }

    /// <summary>World rectangle covering the outer edges of every cell in an area.</summary>
    public static Rect CellAreaToWorldRect(RectInt cellArea)
    {
        float cellSize = F_Utility_Config_LevelEditor.cfgLevelEditorCellSize;
        Vector3 minCellCentre = CellToWorld(cellArea.min, 0f);
        return new Rect(minCellCentre.x - cellSize * levelHalf, minCellCentre.y - cellSize * levelHalf, cellArea.width * cellSize, cellArea.height * cellSize);
    }

    /// <summary>The grid cell containing a world position.</summary>
    public static Vector2Int WorldToCell(Vector2 worldPosition)
    {
        float cellSize = F_Utility_Config_LevelEditor.cfgLevelEditorCellSize;
        float cellOffset = F_Utility_Config_LevelEditor.cfgLevelEditorCellOffset;
        return new Vector2Int(
            Mathf.RoundToInt((worldPosition.x - cellOffset) / cellSize),
            Mathf.RoundToInt((worldPosition.y - cellOffset) / cellSize));
    }

    /// <summary>Wraps a rotation step count into the valid range.</summary>
    public static int WrapRotationSteps(int rotationSteps)
    {
        int stepCount = F_Utility_Config_LevelEditor.cfgLevelEditorRotationStepCount;
        return ((rotationSteps % stepCount) + stepCount) % stepCount;
    }

    /// <summary>World rotation for a prefab turned by a number of grid rotation steps.</summary>
    public static Quaternion GetLevelRotation(int rotationSteps, GameObject prefab)
    {
        Quaternion stepRotation = Quaternion.Euler(0f, 0f, WrapRotationSteps(rotationSteps) * F_Utility_Config_LevelEditor.cfgLevelEditorRotationStepDegrees);
        return prefab != null ? stepRotation * prefab.transform.rotation : stepRotation;
    }

    /// <summary>Places a level object transform on its cell with its rotation.</summary>
    public static void ApplyLevelTransform(Transform objectTransform, GameObject prefab, Vector2Int cell, int rotationSteps)
    {
        float positionZ = prefab != null ? prefab.transform.position.z : 0f;
        objectTransform.SetPositionAndRotation(CellToWorld(cell, positionZ), GetLevelRotation(rotationSteps, prefab));
    }

    /// <summary>Creates a fully working copy of a level object for gameplay.</summary>
    /// <param name="objectData">The saved object.</param>
    /// <param name="parent">Parent in the gameplay scene, so the object belongs to that scene.</param>
    /// <returns>The created object, or null when its prefab is no longer registered.</returns>
    public static GameObject InstantiateLevelObject(F_Logic_LevelObjectData objectData, Transform parent)
    {
        F_Utility_Config_LevelPrefabEntry entry = F_Utility_Config_LevelPrefabs.FindEntry(objectData.levelObjectPrefabId);
        if (entry == null || entry.prefabObject == null)
        {
            Debug.LogWarning($"F_Utility_Helper_Level: no registered prefab has ID '{objectData.levelObjectPrefabId}', so it was skipped.");
            return null;
        }

        GameObject prefab = entry.prefabObject;
        float positionZ = prefab.transform.position.z;
        return UnityEngine.Object.Instantiate(prefab, CellToWorld(objectData.LevelObjectCell, positionZ),
            GetLevelRotation(objectData.levelObjectRotationSteps, prefab), parent);
    }

    /// <summary>Creates a visual-only copy of a prefab for the level editor: it looks like the real object but runs no scripts or physics.</summary>
    /// <param name="prefab">The prefab to preview.</param>
    /// <param name="cell">The grid cell to place it on.</param>
    /// <param name="rotationSteps">Quarter turns to apply.</param>
    /// <param name="stagingParent">An inactive parent, so no Awake runs before the scripts are removed.</param>
    /// <param name="parent">The final parent of the preview (may be null).</param>
    public static GameObject InstantiatePreviewObject(GameObject prefab, Vector2Int cell, int rotationSteps, Transform stagingParent, Transform parent)
    {
        GameObject previewObject = UnityEngine.Object.Instantiate(prefab, stagingParent);
        previewObject.name = prefab.name;

        foreach (IF_LevelEditorPreview previewComponent in previewObject.GetComponentsInChildren<IF_LevelEditorPreview>(true))
        {
            previewComponent.PrepareLevelEditorPreview();
        }

        StripToVisuals(previewObject);
        previewObject.transform.SetParent(parent, false);
        ApplyLevelTransform(previewObject.transform, prefab, cell, rotationSteps);
        return previewObject;
    }

    /// <summary>Multiplies the alpha of every sprite and text under a preview, used for the placement ghost.</summary>
    public static void SetPreviewAlpha(GameObject previewObject, float alpha)
    {
        foreach (SpriteRenderer spriteRenderer in previewObject.GetComponentsInChildren<SpriteRenderer>(true))
        {
            Color spriteColour = spriteRenderer.color;
            spriteColour.a *= alpha;
            spriteRenderer.color = spriteColour;
        }

        foreach (TMP_Text text in previewObject.GetComponentsInChildren<TMP_Text>(true))
        {
            text.alpha *= alpha;
        }
    }

    // Removes every non-visual component. Scripts go first, in reverse order, because they declare RequireComponent on the rest.
    private static void StripToVisuals(GameObject previewObject)
    {
        Component[] components = previewObject.GetComponentsInChildren<Component>(true);
        foreach (bool removeScripts in new[] { true, false })
        {
            for (int componentIndex = components.Length - 1; componentIndex >= 0; componentIndex--)
            {
                Component component = components[componentIndex];
                if (component == null || IsKeptPreviewComponent(component) || (component is MonoBehaviour) != removeScripts)
                {
                    continue;
                }

                UnityEngine.Object.DestroyImmediate(component);
            }
        }
    }

    private static bool IsKeptPreviewComponent(Component component)
    {
        Type componentType = component.GetType();
        foreach (Type keptType in levelPreviewKeptComponentTypes)
        {
            if (keptType.IsAssignableFrom(componentType))
            {
                return true;
            }
        }
        return false;
    }
}
