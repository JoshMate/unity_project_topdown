using UnityEditor;
using UnityEngine;

/// <summary>
/// Keeps every PolygonCollider2D matched to the sprite on the same GameObject's SpriteRenderer in edit mode.
/// OnValidate only runs on the component being edited, so swapping a sprite never reaches the owning script;
/// this listens for SpriteRenderer changes in scenes and prefab mode and rebuilds the collider from the new sprite's physics shape.
/// </summary>
[InitializeOnLoad]
public static class F_Editor_SpriteColliderSync
{
    [Header("Constants Private")]
    private const string spriteColliderSyncUndoName = "Sync Sprite Collider";

    static F_Editor_SpriteColliderSync()
    {
        ObjectChangeEvents.changesPublished += OnChangesPublished;
    }

    // Reacts to SpriteRenderer property edits (such as a sprite swap) and to newly added SpriteRenderers
    private static void OnChangesPublished(ref ObjectChangeEventStream stream)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        for (int eventIndex = 0; eventIndex < stream.length; eventIndex++)
        {
            switch (stream.GetEventType(eventIndex))
            {
                case ObjectChangeKind.ChangeGameObjectOrComponentProperties:
                    stream.GetChangeGameObjectOrComponentPropertiesEvent(eventIndex, out ChangeGameObjectOrComponentPropertiesEventArgs changeEvent);
                    SyncColliderToSprite(EditorUtility.EntityIdToObject(changeEvent.instanceId) as SpriteRenderer);
                    break;

                case ObjectChangeKind.ChangeGameObjectStructure:
                    stream.GetChangeGameObjectStructureEvent(eventIndex, out ChangeGameObjectStructureEventArgs structureEvent);
                    if (EditorUtility.EntityIdToObject(structureEvent.instanceId) is GameObject changedObject)
                    {
                        SyncColliderToSprite(changedObject.GetComponent<SpriteRenderer>());
                    }
                    break;
            }
        }
    }

    /// <summary>Rebuilds colliders in loaded scenes, the open prefab stage and object prefabs whose sprite comes from the given texture.</summary>
    /// <param name="texturePath">Project-relative path of the texture whose sprites changed.</param>
    public static void RefreshCollidersUsingTexture(string texturePath)
    {
        foreach (SpriteRenderer spriteRenderer in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            RefreshIfUsingTexture(spriteRenderer, texturePath);
        }

        UnityEditor.SceneManagement.PrefabStage prefabStage = UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage();
        if (prefabStage != null)
        {
            foreach (SpriteRenderer spriteRenderer in prefabStage.prefabContentsRoot.GetComponentsInChildren<SpriteRenderer>(true))
            {
                RefreshIfUsingTexture(spriteRenderer, texturePath);
            }
        }

        JMSpriteColliderMigrationActions.RefreshExistingSpritePolygonColliders(texturePath);
    }

    private static void RefreshIfUsingTexture(SpriteRenderer spriteRenderer, string texturePath)
    {
        if (spriteRenderer.sprite != null && AssetDatabase.GetAssetPath(spriteRenderer.sprite) == texturePath)
        {
            SyncColliderToSprite(spriteRenderer);
        }
    }

    // The shared helper skips colliders that already match, so this cannot re-trigger itself
    private static void SyncColliderToSprite(SpriteRenderer spriteRenderer)
    {
        if (spriteRenderer == null || spriteRenderer.sprite == null)
        {
            return;
        }

        PolygonCollider2D polygonCollider = spriteRenderer.GetComponent<PolygonCollider2D>();
        if (polygonCollider == null)
        {
            return;
        }

        Undo.RecordObject(polygonCollider, spriteColliderSyncUndoName);
        F_Utility_Helper_Sprite.ApplyPhysicsShape(polygonCollider, spriteRenderer.sprite);
    }
}
