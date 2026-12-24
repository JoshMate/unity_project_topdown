/// <summary>
/// Looks for a code-drawn frame (F_GUI_Frame). Each maps to colours and a border thickness in F_Utility_Helper_Gui,
/// taken from F_Utility_Config_Gui.
/// </summary>
public enum enumGuiFrameStyle
{
    // Outlined window: tooltips, menus, dialogs and HUD panels
    Panel,
    // Entry in a list or toggle group; the outline only shows while selected
    Option,
    // Standalone control: buttons, dropdowns and text inputs
    Button,
    // Item slot
    Slot,
    // Progress bar
    Bar,
    // Progress bar too small for the normal outline
    BarSmall,
    // Plain full-screen background
    Screen
}

/// <summary>Text looks, mapped to a font size, weight and colour from F_Utility_Config_Gui.</summary>
public enum enumGuiTextStyle
{
    Body,
    // Body text for secondary information, such as descriptions
    BodyMuted,
    Heading,
    Title,
    // Full-screen menu titles
    Display
}
