using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>A grid with one square per active buff on a character. Make one with <see cref="Create"/> and refresh it every frame.</summary>
/// <remarks>Squares are created on demand and reused, so new buffs need no manual wiring.</remarks>
public class F_GUI_BuffGrid : MonoBehaviour
{
    [Header("Constants Private")]
    private const float gridSquareSpacing = F_Utility_Config_Gui.cfgGuiSpacingMedium;
    private const string gridSquareNameFormat = "{0}_Buff_{1}";

    [Header("Privates")]
    private readonly List<F_GUI_HUD_Buff_Square> gridSquares = new List<F_GUI_HUD_Buff_Square>();
    private bool gridIsHoverable;

    /// <summary>Creates an empty buff grid.</summary>
    /// <param name="gridName">Name of the created object.</param>
    /// <param name="parent">The rect to create the grid under.</param>
    /// <param name="columnCount">Buffs per row.</param>
    /// <param name="fillsUpwards">True to add new rows above the first, false to add them below.</param>
    /// <param name="isHoverable">Whether the squares catch the pointer, which shows the buff's tooltip but blocks clicks on the world.</param>
    public static F_GUI_BuffGrid Create(string gridName, Transform parent, int columnCount, bool fillsUpwards, bool isHoverable)
    {
        GridLayoutGroup gridLayout = F_Utility_Helper_Gui.CreateGrid(gridName, parent, F_GUI_HUD_Buff_Square.SquareTotalSize, gridSquareSpacing, columnCount);
        gridLayout.startCorner = fillsUpwards ? GridLayoutGroup.Corner.LowerLeft : GridLayoutGroup.Corner.UpperLeft;
        gridLayout.childAlignment = fillsUpwards ? TextAnchor.LowerLeft : TextAnchor.UpperLeft;

        F_GUI_BuffGrid buffGrid = gridLayout.gameObject.AddComponent<F_GUI_BuffGrid>();
        buffGrid.gridIsHoverable = isHoverable;
        return buffGrid;
    }

    /// <summary>Shows a character's active buffs. Call after buffs have ticked (LateUpdate), so expired buffs are never drawn.</summary>
    /// <param name="characterBuffs">The buffs to show; may be null.</param>
    /// <returns>How many buffs are shown.</returns>
    public int Refresh(F_Character_Buffs characterBuffs)
    {
        int activeBuffCount = characterBuffs != null ? characterBuffs.ActiveBuffs.Count : 0;
        while (gridSquares.Count < activeBuffCount)
        {
            CreateSquare();
        }

        for (int squareIndex = 0; squareIndex < gridSquares.Count; squareIndex++)
        {
            gridSquares[squareIndex].Refresh(squareIndex < activeBuffCount ? characterBuffs.ActiveBuffs[squareIndex] : null);
        }

        return activeBuffCount;
    }

    private void CreateSquare()
    {
        RectTransform squareRect = F_Utility_Helper_Gui.CreateRect(string.Format(gridSquareNameFormat, name, gridSquares.Count), transform);
        if (gridIsHoverable)
        {
            F_Utility_Helper_Gui.AddImage(squareRect, F_Utility_Config_Gui.cfgGuiColourInvisible, true);
        }

        gridSquares.Add(squareRect.gameObject.AddComponent<F_GUI_HUD_Buff_Square>());
    }
}
