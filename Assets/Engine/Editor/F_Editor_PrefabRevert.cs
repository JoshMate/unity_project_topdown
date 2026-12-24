using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Adds a main toolbar button that reverts every overridden prefab instance in the active scene to its base prefab.
/// Unity's default overrides (root name, position and rotation) are kept, so objects stay where they were placed.
/// </summary>
public static class F_Editor_PrefabRevert
{
    [Header("Constants Private")]
    private const string revertToolbarPath = "Prefabs/Revert All To Base";
    private const string revertButtonLabel = "Revert all Prefabs to their Base";
    private const string revertButtonTooltip = "Reverts all prefab overrides in the active scene, keeping each object's name, position and rotation.";
    private const string revertConfirmLabel = "Revert";
    private const string revertCancelLabel = "Cancel";
    private const string revertCloseLabel = "OK";

    /// <summary>Creates the toolbar button; called by Unity when it builds the main toolbar.</summary>
    [MainToolbarElement(revertToolbarPath, defaultDockPosition = MainToolbarDockPosition.Middle)]
    public static MainToolbarElement CreateRevertButton()
    {
        return new MainToolbarButton(new MainToolbarContent(revertButtonLabel, revertButtonTooltip), RevertActiveScenePrefabs);
    }

    /// <summary>Asks for confirmation, then reverts all overridden prefab instances in the active scene as a single undo step.</summary>
    public static void RevertActiveScenePrefabs()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            ShowMessage("Exit Play Mode before reverting prefabs.");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        List<GameObject> overriddenPrefabs = GetOverriddenPrefabs(activeScene);
        if (overriddenPrefabs.Count == 0)
        {
            ShowMessage($"No prefabs in {activeScene.name} have overrides to revert.");
            return;
        }

        string confirmMessage = $"Revert {overriddenPrefabs.Count} prefab(s) in {activeScene.name} to their base values?\n\n" +
            "This includes scale, and removes any components or child objects added in the scene. " +
            "Name, position and rotation are kept.";
        if (!EditorUtility.DisplayDialog(revertButtonLabel, confirmMessage, revertConfirmLabel, revertCancelLabel))
        {
            return;
        }

        RevertPrefabs(overriddenPrefabs);
    }

    private static List<GameObject> GetOverriddenPrefabs(Scene scene)
    {
        return scene.GetRootGameObjects()
            .SelectMany(rootObject => rootObject.GetComponentsInChildren<Transform>(true))
            .Select(childTransform => childTransform.gameObject)
            .Where(sceneObject => PrefabUtility.IsOutermostPrefabInstanceRoot(sceneObject) &&
                !PrefabUtility.IsPrefabAssetMissing(sceneObject) &&
                PrefabUtility.HasPrefabInstanceAnyOverrides(sceneObject, false))
            .ToList();
    }

    private static void RevertPrefabs(List<GameObject> overriddenPrefabs)
    {
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(revertButtonLabel);
        int revertUndoGroup = Undo.GetCurrentGroup();

        foreach (GameObject overriddenPrefab in overriddenPrefabs)
        {
            // Reverting a parent removes prefabs that were added beneath it, so later entries may already be gone
            if (overriddenPrefab != null)
            {
                Debug.Log($"F_Editor_PrefabRevert: reverting {overriddenPrefab.name} to its base prefab.", overriddenPrefab);
                PrefabUtility.RevertPrefabInstance(overriddenPrefab, InteractionMode.UserAction);
            }
        }

        Undo.CollapseUndoOperations(revertUndoGroup);
    }

    private static void ShowMessage(string message)
    {
        EditorUtility.DisplayDialog(revertButtonLabel, message, revertCloseLabel);
    }
}
