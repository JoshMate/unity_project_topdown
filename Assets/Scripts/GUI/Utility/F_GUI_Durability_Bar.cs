using UnityEngine;
using UnityEngine.UI;

/// <summary>Reusable weapon durability bar, sized by its host RectTransform.</summary>
/// <remarks>The coloured fill shows current durability of the full maximum, and a black segment at the opposite
/// end shows permanently lost durability. The fill colour runs green, yellow, orange, red as the effective durability drops.</remarks>
[RequireComponent(typeof(F_GUI_Bar))]
public class F_GUI_Durability_Bar : MonoBehaviour
{
    [Header("Constants Private")]
    private const string lostObjectName = "Durability_Lost";
    private const float colourStopYellow = 0.66f;
    private const float colourStopOrange = 0.33f;
    private const float colourStopRed = 0f;
    private const float colourStopGood = 1f;

    [Header("Privates")]
    // Serialised so a cloned bar keeps its lost segment instead of adding another
    [SerializeField] private Image lostImage;

    /// <summary>Creates a durability bar child under the parent, positioned by the caller through its RectTransform.</summary>
    /// <param name="objectName">Name of the new bar object.</param>
    /// <param name="parent">Parent transform for the bar.</param>
    public static F_GUI_Durability_Bar Create(string objectName, Transform parent)
    {
        return F_Utility_Helper_Gui.CreateBar(objectName, parent, enumGuiFrameStyle.BarSmall).gameObject.AddComponent<F_GUI_Durability_Bar>();
    }

    /// <summary>Shows the bar for the weapon's durability, or hides it when the weapon is null.</summary>
    /// <param name="weapon">The weapon to display.</param>
    public void SetDurability(F_Item_Weapon weapon)
    {
        if (weapon == null)
        {
            Hide();
            return;
        }

        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
        }

        F_GUI_Bar bar = GetComponent<F_GUI_Bar>();
        if (lostImage == null)
        {
            lostImage = bar.CreateSegment(lostObjectName, F_Utility_Config_Gui.cfgGuiColourDurabilityLost);
        }

        bar.SetFill(weapon.GetDurabilityCurrentFullFraction());
        bar.SetFillColour(EvaluateDurabilityColour(weapon.GetDurabilityCurrentFraction()));
        F_GUI_Bar.SetSegmentRange(lostImage, 1f - weapon.GetDurabilityLostFraction(), 1f);
    }

    /// <summary>Hides the bar.</summary>
    public void Hide()
    {
        if (gameObject.activeSelf)
        {
            gameObject.SetActive(false);
        }
    }

    private static Color EvaluateDurabilityColour(float fraction)
    {
        Color colourGood = F_Utility_Config_Gui.cfgGuiColourStatusGood;
        Color colourYellow = F_Utility_Config_Gui.cfgGuiColourStatusMedium;
        Color colourOrange = F_Utility_Config_Gui.cfgGuiColourStatusLow;
        Color colourBad = F_Utility_Config_Gui.cfgGuiColourStatusCritical;

        if (fraction >= colourStopYellow)
        {
            return Color.Lerp(colourYellow, colourGood, Mathf.InverseLerp(colourStopYellow, colourStopGood, fraction));
        }

        if (fraction >= colourStopOrange)
        {
            return Color.Lerp(colourOrange, colourYellow, Mathf.InverseLerp(colourStopOrange, colourStopYellow, fraction));
        }

        return Color.Lerp(colourBad, colourOrange, Mathf.InverseLerp(colourStopRed, colourStopOrange, fraction));
    }
}
