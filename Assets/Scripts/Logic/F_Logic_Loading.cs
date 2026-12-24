using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Loading screen controller. Loads the persistent init scene, then the gameplay scene, then removes the temporary scenes.
/// </summary>
public class F_Logic_Loading : MonoBehaviour
{
    [Header("Object Refs")]
    public F_GUI_Bar loadingBar;

    [Header("Constants Private")]
    private const float initSceneProgressShare = 0.5f;
    private const float asyncLoadReadyProgress = 0.9f;

    private IEnumerator Start()
    {
        SetProgress(0f);

        // Init scene holds the game manager and persistent objects, which mark themselves DontDestroyOnLoad.
        AsyncOperation initLoad = SceneManager.LoadSceneAsync(F_Utility_Config_Scenes.initSceneName, LoadSceneMode.Additive);
        while (!initLoad.isDone)
        {
            SetProgress(Mathf.Clamp01(initLoad.progress / asyncLoadReadyProgress) * initSceneProgressShare);
            yield return null;
        }

        // Let Awake/Start on the persistent objects run before the gameplay scene triggers player placement.
        yield return null;
        SetProgress(initSceneProgressShare);

        // Either the default test room or the level base scene, depending on what was chosen in the Play menu
        string gameplaySceneName = F_Logic_LevelSession.GameplaySceneName;
        AsyncOperation gameplayLoad = SceneManager.LoadSceneAsync(gameplaySceneName, LoadSceneMode.Additive);
        while (!gameplayLoad.isDone)
        {
            SetProgress(initSceneProgressShare + Mathf.Clamp01(gameplayLoad.progress / asyncLoadReadyProgress) * (1f - initSceneProgressShare));
            yield return null;
        }

        SetProgress(1f);
        SceneManager.SetActiveScene(SceneManager.GetSceneByName(gameplaySceneName));

        SceneManager.UnloadSceneAsync(F_Utility_Config_Scenes.initSceneName);
        SceneManager.UnloadSceneAsync(F_Utility_Config_Scenes.loadingSceneName);
    }

    private void SetProgress(float progress)
    {
        if (loadingBar != null)
        {
            loadingBar.SetFill(progress);
        }
    }
}
