using UnityEngine;

/// <summary>Opens and closes the character screen: the inventory, character info and container panels.</summary>
public class F_GUI_CharacterScreen_Manager : MonoBehaviour
{
    [Header("Object Refs")]
    public GameObject inventoryObject;
    // Tabbed panel showing the player's stats, buffs and skills
    public F_GUI_CharacterInfo characterInfoPanel;
    // Panel showing the open container's slots; closed whenever the character screen closes
    public F_GUI_Container containerScreen;
    // Hides the HUD elements this screen replaces while it is open
    public F_GUI_HUD_Manager hudManager;

    [Header("Public Checks")]
    public bool isMenuOpen = false;

    /// <summary>Opens the character screen if it is closed, otherwise closes it (and any open container).</summary>
    public void ToggleInventoryScreen()
    {
        if (isMenuOpen)
        {
            CloseInventoryScreen();
        }
        else
        {
            OpenInventoryScreen();
        }
    }

    /// <summary>Shows the character screen.</summary>
    public void OpenInventoryScreen()
    {
        SetScreenVisible(true);
    }

    /// <summary>Hides the character screen and closes any open container.</summary>
    public void CloseInventoryScreen()
    {
        if (containerScreen != null)
        {
            containerScreen.CloseContainer();
        }

        SetScreenVisible(false);
    }

    /// <summary>Opens the character screen (if needed) with the given container's slots shown.</summary>
    /// <param name="container">The container to open.</param>
    public void OpenContainerScreen(F_Ent_Container container)
    {
        if (containerScreen == null || container == null)
        {
            return;
        }

        OpenInventoryScreen();
        containerScreen.OpenContainer(container);
    }

    private void Awake()
    {
        CloseInventoryScreen();
    }

    private void SetScreenVisible(bool isVisible)
    {
        inventoryObject.SetActive(isVisible);
        characterInfoPanel.gameObject.SetActive(isVisible);
        hudManager.SetMenuOpen(isVisible);
        isMenuOpen = isVisible;
    }
}
