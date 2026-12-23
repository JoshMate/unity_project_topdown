using UnityEngine;

/// <summary>
/// Central colour configuration for GUI, HUD and any reusable or referenced colours.
/// All colours are defined with RGB values (0-255) and convert implicitly to Color.
/// </summary>
public static class F_Utility_Config_Colours
{
    private const byte opaqueAlpha = 255;

    // Constants Public: General
    public static readonly Color32 cfgColourWhite = new Color32(255, 255, 255, opaqueAlpha);
    public static readonly Color32 cfgColourGrey = new Color32(128, 128, 128, opaqueAlpha);
    public static readonly Color32 cfgColourYellow = new Color32(255, 235, 51, opaqueAlpha);

    // Constants Public: GUI panels and menus
    public static readonly Color32 cfgColourGuiPanelBorder = new Color32(240, 240, 240, opaqueAlpha);
    public static readonly Color32 cfgColourGuiPanelFill = new Color32(27, 27, 27, opaqueAlpha);
    public static readonly Color32 cfgColourGuiText = new Color32(240, 240, 240, opaqueAlpha);
    // Signed numbers in tooltips; zero and unsigned values use the normal text colour
    public static readonly Color32 cfgColourGuiTextPositive = new Color32(51, 204, 51, opaqueAlpha);
    public static readonly Color32 cfgColourGuiTextNegative = new Color32(230, 70, 70, opaqueAlpha);
    public static readonly Color32 cfgColourGuiSeparator = new Color32(158, 158, 158, opaqueAlpha);
    public static readonly Color32 cfgColourGuiOptionBackground = new Color32(41, 41, 41, opaqueAlpha);
    // Button state tints are multipliers over the option background, so they can exceed 1 (RGB 255)
    public const float cfgColourGuiOptionHighlightMultiplier = 1.6f;
    public const float cfgColourGuiOptionPressedMultiplier = 1.3f;

    // Constants Public: Inventory slots
    public static readonly Color32 cfgColourInventorySlotBorderHovered = cfgColourWhite;
    public static readonly Color32 cfgColourInventorySlotBorderDefault = cfgColourGrey;
    // Border on equipment slots that can accept the item currently held on the cursor
    public static readonly Color32 cfgColourInventorySlotBorderCompatible = cfgColourYellow;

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

    // Constants Public: HUD weapon ammo
    public static readonly Color32 cfgColourHudAmmoEmptyText = new Color32(217, 77, 77, opaqueAlpha);

    // Constants Public: HUD bar fills
    public static readonly Color32 cfgColourHudBarHealth = new Color32(159, 0, 0, opaqueAlpha);
    public static readonly Color32 cfgColourHudBarStamina = new Color32(0, 140, 9, opaqueAlpha);
    public static readonly Color32 cfgColourHudBarHunger = new Color32(183, 160, 0, opaqueAlpha);
    public static readonly Color32 cfgColourHudBarThirst = new Color32(0, 148, 164, opaqueAlpha);
    public static readonly Color32 cfgColourHudBarToxic = new Color32(126, 0, 164, opaqueAlpha);

    // Constants Public: HUD buff squares, per buff polarity
    public static readonly Color32 cfgColourHudBuffPositive = new Color32(30, 130, 40, opaqueAlpha);
    public static readonly Color32 cfgColourHudBuffNegative = new Color32(140, 25, 25, opaqueAlpha);
    public static readonly Color32 cfgColourHudBuffNeutral = new Color32(200, 200, 200, opaqueAlpha);

    // Constants Public: HUD weight bar, per weight class
    public static readonly Color32 cfgColourHudWeightFree = new Color32(51, 128, 255, opaqueAlpha);
    public static readonly Color32 cfgColourHudWeightLight = new Color32(51, 204, 51, opaqueAlpha);
    public static readonly Color32 cfgColourHudWeightMedium = new Color32(255, 235, 51, opaqueAlpha);
    public static readonly Color32 cfgColourHudWeightHeavy = new Color32(255, 140, 0, opaqueAlpha);
    public static readonly Color32 cfgColourHudWeightTooMuch = new Color32(230, 26, 26, opaqueAlpha);

    // Constants Public: Durability bar
    public static readonly Color32 cfgDurabilityBarGood = new Color32(51, 204, 51, opaqueAlpha);
    public static readonly Color32 cfgDurabilityBarYellow = new Color32(255, 235, 51, opaqueAlpha);
    public static readonly Color32 cfgDurabilityBarOrange = new Color32(255, 140, 0, opaqueAlpha);
    public static readonly Color32 cfgDurabilityBarBad = new Color32(230, 26, 26, opaqueAlpha);
    public static readonly Color32 cfgDurabilityBarLost = new Color32(0, 0, 0, opaqueAlpha);
    public static readonly Color32 cfgDurabilityBarBackground = new Color32(41, 41, 41, opaqueAlpha);

    // Constants Public: Damage numbers
    public static readonly Color32 cfgColourDamageText = cfgColourWhite;
    public static readonly Color32 cfgColourDamageHealText = new Color32(51, 204, 51, opaqueAlpha);

    // Constants Public: Loading screen
    public static readonly Color32 cfgColourLoadingBarBackground = new Color32(41, 46, 51, opaqueAlpha);
    public static readonly Color32 cfgColourLoadingBarFill = new Color32(217, 140, 38, opaqueAlpha);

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
    public static readonly Color32 cfgColourLevelEditorModalBackdrop = new Color32(0, 0, 0, 160);
    public static readonly Color32 cfgColourLevelEditorBorderSelected = cfgColourGuiPanelBorder;
    public static readonly Color32 cfgColourLevelEditorBorderDefault = cfgColourGuiOptionBackground;
    public static readonly Color32 cfgColourLevelEditorErrorText = cfgColourHudAmmoEmptyText;
    public static readonly Color32 cfgColourLevelEditorPlaceholderText = cfgColourGuiSeparator;
    // Fully transparent but still raycastable, so scroll views and backdrops catch the pointer
    public static readonly Color32 cfgColourLevelEditorInvisible = new Color32(0, 0, 0, 0);
}
