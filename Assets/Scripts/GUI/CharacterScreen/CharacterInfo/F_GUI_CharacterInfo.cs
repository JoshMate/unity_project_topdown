using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Character screen panel on the left of the screen, with a tab for each value of enumCharacterTab.</summary>
/// <remarks>Builds its own tab buttons and pages, and stays on the last tab used when the screen is reopened.</remarks>
[RequireComponent(typeof(F_GUI_Frame))]
public class F_GUI_CharacterInfo : MonoBehaviour
{
    [Header("Constants Private")]
    private const enumCharacterTab infoTabDefault = enumCharacterTab.Character;
    private const float infoPadding = F_Utility_Config_Gui.cfgGuiSpacingLarge;
    private const float infoTabSpacing = F_Utility_Config_Gui.cfgGuiSpacingSmall;
    private const string infoTabBarName = "CharacterInfo_Tabs";
    private const string infoTabButtonPrefix = "Button_Tab_";
    private const string infoTabPagePrefix = "Tab_";

    [Header("Privates")]
    private readonly Dictionary<enumCharacterTab, Button> infoTabButtons = new Dictionary<enumCharacterTab, Button>();
    private readonly Dictionary<enumCharacterTab, F_GUI_CharacterTab> infoTabPages = new Dictionary<enumCharacterTab, F_GUI_CharacterTab>();
    private enumCharacterTab infoTabSelected;
    private F_PlayerStats infoPlayerStats;

    private void Awake()
    {
        RectTransform tabBarRect = F_Utility_Helper_Gui.CreateRect(infoTabBarName, transform);
        F_Utility_Helper_Gui.PlaceRectTopStretch(tabBarRect, infoPadding, F_Utility_Config_Gui.cfgGuiTabHeight, infoPadding);
        // Tabs share the width equally, so more can be added without changing the layout
        HorizontalLayoutGroup tabBarLayout = tabBarRect.gameObject.AddComponent<HorizontalLayoutGroup>();
        tabBarLayout.spacing = infoTabSpacing;
        tabBarLayout.childControlWidth = true;
        tabBarLayout.childControlHeight = true;

        foreach (enumCharacterTab tab in Enum.GetValues(typeof(enumCharacterTab)))
        {
            CreateTab(tab, tabBarRect);
        }

        SelectTab(infoTabDefault);
    }

    // Runs after stats and buffs have updated, so the page never shows last frame's values
    private void LateUpdate()
    {
        if (infoPlayerStats == null)
        {
            infoPlayerStats = FindFirstObjectByType<F_PlayerStats>();
        }

        if (infoPlayerStats != null)
        {
            infoTabPages[infoTabSelected].Refresh(infoPlayerStats);
        }
    }

    /// <summary>Shows a tab's page and hides the others.</summary>
    /// <param name="tab">The tab to show.</param>
    public void SelectTab(enumCharacterTab tab)
    {
        infoTabSelected = tab;
        foreach (KeyValuePair<enumCharacterTab, F_GUI_CharacterTab> tabPage in infoTabPages)
        {
            bool isSelected = tabPage.Key == tab;
            tabPage.Value.gameObject.SetActive(isSelected);
            F_Utility_Helper_Gui.SetOptionSelected(infoTabButtons[tabPage.Key], isSelected);
        }
    }

    private void CreateTab(enumCharacterTab tab, Transform tabBar)
    {
        string tabName = tab.ToString();
        Button tabButton = F_Utility_Helper_Gui.CreateButton(infoTabButtonPrefix + tabName, tabBar, enumGuiFrameStyle.Option,
            F_Utility_Helper_Gui.FormatDisplayName(tabName), F_Utility_Config_Gui.cfgGuiFontSizeHeading, () => SelectTab(tab));
        // Equal flexible widths from zero, so long labels don't make their tab wider
        LayoutElement tabLayout = tabButton.gameObject.AddComponent<LayoutElement>();
        tabLayout.preferredWidth = 0f;
        tabLayout.flexibleWidth = 1f;
        infoTabButtons.Add(tab, tabButton);

        RectTransform pageRect = F_Utility_Helper_Gui.CreateRect(infoTabPagePrefix + tabName, transform);
        F_Utility_Helper_Gui.StretchRect(pageRect, infoPadding);
        pageRect.offsetMax -= new Vector2(0f, F_Utility_Config_Gui.cfgGuiTabHeight + infoPadding);
        F_GUI_CharacterTab tabPage = AddTabPage(tab, pageRect.gameObject);
        tabPage.Build();
        infoTabPages.Add(tab, tabPage);
    }

    // The page component behind each tab
    private static F_GUI_CharacterTab AddTabPage(enumCharacterTab tab, GameObject pageObject)
    {
        switch (tab)
        {
            case enumCharacterTab.Character: return pageObject.AddComponent<F_GUI_CharacterTab_Stats>();
            case enumCharacterTab.Buffs: return pageObject.AddComponent<F_GUI_CharacterTab_Buffs>();
            case enumCharacterTab.Skills: return pageObject.AddComponent<F_GUI_CharacterTab_Skills>();
            default: throw new ArgumentOutOfRangeException(nameof(tab), tab, "No page is mapped to this character tab.");
        }
    }
}
