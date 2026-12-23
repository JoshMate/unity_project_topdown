using UnityEngine;
using UnityEngine.UI;

/// <summary>A buff's icon on a square coloured by its polarity. Add it to any rect; the square fills that rect.</summary>
public class F_GUI_BuffIcon : MonoBehaviour
{
    [Header("Constants Private")]
    private const float buffIconInset = 4f;
    private const string buffIconImageName = "Icon";

    [Header("Privates")]
    private Image buffIconSquareImage;
    private Image buffIconImage;

    private void Awake()
    {
        RectTransform squareRect = (RectTransform)transform;
        buffIconSquareImage = F_Utility_Helper_Gui.AddImage(squareRect, Color.white, false);

        RectTransform iconRect = F_Utility_Helper_Gui.CreateRect(buffIconImageName, squareRect);
        F_Utility_Helper_Gui.StretchRect(iconRect, buffIconInset);
        buffIconImage = F_Utility_Helper_Gui.AddImage(iconRect, Color.white, false);
        buffIconImage.preserveAspect = true;
    }

    /// <summary>Shows a buff's icon and polarity colour.</summary>
    /// <param name="buff">The buff to show.</param>
    public void Refresh(F_Buff buff)
    {
        buffIconSquareImage.color = GetPolarityColour(buff.buffPolarity);
        buffIconImage.sprite = buff.buffArtIcon;
        buffIconImage.enabled = buff.buffArtIcon != null;
    }

    private static Color GetPolarityColour(enumBuffPolarity polarity)
    {
        switch (polarity)
        {
            case enumBuffPolarity.Positive: return F_Utility_Config_Colours.cfgColourHudBuffPositive;
            case enumBuffPolarity.Negative: return F_Utility_Config_Colours.cfgColourHudBuffNegative;
            default: return F_Utility_Config_Colours.cfgColourHudBuffNeutral;
        }
    }
}
