using UnityEngine;

/// <summary>
/// Central colour configuration for the game world and any reusable colours. GUI and HUD colours live in F_Utility_Config_Gui.
/// All colours are defined with RGB values (0-255) and convert implicitly to Color.
/// </summary>
public static class F_Utility_Config_Colours
{
    private const byte opaqueAlpha = 255;

    // Constants Public: General
    public static readonly Color32 cfgColourWhite = new Color32(255, 255, 255, opaqueAlpha);
    public static readonly Color32 cfgColourGrey = new Color32(128, 128, 128, opaqueAlpha);
    public static readonly Color32 cfgColourYellow = new Color32(255, 235, 51, opaqueAlpha);

    // Constants Public: Interaction
    // Outline drawn around a usable object (e.g. a container) when the cursor hovers it within interact range
    public static readonly Color32 cfgColourInteractOutline = cfgColourWhite;

    // Constants Public: Cursor
    public static readonly Color32 cfgColourCursorCrosshair = cfgColourWhite;
    public static readonly Color32 cfgColourCursorReloadRing = cfgColourWhite;

    // Constants Public: Stealth
    // Alpha sets how dark the sneak vignette gets at the screen edges
    public static readonly Color32 cfgColourStealthVignette = new Color32(0, 0, 0, 150);
    public static readonly Color32 cfgColourStealthSoundRing = cfgColourWhite;
    // NPC vision cone colour while the NPC is unaware; aware states use their thought colour (F_Utility_Config_NpcThoughts)
    public static readonly Color32 cfgColourStealthVisionConeIdle = cfgColourWhite;

    // Constants Public: Damage numbers
    public static readonly Color32 cfgColourDamageText = cfgColourWhite;
    public static readonly Color32 cfgColourDamageHealText = new Color32(51, 204, 51, opaqueAlpha);

    // Constants Public: Editor point labels
    public static readonly Color32 cfgColourPointLabelText = cfgColourWhite;
    // Fully transparent so the Scene view click area over a point is invisible
    public static readonly Color32 cfgColourPointPickArea = new Color32(0, 0, 0, 0);

    // Constants Public: Level editor
    public static readonly Color32 cfgColourLevelEditorHoverBox = new Color32(240, 240, 240, 110);
    public static readonly Color32 cfgColourLevelEditorSelectionBox = cfgColourWhite;
    // Rectangle drawn while dragging a selection area with the Select tool
    public static readonly Color32 cfgColourLevelEditorMarqueeBox = new Color32(90, 170, 255, 230);
    // Outline on the middle cell of a shape or selection rectangle being drawn, when it has one
    public static readonly Color32 cfgColourLevelEditorCentreBox = new Color32(255, 210, 40, 255);
    // Outline drawn on each cell a right-click erase will clear
    public static readonly Color32 cfgColourLevelEditorEraseBox = new Color32(230, 40, 40, 230);
}
