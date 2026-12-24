using UnityEngine;
using UnityEngine.UI;

/// <summary>Applies the shared slot size and spacing from F_Utility_Config_Gui to a grid of item slots.</summary>
[ExecuteAlways]
[RequireComponent(typeof(GridLayoutGroup))]
public class F_GUI_SlotGrid : MonoBehaviour
{
    private void OnEnable()
    {
        GridLayoutGroup slotGrid = GetComponent<GridLayoutGroup>();
        slotGrid.cellSize = Vector2.one * F_Utility_Config_Gui.cfgGuiSlotSize;
        slotGrid.spacing = Vector2.one * F_Utility_Config_Gui.cfgGuiSlotSpacing;
    }
}
