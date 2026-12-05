using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Serialisable contents of a level JSON file. Objects reference prefabs by their stable registry ID, never by name,
/// so renaming or moving prefabs does not break saved levels.
/// </summary>
[Serializable]
public class F_Logic_LevelData
{
    [Header("Level Information")]
    public int levelFormatVersion = F_Utility_Config_LevelEditor.cfgLevelFormatVersion;
    public string levelName = string.Empty;

    [Header("Level Contents")]
    public List<F_Logic_LevelObjectData> levelObjects = new List<F_Logic_LevelObjectData>();
}

/// <summary>One placed object in a level: which prefab, which grid cell and how many 90 degree turns.</summary>
[Serializable]
public class F_Logic_LevelObjectData
{
    [Header("Level Object")]
    // Registry ID of the prefab (see F_Utility_Config_LevelPrefabs)
    public string levelObjectPrefabId = string.Empty;
    public int levelObjectCellX;
    public int levelObjectCellY;
    // Quarter turns anticlockwise, 0 to cfgLevelEditorRotationStepCount - 1
    public int levelObjectRotationSteps;

    /// <summary>The grid cell this object occupies.</summary>
    public Vector2Int LevelObjectCell
    {
        get => new Vector2Int(levelObjectCellX, levelObjectCellY);
        set
        {
            levelObjectCellX = value.x;
            levelObjectCellY = value.y;
        }
    }

    /// <summary>Returns an independent copy, so stored undo states are never changed by later edits.</summary>
    public F_Logic_LevelObjectData Clone()
    {
        return (F_Logic_LevelObjectData)MemberwiseClone();
    }
}
