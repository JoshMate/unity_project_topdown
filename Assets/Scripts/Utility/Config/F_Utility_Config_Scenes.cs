/// <summary>
/// Global scene name configuration used by the menu, loading and init flow,
/// plus defaults for the per-scene settings object.
/// </summary>
public static class F_Utility_Config_Scenes
{
    [UnityEngine.Header("Constants Public")]
    public const string mainMenuSceneName = "Scene_MainMenu";
    public const string loadingSceneName = "Scene_Loading";
    public const string initSceneName = "Scene_Logic_Init";
    public const string initialGameplaySceneName = "Scene_TestRoom";
    // Gameplay scene that every JSON level is loaded into
    public const string levelBaseSceneName = "Scene_Level_Base";
    // Standalone scene hosting the in-game level editor
    public const string levelEditorSceneName = "Scene_Level_Editor";

    [UnityEngine.Header("Constants Public Level Select")]
    // Hand-built Unity scenes listed in the Play menu ahead of the JSON levels
    public static readonly string[] cfgSceneSelectableSceneNames = { initialGameplaySceneName };
    // Stripped from scene names when they are shown in the Play menu
    public const string cfgSceneDisplayNamePrefix = "Scene_";

    [UnityEngine.Header("Constants Public Scene Settings")]
    public const string cfgSceneGroundSortingLayerName = "Layer_Background";
    public const int cfgSceneGroundSortingOrder = short.MinValue;
    public const float cfgSceneGroundDefaultWidth = 200f;
    public const float cfgSceneGroundDefaultHeight = 200f;
}
