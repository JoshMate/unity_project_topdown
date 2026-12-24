using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Bottom-right HUD panel showing the selected weapon sprite, loaded / reserve ammo, the ammo type sprite and the weapon name.</summary>
/// <remarks>The panel builds its own hierarchy at runtime in the shared GUI style, so no manual wiring is required.
/// Everything is driven by the selected weapon's configuration (ammo type, capacity, sprite, name).</remarks>
public class F_GUI_HUD_WeaponAmmo : MonoBehaviour
{
    [Header("Constants Private")]
    private const float contentPadding = F_Utility_Config_Gui.cfgGuiSpacingLarge;
    private const float elementSpacing = F_Utility_Config_Gui.cfgGuiSpacingLarge;
    private const float iconSize = F_Utility_Config_Gui.cfgGuiIconSizeLarge;
    private const float nameRowHeight = F_Utility_Config_Gui.cfgGuiHeaderHeight;
    private const float durabilityBarGap = F_Utility_Config_Gui.cfgGuiSpacingTiny;
    private const float panelHeight = contentPadding * 2f + iconSize + elementSpacing + nameRowHeight;
    private const string noWeaponMessage = "No Weapon Equiped";
    private const string ammoSeparator = " / ";
    private static readonly Vector2 anchorTopLeft = new Vector2(0f, 1f);
    private static readonly Vector2 anchorBottomRight = new Vector2(1f, 0f);

    [Header("Object Refs")]
    public F_PlayerHeldWeapon playerHeldWeapon;
    public F_PlayerInventory playerInventory;

    [Header("Art")]
    public Sprite weaponBrokenSprite;

    [Header("Privates")]
    private F_GUI_Durability_Bar durabilityBar;
    private Image brokenOverlayImage;
    private Image weaponIconImage;
    private Image ammoIconImage;
    private TMP_Text ammoCountText;
    private TMP_Text weaponNameText;

    private void Awake()
    {
        BuildPanel();
    }

    private void Update()
    {
        ResolveReferences();
        RefreshDisplay();
    }

    private void ResolveReferences()
    {
        if (playerHeldWeapon == null)
        {
            playerHeldWeapon = FindFirstObjectByType<F_PlayerHeldWeapon>();
        }

        if (playerInventory == null)
        {
            playerInventory = FindFirstObjectByType<F_PlayerInventory>();
        }
    }

    private void RefreshDisplay()
    {
        F_Item_Weapon weapon = playerHeldWeapon != null ? playerHeldWeapon.SelectedWeaponItem : null;
        bool hasWeapon = weapon != null;

        weaponIconImage.gameObject.SetActive(hasWeapon);
        ammoIconImage.gameObject.SetActive(hasWeapon);
        ammoCountText.gameObject.SetActive(hasWeapon);
        weaponNameText.text = hasWeapon ? weapon.itemName : noWeaponMessage;
        durabilityBar.SetDurability(weapon);
        brokenOverlayImage.enabled = hasWeapon && weapon.IsBroken() && weaponBrokenSprite != null;

        if (!hasWeapon)
        {
            return;
        }

        weaponIconImage.sprite = weapon.ItemSprite;
        weaponIconImage.enabled = weapon.ItemSprite != null;

        F_Item_Weapon_Firearm firearm = weapon as F_Item_Weapon_Firearm;
        bool showAmmo = firearm != null && firearm.firearmUsesAmmo;
        ammoCountText.gameObject.SetActive(showAmmo);
        ammoIconImage.gameObject.SetActive(showAmmo);
        if (!showAmmo)
        {
            return;
        }

        int reserveAmmo = firearm.WeaponAmmoItem != null && playerInventory != null
            ? F_Utility_Helper_Inventory.GetItemCountInInventory(playerInventory, firearm.WeaponAmmoItem)
            : 0;
        ammoCountText.text = firearm.CurrentAmmoLoaded + ammoSeparator + reserveAmmo;
        ammoCountText.color = firearm.CurrentAmmoLoaded <= 0 ? F_Utility_Config_Gui.cfgGuiColourTextNegative : F_Utility_Config_Gui.cfgGuiColourText;

        Sprite ammoSprite = firearm.WeaponAmmoItem != null ? firearm.WeaponAmmoItem.ItemSprite : null;
        ammoIconImage.sprite = ammoSprite;
        ammoIconImage.enabled = ammoSprite != null;
    }

    private void BuildPanel()
    {
        RectTransform panelRect = GetComponent<RectTransform>();
        float screenEdge = F_Utility_Config_Gui.cfgGuiSpacingScreenEdge;
        F_Utility_Helper_Gui.PlaceRect(panelRect, anchorBottomRight, new Vector2(-screenEdge, screenEdge),
            new Vector2(F_Utility_Config_Gui.cfgGuiWeaponPanelWidth, panelHeight));
        F_Utility_Helper_Gui.AddFrame(panelRect, enumGuiFrameStyle.Panel, false);

        RectTransform contentRect = F_Utility_Helper_Gui.CreateRect("WeaponAmmo_Content", panelRect);
        F_Utility_Helper_Gui.StretchRect(contentRect, contentPadding);

        weaponIconImage = F_Utility_Helper_Gui.CreateIcon("WeaponAmmo_WeaponIcon", contentRect);
        F_Utility_Helper_Gui.PlaceRect(weaponIconImage.rectTransform, anchorTopLeft, Vector2.zero, Vector2.one * iconSize);

        brokenOverlayImage = F_Utility_Helper_Gui.CreateIcon("WeaponAmmo_BrokenOverlay", weaponIconImage.transform, weaponBrokenSprite);
        F_Utility_Helper_Gui.AnchorRectToSpriteArea(brokenOverlayImage.rectTransform, weaponBrokenSprite);
        brokenOverlayImage.enabled = false;

        durabilityBar = F_GUI_Durability_Bar.Create("WeaponAmmo_DurabilityBar", contentRect);
        F_Utility_Helper_Gui.PlaceRect((RectTransform)durabilityBar.transform, anchorTopLeft,
            new Vector2(0f, -(iconSize + durabilityBarGap)), new Vector2(iconSize, F_Utility_Config_Gui.cfgGuiBarHeightSmall));
        durabilityBar.Hide();

        ammoIconImage = F_Utility_Helper_Gui.CreateIcon("WeaponAmmo_AmmoIcon", contentRect);
        F_Utility_Helper_Gui.PlaceRect(ammoIconImage.rectTransform, Vector2.one, Vector2.zero, Vector2.one * iconSize);

        ammoCountText = F_Utility_Helper_Gui.CreateText("WeaponAmmo_CountLabel", contentRect, string.Empty, enumGuiTextStyle.Title, TextAlignmentOptions.Center);
        F_Utility_Helper_Gui.PlaceRectTopStretch(ammoCountText.rectTransform, 0f, iconSize, iconSize + elementSpacing);
        ammoCountText.enableAutoSizing = true;
        ammoCountText.fontSizeMax = F_Utility_Config_Gui.cfgGuiFontSizeTitle;
        ammoCountText.fontSizeMin = F_Utility_Config_Gui.cfgGuiFontSizeHeading;

        weaponNameText = F_Utility_Helper_Gui.CreateText("WeaponAmmo_NameLabel", contentRect, string.Empty, enumGuiTextStyle.Heading, TextAlignmentOptions.MidlineLeft);
        F_Utility_Helper_Gui.PlaceRectBottomStretch(weaponNameText.rectTransform, 0f, nameRowHeight, 0f);
    }
}
