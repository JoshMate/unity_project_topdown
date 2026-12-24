using System.Collections.Generic;
using UnityEngine;

/// <summary>HUD grid of the player's active buffs, sat on top of the health bars and filled from the bottom left, across then upwards.</summary>
/// <remarks>Squares are created on demand and reused, so new buffs need no manual wiring.</remarks>
public class F_GUI_HUD_Buffs : MonoBehaviour
{
    [Header("Constants Private")]
    private const int buffsColumnCount = 6;
    private const float buffsSquareSpacing = F_Utility_Config_Gui.cfgGuiSpacingMedium;
    // Gap between the health bars and the grid
    private const float buffsPadding = F_Utility_Config_Gui.cfgGuiSpacingMedium;
    private const string buffsSquareNamePrefix = "HUD_Buff_";

    [Header("Object Refs")]
    // The grid sits on top of this rect
    public RectTransform buffsHealthBarsRect;
    public F_PlayerStats playerStats;

    [Header("Privates")]
    private readonly List<F_GUI_HUD_Buff_Square> buffsSquares = new List<F_GUI_HUD_Buff_Square>();
    private Canvas buffsCanvas;

    // In Start because F_GUI_HUD_Manager lays out the health bars in Awake
    private void Start()
    {
        buffsCanvas = GetComponentInParent<Canvas>();
        Vector2 gridPosition = new Vector2(0f, buffsPadding);
        if (buffsHealthBarsRect != null)
        {
            gridPosition += buffsHealthBarsRect.anchoredPosition + new Vector2(0f, buffsHealthBarsRect.rect.height);
        }

        F_Utility_Helper_Gui.PlaceRect(GetComponent<RectTransform>(), Vector2.zero, gridPosition, Vector2.zero);
    }

    // Runs after buffs have ticked, so expired buffs are never drawn
    private void LateUpdate()
    {
        if (playerStats == null)
        {
            playerStats = FindFirstObjectByType<F_PlayerStats>();
        }

        F_Character_Buffs playerBuffs = playerStats != null ? playerStats.CharacterBuffs : null;
        int activeBuffCount = playerBuffs != null ? playerBuffs.ActiveBuffs.Count : 0;
        while (buffsSquares.Count < activeBuffCount)
        {
            CreateSquare(buffsSquares.Count);
        }

        for (int squareIndex = 0; squareIndex < buffsSquares.Count; squareIndex++)
        {
            buffsSquares[squareIndex].Refresh(squareIndex < activeBuffCount ? playerBuffs.ActiveBuffs[squareIndex] : null);
        }
    }

    /// <summary>Returns the buff whose square is under a screen position, or null when there is none.</summary>
    /// <remarks>Checked by position rather than UI raycasts, so the squares never block clicks on the world.</remarks>
    /// <param name="screenPosition">The position in screen pixels.</param>
    public F_Buff_Active GetBuffAtScreenPosition(Vector2 screenPosition)
    {
        Camera canvasCamera = buffsCanvas != null && buffsCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? buffsCanvas.worldCamera : null;
        foreach (F_GUI_HUD_Buff_Square buffSquare in buffsSquares)
        {
            if (buffSquare.ShownBuff != null &&
                RectTransformUtility.RectangleContainsScreenPoint((RectTransform)buffSquare.transform, screenPosition, canvasCamera))
            {
                return buffSquare.ShownBuff;
            }
        }

        return null;
    }

    private void CreateSquare(int squareIndex)
    {
        RectTransform squareRect = F_Utility_Helper_Gui.CreateRect(buffsSquareNamePrefix + squareIndex, transform);
        Vector2 squareSize = F_GUI_HUD_Buff_Square.SquareTotalSize;
        Vector2 gridCell = new Vector2(squareIndex % buffsColumnCount, squareIndex / buffsColumnCount);
        Vector2 squarePosition = gridCell * (squareSize + Vector2.one * buffsSquareSpacing);
        F_Utility_Helper_Gui.PlaceRect(squareRect, Vector2.zero, squarePosition, squareSize);
        buffsSquares.Add(squareRect.gameObject.AddComponent<F_GUI_HUD_Buff_Square>());
    }
}
