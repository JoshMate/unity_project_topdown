using TMPro;
using UnityEngine;

/// <summary>Applies a shared text style from F_Utility_Config_Gui to text placed by hand in a prefab or scene.</summary>
[ExecuteAlways]
[RequireComponent(typeof(TMP_Text))]
public class F_GUI_TextStyle : MonoBehaviour
{
    [Header("Text Settings")]
    public enumGuiTextStyle textStyle;

    private void OnEnable()
    {
        F_Utility_Helper_Gui.ApplyTextStyle(GetComponent<TMP_Text>(), textStyle);
    }
}
