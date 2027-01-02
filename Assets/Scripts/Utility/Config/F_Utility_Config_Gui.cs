using UnityEngine;

/// <summary>
/// Central look and feel for every piece of GUI: colours, spacing, borders, fonts and element sizes.
/// The style is monochrome with a code-drawn outline (F_GUI_Frame); colour is only used where it carries meaning.
/// Sizes are in reference resolution units.
/// </summary>
public static class F_Utility_Config_Gui
{
    private const byte opaqueAlpha = 255;

    // Constants Public: Canvas
    public const float cfgGuiReferenceWidth = 1920f;
    public const float cfgGuiReferenceHeight = 1080f;
    public const float cfgGuiMatchWidthOrHeight = 0.5f;

    // Constants Public: Spacing scale
    public const float cfgGuiSpacingTiny = 2f;
    public const float cfgGuiSpacingSmall = 4f;
    public const float cfgGuiSpacingMedium = 8f;
    public const float cfgGuiSpacingLarge = 12f;
    // Gap between HUD elements and the edge of the screen
    public const float cfgGuiSpacingScreenEdge = 24f;

    // Constants Public: Outlines
    public const float cfgGuiBorderThickness = 2f;
    // For elements too small for the normal outline, e.g. durability bars
    public const float cfgGuiBorderThicknessThin = 1f;

    // Constants Public: Fonts
    // TMP font asset path relative to a Resources folder
    public const string cfgGuiFontResourcePath = "Fonts & Materials/LiberationSans SDF";
    public const float cfgGuiFontSizeDisplay = 96f;
    public const float cfgGuiFontSizeTitle = 36f;
    public const float cfgGuiFontSizeHeading = 22f;
    public const float cfgGuiFontSizeBody = 16f;
    public const float cfgGuiFontSizeSmall = 14f;
    public const float cfgGuiFontSizeTiny = 11f;
    // Smallest size auto-sized text may shrink to
    public const float cfgGuiFontSizeMin = 8f;

    // Constants Public: Text rows, options and buttons
    public const float cfgGuiHeaderHeight = 26f;
    public const float cfgGuiOptionHeight = 30f;
    // Options in full-screen menus such as the level select
    public const float cfgGuiOptionHeightLarge = 48f;
    public const float cfgGuiButtonWidth = 140f;
    public const float cfgGuiButtonFadeDuration = 0.05f;
    // Button state tints are multipliers over the frame colours, so they can exceed 1 (RGB 255)
    public const float cfgGuiOptionHighlightMultiplier = 1.6f;
    public const float cfgGuiOptionPressedMultiplier = 1.3f;
    public const float cfgGuiInputHeight = 40f;

    // Constants Public: Dropdowns and scrolling
    public const string cfgGuiDropdownArrowText = "v";
    public const float cfgGuiDropdownArrowWidth = 24f;
    // The open list scrolls beyond this height
    public const float cfgGuiDropdownListMaxHeight = 300f;
    public const float cfgGuiScrollbarWidth = 10f;
    // Pixels scrolled per mouse wheel notch
    public const float cfgGuiScrollSensitivity = 30f;
    // How quickly wheel scrolling glides to its target (exponential ease per second); higher is faster
    public const float cfgGuiScrollSmoothSpeed = 14f;

    // Constants Public: Icons
    public const float cfgGuiIconSizeSmall = 40f;
    public const float cfgGuiIconSizeMedium = 56f;
    public const float cfgGuiIconSizeLarge = 100f;

    // Constants Public: Bars
    public const float cfgGuiBarWidth = 400f;
    public const float cfgGuiBarHeight = 32f;
    public const float cfgGuiBarHeightSmall = 8f;

    // Constants Public: Item slots
    public const float cfgGuiSlotSize = 64f;
    public const float cfgGuiSlotSpacing = cfgGuiSpacingMedium;
    // Gap between groups of slots on the hotbar
    public const float cfgGuiSlotGroupSpacing = 32f;

    // Constants Public: Popups beside the pointer
    public const float cfgGuiTooltipWidth = 360f;
    // Must clear the custom cursor sprite's on-screen radius (~45px at the reference resolution) so the
    // tooltip never overlaps the cursor, which always renders on top of other Layer_Cursor UI
    public const float cfgGuiTooltipCursorGap = 52f;
    public const float cfgGuiContextMenuWidth = 320f;
    // Only clears the cursor's visible pointer glyph (~24px at the reference resolution), not the sprite's
    // full transparent bounds, so the menu can stay close to the cursor for easy clicking
    public const float cfgGuiContextMenuCursorGap = 26f;

    // Constants Public: HUD weapon panel
    public const float cfgGuiWeaponPanelWidth = 480f;

    // Constants Public: Character info panel
    public const float cfgGuiTabHeight = 44f;
    public const float cfgGuiStatRowHeight = 24f;
    // Extra gap above and below each stat category's heading, and after the last category
    public const float cfgGuiStatCategoryPadding = cfgGuiSpacingMedium;
    // Where a stat row's label ends and its bar or value starts, as a fraction of the row's width
    public const float cfgGuiStatLabelFraction = 0.35f;
    // Where the value beside a stat's bar starts, as a fraction of the row's width
    public const float cfgGuiStatBarEndFraction = 0.88f;

    // Constants Public: Monochrome palette
    public static readonly Color32 cfgGuiColourPanelBorder = new Color32(240, 240, 240, opaqueAlpha);
    public static readonly Color32 cfgGuiColourPanelFill = new Color32(27, 27, 27, opaqueAlpha);
    public static readonly Color32 cfgGuiColourOptionFill = new Color32(41, 41, 41, opaqueAlpha);
    public static readonly Color32 cfgGuiColourSeparator = new Color32(158, 158, 158, opaqueAlpha);
    public static readonly Color32 cfgGuiColourScreenFill = new Color32(20, 20, 20, opaqueAlpha);
    public static readonly Color32 cfgGuiColourText = new Color32(240, 240, 240, opaqueAlpha);
    public static readonly Color32 cfgGuiColourTextMuted = new Color32(199, 199, 199, opaqueAlpha);
    public static readonly Color32 cfgGuiColourTextPlaceholder = cfgGuiColourSeparator;
    public static readonly Color32 cfgGuiColourModalBackdrop = new Color32(0, 0, 0, 160);
    // Fully transparent but still raycastable, so scroll views and backdrops catch the pointer
    public static readonly Color32 cfgGuiColourInvisible = new Color32(0, 0, 0, 0);

    // Constants Public: Slot outlines
    public static readonly Color32 cfgGuiColourSlotBorderDefault = F_Utility_Config_Colours.cfgColourGrey;
    public static readonly Color32 cfgGuiColourSlotBorderHovered = F_Utility_Config_Colours.cfgColourWhite;
    // Outline on equipment slots that can accept the item currently held on the cursor
    public static readonly Color32 cfgGuiColourSlotBorderCompatible = F_Utility_Config_Colours.cfgColourYellow;

    // Constants Public: Status colours, best to worst (durability, health and carry weight)
    public static readonly Color32 cfgGuiColourStatusGood = new Color32(51, 204, 51, opaqueAlpha);
    public static readonly Color32 cfgGuiColourStatusMedium = new Color32(255, 235, 51, opaqueAlpha);
    public static readonly Color32 cfgGuiColourStatusLow = new Color32(255, 140, 0, opaqueAlpha);
    public static readonly Color32 cfgGuiColourStatusCritical = new Color32(230, 26, 26, opaqueAlpha);
    // Durability that can no longer be repaired
    public static readonly Color32 cfgGuiColourDurabilityLost = new Color32(0, 0, 0, opaqueAlpha);
    public static readonly Color32 cfgGuiColourWeightFree = new Color32(51, 128, 255, opaqueAlpha);

    // Constants Public: Signed numbers and warnings; zero and unsigned values use the normal text colour
    public static readonly Color32 cfgGuiColourTextPositive = cfgGuiColourStatusGood;
    public static readonly Color32 cfgGuiColourTextNegative = new Color32(230, 70, 70, opaqueAlpha);

    // Constants Public: Outline of every progress bar (F_GUI_Bar)
    public static readonly Color32 cfgGuiColourBarBorder = new Color32(0, 0, 0, opaqueAlpha);

    // Constants Public: HUD bar fills, one per stat so each bar can be told apart
    public static readonly Color32 cfgGuiColourBarHealth = new Color32(159, 0, 0, opaqueAlpha);
    public static readonly Color32 cfgGuiColourBarStamina = new Color32(0, 140, 9, opaqueAlpha);
    public static readonly Color32 cfgGuiColourBarHunger = new Color32(183, 160, 0, opaqueAlpha);
    public static readonly Color32 cfgGuiColourBarThirst = new Color32(0, 148, 164, opaqueAlpha);
    public static readonly Color32 cfgGuiColourBarToxic = new Color32(126, 0, 164, opaqueAlpha);

    // Constants Public: Buff squares, per buff polarity
    public static readonly Color32 cfgGuiColourBuffPositive = new Color32(30, 130, 40, opaqueAlpha);
    public static readonly Color32 cfgGuiColourBuffNegative = new Color32(140, 25, 25, opaqueAlpha);
    public static readonly Color32 cfgGuiColourBuffNeutral = new Color32(200, 200, 200, opaqueAlpha);
}
