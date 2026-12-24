using UnityEngine;
using UnityEngine.UI;

/// <summary>Reusable outlined bar that builds its own fill and is sized by its RectTransform.</summary>
/// <remarks>The base of every progress bar: HUD bars, durability bars, health bars over ents and the loading screen. The references are serialised so that a cloned
/// bar (e.g. on the HUD hotbar) keeps its parts instead of building them twice.</remarks>
[RequireComponent(typeof(F_GUI_Frame))]
public class F_GUI_Bar : MonoBehaviour
{
    [Header("Constants Private")]
    private const string barContentName = "Bar_Content";
    private const string barFillName = "Bar_Fill";

    [Header("Privates")]
    [SerializeField] private RectTransform barContentRect;
    [SerializeField] private Image barFillImage;

    private void Awake()
    {
        EnsureBuilt();
    }

    /// <summary>Sets how much of the bar is filled, from the left.</summary>
    /// <param name="fraction">Filled fraction from 0 to 1.</param>
    public void SetFill(float fraction)
    {
        EnsureBuilt();
        SetSegmentRange(barFillImage, 0f, fraction);
    }

    /// <summary>Sets the colour of the fill.</summary>
    public void SetFillColour(Color fillColour)
    {
        EnsureBuilt();
        barFillImage.color = fillColour;
    }

    /// <summary>Adds an extra coloured section on top of the fill; place it with <see cref="SetSegmentRange"/>.</summary>
    public Image CreateSegment(string segmentName, Color segmentColour)
    {
        EnsureBuilt();
        return AddSegment(segmentName, segmentColour);
    }

    /// <summary>Stretches a bar section between two fractions of the bar's width.</summary>
    public static void SetSegmentRange(Image segment, float fromFraction, float toFraction)
    {
        segment.rectTransform.anchorMin = new Vector2(Mathf.Clamp01(fromFraction), 0f);
        segment.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(toFraction), 1f);
    }

    private void EnsureBuilt()
    {
        if (barContentRect != null)
        {
            return;
        }

        barContentRect = F_Utility_Helper_Gui.CreateRect(barContentName, transform);
        F_Utility_Helper_Gui.StretchRect(barContentRect, GetComponent<F_GUI_Frame>().BorderThickness);
        barContentRect.SetAsFirstSibling();
        barFillImage = AddSegment(barFillName, F_Utility_Config_Gui.cfgGuiColourText);
        SetSegmentRange(barFillImage, 0f, 0f);
    }

    private Image AddSegment(string segmentName, Color segmentColour)
    {
        RectTransform segmentRect = F_Utility_Helper_Gui.CreateRect(segmentName, barContentRect);
        F_Utility_Helper_Gui.StretchRect(segmentRect);
        return F_Utility_Helper_Gui.AddImage(segmentRect, segmentColour, false);
    }
}
