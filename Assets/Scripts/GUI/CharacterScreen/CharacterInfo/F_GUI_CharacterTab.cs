using TMPro;
using UnityEngine;

/// <summary>Base for the pages of the character info panel. Gives each page a scrolling content area to fill.</summary>
public abstract class F_GUI_CharacterTab : MonoBehaviour
{
    [Header("Constants Private")]
    private const string tabScrollSuffix = "_Scroll";
    private const string tabMessageSuffix = "_Message";

    /// <summary>Creates the page's elements; called once by the panel.</summary>
    public void Build()
    {
        // Scrolled with the mouse wheel only, as a scrollbar would take up space
        RectTransform scrollRect = F_Utility_Helper_Gui.CreateVerticalScrollView(name + tabScrollSuffix, transform, 0f, F_Utility_Config_Gui.cfgGuiSpacingSmall,
            F_Utility_Config_Gui.cfgGuiScrollSensitivity, out RectTransform contentRect);
        F_Utility_Helper_Gui.StretchRect(scrollRect);
        BuildContent(contentRect);
    }

    /// <summary>Updates the page; called every frame while it is shown.</summary>
    /// <param name="playerStats">The player to show.</param>
    public virtual void Refresh(F_PlayerStats playerStats)
    {
    }

    /// <summary>Adds the page's elements to its content area, which stacks them vertically.</summary>
    protected abstract void BuildContent(RectTransform contentRect);

    /// <summary>Adds a line of centred, muted text, e.g. for a page with nothing to show.</summary>
    protected TMP_Text CreateMessage(RectTransform contentRect, string message)
    {
        TMP_Text messageText = F_Utility_Helper_Gui.CreateText(name + tabMessageSuffix, contentRect, message, enumGuiTextStyle.BodyMuted, TextAlignmentOptions.Center);
        F_Utility_Helper_Gui.SetPreferredHeight(messageText, F_Utility_Config_Gui.cfgGuiOptionHeightLarge);
        return messageText;
    }
}
