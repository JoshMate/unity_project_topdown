/// <summary>
/// Remembers what the player chose in the Play menu, so the loading flow knows which gameplay scene to open
/// and the level base scene knows which JSON level to build.
/// </summary>
public static class F_Logic_LevelSession
{
    [UnityEngine.Header("Privates")]
    private static string sessionSceneName = F_Utility_Config_Scenes.initialGameplaySceneName;
    private static string sessionLevelName;

    /// <summary>The gameplay scene the loading screen should open.</summary>
    public static string GameplaySceneName => sessionSceneName;

    /// <summary>The JSON level to build in the level base scene, or null when a Unity scene was chosen.</summary>
    public static string LevelName => sessionLevelName;

    /// <summary>Whether a JSON level (rather than a Unity scene) was chosen.</summary>
    public static bool IsLevelSelected => !string.IsNullOrEmpty(sessionLevelName);

    /// <summary>Chooses a hand-built Unity scene to play.</summary>
    public static void SelectScene(string sceneName)
    {
        sessionSceneName = sceneName;
        sessionLevelName = null;
    }

    /// <summary>Chooses a JSON level to play; it is built inside the level base scene.</summary>
    public static void SelectLevel(string levelName)
    {
        sessionSceneName = F_Utility_Config_Scenes.levelBaseSceneName;
        sessionLevelName = levelName;
    }
}
