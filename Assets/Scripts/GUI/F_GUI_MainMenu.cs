using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Main menu controller. Each entry binds a button to an action, so new options only need a new button and entry.
/// </summary>
public class F_GUI_MainMenu : MonoBehaviour
{
    [Serializable]
    public class MenuEntry
    {
        public Button menuButton;
        public EnumMainMenuAction menuAction;
    }

    [Header("Object Refs")]
    public GameObject menuMainPanel;
    public GameObject menuSettingsPanel;
    // Optional; when missing, Play goes straight to the default gameplay scene
    public F_GUI_LevelSelect menuLevelSelect;

    [Header("Menu Entries")]
    public MenuEntry[] menuEntries;

    private void Awake()
    {
        if (menuLevelSelect == null)
        {
            menuLevelSelect = GetComponent<F_GUI_LevelSelect>();
        }

        foreach (MenuEntry entry in menuEntries)
        {
            if (entry.menuButton == null)
            {
                continue;
            }

            EnumMainMenuAction action = entry.menuAction;
            F_Utility_Helper_Gui.ApplyOptionColours(entry.menuButton);
            entry.menuButton.onClick.AddListener(() => ExecuteAction(action));
        }

        ShowPanel(menuMainPanel);
    }

    /// <summary>
    /// Runs the behaviour for the given menu action.
    /// </summary>
    public void ExecuteAction(EnumMainMenuAction action)
    {
        switch (action)
        {
            case EnumMainMenuAction.Play:
                if (menuLevelSelect != null)
                {
                    menuLevelSelect.RefreshLevelList();
                    ShowPanel(menuLevelSelect.LevelSelectPanel);
                }
                else
                {
                    F_Logic_LevelSession.SelectScene(F_Utility_Config_Scenes.initialGameplaySceneName);
                    SceneManager.LoadScene(F_Utility_Config_Scenes.loadingSceneName, LoadSceneMode.Single);
                }
                break;
            case EnumMainMenuAction.LevelEditor:
                SceneManager.LoadScene(F_Utility_Config_Scenes.levelEditorSceneName, LoadSceneMode.Single);
                break;
            case EnumMainMenuAction.Settings:
                ShowPanel(menuSettingsPanel);
                break;
            case EnumMainMenuAction.Back:
                ShowPanel(menuMainPanel);
                break;
            case EnumMainMenuAction.Quit:
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
                break;
        }
    }

    // Shows one panel and hides the others
    private void ShowPanel(GameObject shownPanel)
    {
        SetPanelActive(menuMainPanel, shownPanel);
        SetPanelActive(menuSettingsPanel, shownPanel);
        if (menuLevelSelect != null)
        {
            SetPanelActive(menuLevelSelect.LevelSelectPanel, shownPanel);
        }
    }

    private static void SetPanelActive(GameObject panel, GameObject shownPanel)
    {
        if (panel != null)
        {
            panel.SetActive(panel == shownPanel);
        }
    }
}
