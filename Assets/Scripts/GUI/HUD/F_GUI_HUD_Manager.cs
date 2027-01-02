using UnityEngine;
using UnityEngine.UI;

/// <summary>Holds the player's stat bars and lays out the bar stack in the bottom left of the HUD.</summary>
public class F_GUI_HUD_Manager : MonoBehaviour
{
    [Header("Health Bars Refs")]
    public GridLayoutGroup healthBarsGrid;
    public F_GUI_HUD_Bar healthBar;
    public F_GUI_HUD_Bar staminaBar;
    public F_GUI_HUD_Bar hungerBar;
    public F_GUI_HUD_Bar thirstBar;
    public F_GUI_HUD_Bar toxicBar;
    public F_GUI_HUD_Bar weightBar;

    [Header("Menu Refs")]
    // HUD elements hidden while the character screen is open, because it shows the same information
    public GameObject[] hudHiddenWhileMenuOpen;

    /// <summary>Hides the HUD elements that the character screen replaces while it is open, and shows them again when it closes.</summary>
    /// <param name="isMenuOpen">Whether the character screen is open.</param>
    public void SetMenuOpen(bool isMenuOpen)
    {
        foreach (GameObject hudElement in hudHiddenWhileMenuOpen)
        {
            hudElement.SetActive(!isMenuOpen);
        }
    }

    private void Awake()
    {
        LayoutHealthBars();

        // The weight bar colours itself by weight class
        healthBar.SetFillColour(F_Utility_Config_Gui.cfgGuiColourBarHealth);
        staminaBar.SetFillColour(F_Utility_Config_Gui.cfgGuiColourBarStamina);
        hungerBar.SetFillColour(F_Utility_Config_Gui.cfgGuiColourBarHunger);
        thirstBar.SetFillColour(F_Utility_Config_Gui.cfgGuiColourBarThirst);
        toxicBar.SetFillColour(F_Utility_Config_Gui.cfgGuiColourBarToxic);
    }

    // Sizes the stack to however many bars it holds, so elements placed above it (e.g. buffs) line up
    private void LayoutHealthBars()
    {
        float spacing = F_Utility_Config_Gui.cfgGuiSpacingSmall;
        Vector2 barSize = new Vector2(F_Utility_Config_Gui.cfgGuiBarWidth, F_Utility_Config_Gui.cfgGuiBarHeight);
        healthBarsGrid.padding = new RectOffset();
        healthBarsGrid.cellSize = barSize;
        healthBarsGrid.spacing = Vector2.one * spacing;

        float stackHeight = healthBarsGrid.transform.childCount * (barSize.y + spacing) - spacing;
        F_Utility_Helper_Gui.PlaceRect((RectTransform)healthBarsGrid.transform, Vector2.zero,
            Vector2.one * F_Utility_Config_Gui.cfgGuiSpacingScreenEdge, new Vector2(barSize.x, stackHeight));
    }
}
