using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Lives in the level base scene. Builds the JSON level chosen in the Play menu during Awake, so the spawn point,
/// NavMesh build and player placement (which run when the scene finishes loading) all see the level's objects.
/// </summary>
public class F_Logic_LevelLoader : MonoBehaviour
{
    [Header("Constants Private")]
    private const string levelLoaderRootName = "Level_Objects";

    private void Awake()
    {
        if (!F_Logic_LevelSession.IsLevelSelected)
        {
            Debug.LogWarning("F_Logic_LevelLoader: no level was chosen in the Play menu, so the level base scene is empty.");
            return;
        }

        F_Logic_LevelData levelData = F_Utility_Helper_Level.LoadLevel(F_Logic_LevelSession.LevelName);
        if (levelData == null)
        {
            return;
        }

        // Parenting to a root in this scene keeps every object in this scene rather than the active loading scene
        GameObject levelRoot = new GameObject(levelLoaderRootName);
        SceneManager.MoveGameObjectToScene(levelRoot, gameObject.scene);
        foreach (F_Logic_LevelObjectData objectData in levelData.levelObjects)
        {
            if (objectData != null)
            {
                F_Utility_Helper_Level.InstantiateLevelObject(objectData, levelRoot.transform);
            }
        }
    }
}
