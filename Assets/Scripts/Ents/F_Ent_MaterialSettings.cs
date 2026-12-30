using System;
using UnityEngine;

/// <summary>
/// Per-material ent configuration. One entry exists for every enumMaterialType value on F_Logic_Globals,
/// and ents copy the entry matching their entFeatureMaterial.
/// </summary>
[Serializable]
public class F_Ent_MaterialSettings
{
    [Header("Material")]
    public enumMaterialType materialType;

    [Header("Sounds")]
    // One clip is picked at random when an ent of this material gets hit
    public AudioClip[] materialHitSounds;
    // One clip is picked at random when an ent of this material dies
    public AudioClip[] materialDestroySounds;
    // One clip is picked at random when an ent of this material is walked on by the player or an npc
    public AudioClip[] materialFootStepSounds;

    [Header("Textures")]
    // Texture tiled seamlessly in world space across wall shapes of this material
    public Texture2D materialWallTexture;
    // Texture tiled seamlessly in world space across floor shapes of this material
    public Texture2D materialFloorTexture;

    [Header("Colours")]
    // Colour of the blood sprayed when an ent of this material is hit
    public Color materialBloodColour = Color.white;
    // Colour of the blood decals left on the floor when an ent of this material is hit or dies
    public Color materialDecalColour = Color.white;

    [Header("Health Stats")]
    // Health of every non-character ent prefab of this material; written into the prefabs by F_Editor_EntHealthSync when this config is saved
    public float materialHealthMax = 100f;
}
