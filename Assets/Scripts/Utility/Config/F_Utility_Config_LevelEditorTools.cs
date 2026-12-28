using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Icon and tooltip description for one level editor tool button.</summary>
[Serializable]
public class F_Utility_Config_LevelEditorToolEntry
{
    [Header("Tool")]
    public enumLevelEditorTool toolType;
    public Sprite toolIcon;
    // Shown under the tool's name when its button is hovered
    [TextArea]
    public string toolDescription;
}

/// <summary>
/// Level editor tool button icons and descriptions, stored in a Resources folder so they are available in any scene and in builds.
/// One entry is kept per enumLevelEditorTool value; a tool without an icon shows its name instead.
/// </summary>
[CreateAssetMenu(fileName = "OB_Config_LevelEditorTools", menuName = "Config/Level Editor Tools")]
public class F_Utility_Config_LevelEditorTools : ScriptableObject
{
    [Header("Constants Private")]
    private const string cfgLevelEditorToolsResourcePath = "OB_Config_LevelEditorTools";

    [Header("Level Editor Tool Config")]
    public List<F_Utility_Config_LevelEditorToolEntry> cfgLevelEditorToolEntries = new List<F_Utility_Config_LevelEditorToolEntry>();

    [Header("Privates")]
    private static F_Utility_Config_LevelEditorTools instance;

    private void Reset()
    {
        EnsureToolEntries();
    }

    private void OnValidate()
    {
        EnsureToolEntries();
    }

    // Keeps one entry per tool in the list, adding missing ones with no icon
    private void EnsureToolEntries()
    {
        foreach (enumLevelEditorTool tool in Enum.GetValues(typeof(enumLevelEditorTool)))
        {
            if (!cfgLevelEditorToolEntries.Exists(entry => entry != null && entry.toolType == tool))
            {
                cfgLevelEditorToolEntries.Add(new F_Utility_Config_LevelEditorToolEntry { toolType = tool });
            }
        }
    }

    /// <summary>Loads (and caches) the config asset from Resources.</summary>
    /// <returns>The config asset, or null if it does not exist.</returns>
    public static F_Utility_Config_LevelEditorTools Get()
    {
        if (instance == null)
        {
            instance = Resources.Load<F_Utility_Config_LevelEditorTools>(cfgLevelEditorToolsResourcePath);
        }
        return instance;
    }

    /// <summary>The icon configured for a tool.</summary>
    /// <returns>The icon sprite, or null when the asset or icon is missing.</returns>
    public static Sprite GetIcon(enumLevelEditorTool tool)
    {
        return FindEntry(tool)?.toolIcon;
    }

    /// <summary>The tooltip description configured for a tool.</summary>
    /// <returns>The description, or empty when the asset or entry is missing.</returns>
    public static string GetDescription(enumLevelEditorTool tool)
    {
        return FindEntry(tool)?.toolDescription ?? string.Empty;
    }

    private static F_Utility_Config_LevelEditorToolEntry FindEntry(enumLevelEditorTool tool)
    {
        F_Utility_Config_LevelEditorTools config = Get();
        return config == null ? null : config.cfgLevelEditorToolEntries.Find(entry => entry != null && entry.toolType == tool);
    }
}
