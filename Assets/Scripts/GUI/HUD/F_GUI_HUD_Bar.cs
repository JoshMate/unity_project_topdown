using TMPro;
using UnityEngine;

/// <summary>A stat bar with its current value on the left and, optionally, its maximum on the right and a label in the middle.</summary>
/// <remarks>Builds its own text on top of F_GUI_Bar, so a new stat only needs this component on an empty rect.</remarks>
[RequireComponent(typeof(F_GUI_Bar))]
public class F_GUI_HUD_Bar : MonoBehaviour
{
    [Header("Constants Private")]
    private const string barTextName = "Bar_Text";
    private const string barTextMaxName = "Bar_TextMax";
    private const string barCenterTextName = "Bar_CenterText";
    // Every stat empties at zero
    private const float barStatMin = 0f;

    [Header("Bar Settings")]
    public bool barTextDisplayMax;

    [Header("Privates")]
    private F_GUI_Bar bar;
    private TMP_Text barText;
    private TMP_Text barTextMax;
    private TMP_Text barCenterText;

    private void Awake()
    {
        EnsureBuilt();
    }

    /// <summary>Updates the fill and the value text.</summary>
    /// <param name="value">Current value of the stat.</param>
    /// <param name="valueMax">Value at which the bar is full.</param>
    /// <param name="valueText">Display text for the current value.</param>
    /// <param name="valueMaxText">Display text for the maximum, shown when enabled for this bar.</param>
    public void SetValue(float value, float valueMax, string valueText, string valueMaxText)
    {
        EnsureBuilt();
        bar.SetFill(valueMax > 0f ? value / valueMax : 0f);
        barText.text = valueText;
        barTextMax.text = barTextDisplayMax ? valueMaxText : string.Empty;
    }

    /// <summary>Shows a stat as whole numbers, with its current value on the left.</summary>
    /// <param name="value">Current value of the stat.</param>
    /// <param name="valueMax">Value at which the bar is full.</param>
    public void SetStat(float value, float valueMax)
    {
        SetValue(value, valueMax, FormatStat(value), FormatStat(valueMax));
    }

    /// <summary>Shows a stat as whole numbers, with its minimum on the left, current value in the middle and maximum on the right.</summary>
    /// <param name="value">Current value of the stat.</param>
    /// <param name="valueMax">Value at which the bar is full.</param>
    public void SetStatRange(float value, float valueMax)
    {
        barTextDisplayMax = true;
        SetValue(value, valueMax, FormatStat(barStatMin), FormatStat(valueMax));
        barCenterText.text = FormatStat(value);
    }

    // Rounded up, so a bar never reads zero while some is left
    private static string FormatStat(float value)
    {
        return Mathf.CeilToInt(value).ToString();
    }

    /// <summary>Sets the colour of the bar's fill.</summary>
    public void SetFillColour(Color fillColour)
    {
        EnsureBuilt();
        bar.SetFillColour(fillColour);
    }

    /// <summary>Applies the fill colour and centre label for a weight class.</summary>
    public void SetWeightClass(enumWeightClass weightClass)
    {
        SetFillColour(GetWeightClassColour(weightClass));
        barCenterText.text = GetWeightClassLabel(weightClass);
    }

    private void EnsureBuilt()
    {
        if (bar != null)
        {
            return;
        }

        bar = GetComponent<F_GUI_Bar>();
        // Builds the bar's own parts first, so the text draws on top of them
        bar.SetFill(0f);
        barText = CreateBarText(barTextName, TextAlignmentOptions.MidlineLeft);
        barTextMax = CreateBarText(barTextMaxName, TextAlignmentOptions.MidlineRight);
        barCenterText = CreateBarText(barCenterTextName, TextAlignmentOptions.Midline);
    }

    private TMP_Text CreateBarText(string textName, TextAlignmentOptions alignment)
    {
        TMP_Text createdText = F_Utility_Helper_Gui.CreateText(textName, transform, string.Empty, enumGuiTextStyle.Heading, alignment);
        F_Utility_Helper_Gui.StretchRect(createdText.rectTransform, F_Utility_Config_Gui.cfgGuiSpacingMedium, 0f);
        return createdText;
    }

    // Returns the configured colour for the given weight class.
    private static Color GetWeightClassColour(enumWeightClass weightClass)
    {
        switch (weightClass)
        {
            case enumWeightClass.FreeWeight:
                return F_Utility_Config_Gui.cfgGuiColourWeightFree;
            case enumWeightClass.LightWeight:
                return F_Utility_Config_Gui.cfgGuiColourStatusGood;
            case enumWeightClass.MediumWeight:
                return F_Utility_Config_Gui.cfgGuiColourStatusMedium;
            case enumWeightClass.HeavyWeight:
                return F_Utility_Config_Gui.cfgGuiColourStatusLow;
            case enumWeightClass.TooMuchWeight:
                return F_Utility_Config_Gui.cfgGuiColourStatusCritical;
            default:
                return F_Utility_Config_Gui.cfgGuiColourText;
        }
    }

    // Returns a plain-English label for the given weight class.
    private static string GetWeightClassLabel(enumWeightClass weightClass)
    {
        switch (weightClass)
        {
            case enumWeightClass.FreeWeight:
                return "Weightless";
            case enumWeightClass.LightWeight:
                return "Light Weight";
            case enumWeightClass.MediumWeight:
                return "Medium Weight";
            case enumWeightClass.HeavyWeight:
                return "Heavy Weight";
            case enumWeightClass.TooMuchWeight:
                return "Over Weight";
            default:
                return string.Empty;
        }
    }
}
