using UnityEngine;
using UnityEngine.UI;

/// <summary>A buff's icon in an outlined square coloured by its polarity. Add it to any rect; the square fills that rect.</summary>
public class F_GUI_BuffIcon : MonoBehaviour
{
    [Header("Constants Private")]
    private const float buffIconInset = F_Utility_Config_Gui.cfgGuiSpacingSmall;
    private const string buffIconImageName = "Icon";

    [Header("Privates")]
    private F_GUI_Frame buffIconFrame;
    private Image buffIconImage;

    private void Awake()
    {
        RectTransform squareRect = (RectTransform)transform;
        buffIconFrame = F_Utility_Helper_Gui.AddFrame(squareRect, enumGuiFrameStyle.Panel, false);
        buffIconImage = F_Utility_Helper_Gui.CreateIcon(buffIconImageName, squareRect);
        F_Utility_Helper_Gui.StretchRect(buffIconImage.rectTransform, buffIconInset);
    }

    /// <summary>Shows a buff's icon and polarity colour.</summary>
    /// <param name="buff">The buff to show.</param>
    public void Refresh(F_Buff buff)
    {
        buffIconFrame.SetFillColour(GetPolarityColour(buff.buffPolarity));
        buffIconImage.sprite = buff.buffArtIcon;
        buffIconImage.enabled = buff.buffArtIcon != null;
    }

    private static Color GetPolarityColour(enumBuffPolarity polarity)
    {
        switch (polarity)
        {
            case enumBuffPolarity.Positive: return F_Utility_Config_Gui.cfgGuiColourBuffPositive;
            case enumBuffPolarity.Negative: return F_Utility_Config_Gui.cfgGuiColourBuffNegative;
            default: return F_Utility_Config_Gui.cfgGuiColourBuffNeutral;
        }
    }
}
