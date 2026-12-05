using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Play menu level list, built in code on the main menu canvas. Lists the selectable Unity scenes followed by every
/// saved JSON level; choosing one records it in F_Logic_LevelSession and starts the loading screen.
/// </summary>
[RequireComponent(typeof(F_GUI_MainMenu))]
public class F_GUI_LevelSelect : MonoBehaviour
{
    [Header("Constants Private")]
    private const string levelSelectTitle = "Select Level";
    private const string levelSelectBackLabel = "Back";
    private const float levelSelectWidth = 480f;
    private const float levelSelectHeight = 620f;
    private const float levelSelectTitleHeight = 60f;
    private const float levelSelectTitleFontSize = 36f;
    private const float levelSelectOptionHeight = 48f;
    private const float levelSelectOptionFontSize = 22f;
    private const float levelSelectSpacing = 6f;
    private const float levelSelectPadding = 12f;
    private const float levelSelectBorderThickness = 2f;
    private const float levelSelectScrollSensitivity = 30f;

    [Header("Privates")]
    private GameObject levelSelectPanel;
    private RectTransform levelSelectListContent;
    private F_GUI_MainMenu levelSelectMainMenu;

    /// <summary>The level select panel, built on first use.</summary>
    public GameObject LevelSelectPanel
    {
        get
        {
            if (levelSelectPanel == null)
            {
                BuildPanel();
            }
            return levelSelectPanel;
        }
    }

    /// <summary>Rebuilds the list so newly saved levels appear.</summary>
    public void RefreshLevelList()
    {
        GameObject panel = LevelSelectPanel;
        for (int childIndex = levelSelectListContent.childCount - 1; childIndex >= 0; childIndex--)
        {
            Destroy(levelSelectListContent.GetChild(childIndex).gameObject);
        }

        foreach (string sceneName in F_Utility_Config_Scenes.cfgSceneSelectableSceneNames)
        {
            string displayName = sceneName.StartsWith(F_Utility_Config_Scenes.cfgSceneDisplayNamePrefix)
                ? sceneName.Substring(F_Utility_Config_Scenes.cfgSceneDisplayNamePrefix.Length)
                : sceneName;
            CreateOption(F_Utility_Helper_Gui.FormatDisplayName(displayName), () => StartGame(() => F_Logic_LevelSession.SelectScene(sceneName)));
        }

        foreach (string levelName in F_Utility_Helper_Level.GetLevelNames())
        {
            CreateOption(levelName, () => StartGame(() => F_Logic_LevelSession.SelectLevel(levelName)));
        }

        panel.transform.SetAsLastSibling();
    }

    private void BuildPanel()
    {
        levelSelectMainMenu = GetComponent<F_GUI_MainMenu>();
        RectTransform panelRect = F_Utility_Helper_Gui.CreateRect("Panel_LevelSelect", transform);
        F_Utility_Helper_Gui.StretchRect(panelRect);
        levelSelectPanel = panelRect.gameObject;

        TMP_Text titleText = F_Utility_Helper_Gui.CreateText("Text_Title", panelRect, levelSelectTitle, levelSelectTitleFontSize, TextAlignmentOptions.Center);
        F_Utility_Helper_Gui.PlaceRect(titleText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, (levelSelectHeight + levelSelectTitleHeight) * 0.5f), new Vector2(levelSelectWidth, levelSelectTitleHeight));
        titleText.rectTransform.pivot = new Vector2(0.5f, 0.5f);

        RectTransform listPanel = F_Utility_Helper_Gui.CreateBorderedPanel("Panel_LevelList", panelRect, levelSelectBorderThickness, out RectTransform listFill);
        F_Utility_Helper_Gui.PlaceRect(listPanel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(levelSelectWidth, levelSelectHeight));

        RectTransform scrollRect = F_Utility_Helper_Gui.CreateVerticalScrollView("LevelList_Scroll", listFill, levelSelectPadding, levelSelectSpacing, levelSelectScrollSensitivity, out levelSelectListContent);
        F_Utility_Helper_Gui.StretchRect(scrollRect);
        scrollRect.offsetMin = new Vector2(0f, levelSelectOptionHeight + levelSelectPadding * 2f);

        Button backButton = F_Utility_Helper_Gui.CreateOptionButton("Button_Back", listFill, levelSelectBackLabel, levelSelectOptionFontSize,
            () => levelSelectMainMenu.ExecuteAction(EnumMainMenuAction.Back));
        F_Utility_Helper_Gui.PlaceRect((RectTransform)backButton.transform, new Vector2(0.5f, 0f), new Vector2(0f, levelSelectPadding),
            new Vector2(levelSelectWidth - levelSelectPadding * 2f, levelSelectOptionHeight));

        levelSelectPanel.SetActive(false);
    }

    private void CreateOption(string optionLabel, UnityEngine.Events.UnityAction onClick)
    {
        Button optionButton = F_Utility_Helper_Gui.CreateOptionButton("Button_Level", levelSelectListContent, optionLabel, levelSelectOptionFontSize, onClick);
        F_Utility_Helper_Gui.SetPreferredHeight(optionButton, levelSelectOptionHeight);
    }

    private static void StartGame(System.Action selectLevel)
    {
        selectLevel();
        SceneManager.LoadScene(F_Utility_Config_Scenes.loadingSceneName, LoadSceneMode.Single);
    }
}
