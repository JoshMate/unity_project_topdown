using UnityEngine;

/// <summary>HUD grid of the player's active buffs, sat on top of the health bars and filled from the bottom left, across then upwards.</summary>
public class F_GUI_HUD_Buffs : MonoBehaviour
{
    [Header("Constants Private")]
    private const int buffsColumnCount = 6;
    // Gap between the health bars and the grid
    private const float buffsPadding = F_Utility_Config_Gui.cfgGuiSpacingMedium;
    private const string buffsGridName = "HUD_BuffGrid";

    [Header("Object Refs")]
    // The grid sits on top of this rect
    public RectTransform buffsHealthBarsRect;
    public F_PlayerStats playerStats;

    [Header("Privates")]
    private F_GUI_BuffGrid buffsGrid;

    // In Start because F_GUI_HUD_Manager lays out the health bars in Awake
    private void Start()
    {
        Vector2 gridPosition = new Vector2(0f, buffsPadding);
        if (buffsHealthBarsRect != null)
        {
            gridPosition += buffsHealthBarsRect.anchoredPosition + new Vector2(0f, buffsHealthBarsRect.rect.height);
        }

        F_Utility_Helper_Gui.PlaceRect(GetComponent<RectTransform>(), Vector2.zero, gridPosition, Vector2.zero);

        // Not hoverable, so the squares never block clicks on the world
        buffsGrid = F_GUI_BuffGrid.Create(buffsGridName, transform, buffsColumnCount, true, false);
        F_Utility_Helper_Gui.PlaceRect((RectTransform)buffsGrid.transform, Vector2.zero, Vector2.zero, Vector2.zero);
    }

    // Runs after buffs have ticked, so expired buffs are never drawn
    private void LateUpdate()
    {
        if (playerStats == null)
        {
            playerStats = FindFirstObjectByType<F_PlayerStats>();
        }

        buffsGrid.Refresh(playerStats != null ? playerStats.CharacterBuffs : null);
    }
}
