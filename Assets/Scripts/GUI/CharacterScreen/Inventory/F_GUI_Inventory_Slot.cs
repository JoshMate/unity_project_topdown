using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class F_GUI_Inventory_Slot : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Constants Private")]
    private const int firstHotkeySlotIndex = 1;
    private const float hotkeyLabelWidth = 28f;
    private const float hotkeyLabelHeight = 22f;
    private const float slotContentPadding = F_Utility_Config_Gui.cfgGuiSpacingSmall;
    private const float mirrorHotkeyLabelGap = F_Utility_Config_Gui.cfgGuiSpacingTiny;

    [Header("Object Refs")]
    public F_Item slotItemObj;
    public F_Logic_Cursor cursorObj;
    public F_GUI_Frame slotDrawFrameObj;
    public Image slotDrawItemObj;
    public TMP_Text slotItemCountText;

    [Header("Art")]
    public Sprite slotIconLocked;
    // Shown while the slot is empty; leave blank for a plain slot
    public Sprite slotIconPlaceHolder;
    public Sprite slotBrokenSprite;

    [Header("Durability GUI")]
    public F_GUI_Durability_Bar durabilityBar;
    public Image durabilityBrokenOverlay;

    [Header("Stats")]
    public enumSlotType slotType;

    [Header("InventorySlotFlags")]
    public bool isSlotLocked;
    public bool isSlotHovered;

    [Header("Mirror")]
    // When set, this slot is a non-interactive display copy of the source slot (e.g. the HUD hotbar)
    public F_GUI_Inventory_Slot slotMirrorSource;

    [Header("Privates")]
    [SerializeField] private TMP_Text slotHotkeyText;
    private CanvasGroup slotCanvasGroup;
    [SerializeField] private enumInventorySlotHotkeyGroup slotHotkeyGroup;
    [SerializeField] private int slotHotkeyIndex = -1;
    private bool slotContainerTakeOnly;
    private F_Logic_Controls controlsObj;

    /// <summary>Handles cursor item movement, Alt-click quick transfers, stack merging, compatible slot swaps, and the right-click context menu.</summary>
    public void OnPointerClick(PointerEventData eventData)
    {
        if (isSlotLocked || cursorObj == null || IsMirrorSlot())
        {
            return;
        }

        if (eventData.button == PointerEventData.InputButton.Right)
        {
            ShowItemContextMenu(eventData);
            return;
        }

        if (eventData.button == PointerEventData.InputButton.Left &&
            slotItemObj != null &&
            cursorObj.controls != null &&
            cursorObj.controls.IsAltModifierHeld() &&
            TryQuickTransfer())
        {
            return;
        }

        if (slotContainerTakeOnly && cursorObj.cursorHeldItemObj != null)
        {
            return;
        }

        bool isRepeatSinglePickup = cursorObj.cursorModifierPickupSlot == this &&
                                    cursorObj.controls != null && cursorObj.controls.IsControlModifierHeld();
        if (isRepeatSinglePickup && cursorObj.cursorHeldItemObj != null &&
            F_Utility_Helper_Inventory.TryTakeOneFromSlotToCursorStack(this, cursorObj))
        {
            SetSlotLocked(slotContainerTakeOnly && slotItemObj == null);
            return;
        }

        cursorObj.cursorModifierPickupSlot = null;
        if (cursorObj.cursorHeldItemObj != null)
        {
            F_Item heldItem = cursorObj.cursorHeldItemObj;
            F_PlayerInventory playerInventory = cursorObj.playerController != null
                ? cursorObj.playerController.playerInventory
                : null;
            bool isContainerSlot = playerInventory != null &&
                                   playerInventory.invSlotContainer != null &&
                                   playerInventory.invSlotContainer.Contains(this);
            int placeCount = F_Utility_Helper_Inventory.GetModifierTransferCount(cursorObj.controls, heldItem.itemCount);

            if (!F_Utility_Helper_Inventory.CheckIfItemTypeMatchesSlotType(this, heldItem))
            {
                Debug.Log("The held item type does not fit in that slot!");
            }
            else if (placeCount < heldItem.itemCount)
            {
                bool placedPartialStack = F_Utility_Helper_Inventory.TryPlacePartialCursorStack(this, cursorObj, placeCount);
                if (placedPartialStack)
                {
                    if (isContainerSlot)
                    {
                        F_Utility_Helper_Inventory.PlayDropSound(heldItem);
                    }
                    else
                    {
                        F_Utility_Helper_Inventory.PlayPickupSound(heldItem);
                    }
                }
            }
            else if (TryMergeHeldItemStack())
            {
                if (isContainerSlot)
                {
                    F_Utility_Helper_Inventory.PlayDropSound(heldItem);
                }
                else
                {
                    F_Utility_Helper_Inventory.PlayPickupSound(heldItem);
                }
            }
            else
            {
                (cursorObj.cursorHeldItemObj, slotItemObj) = (slotItemObj, cursorObj.cursorHeldItemObj);
                if (isContainerSlot)
                {
                    F_Utility_Helper_Inventory.PlayDropSound(heldItem);
                }
                else
                {
                    F_Utility_Helper_Inventory.PlayPickupSound(heldItem);
                }

                F_Utility_Helper_Inventory.PlayPickupSound(cursorObj.cursorHeldItemObj);
            }
        }
        else if (slotItemObj != null)
        {
            int takeCount = F_Utility_Helper_Inventory.GetModifierTransferCount(cursorObj.controls, slotItemObj.itemCount);
            if (takeCount >= slotItemObj.itemCount || !F_Utility_Helper_Inventory.TrySplitSlotStackToCursor(this, cursorObj, takeCount))
            {
                (cursorObj.cursorHeldItemObj, slotItemObj) = (slotItemObj, cursorObj.cursorHeldItemObj);
                F_Utility_Helper_Inventory.PlayPickupSound(cursorObj.cursorHeldItemObj);
            }
            else if (cursorObj.controls != null && cursorObj.controls.IsControlModifierHeld())
            {
                cursorObj.cursorModifierPickupSlot = this;
            }
        }

        SetSlotLocked(slotContainerTakeOnly && slotItemObj == null);
    }

    /// <summary>Performs the slot's Alt-click quick transfer or drop behaviour.</summary>
    /// <returns>True when the quick-transfer action was handled.</returns>
    public bool TryQuickTransfer()
    {
        if (isSlotLocked || slotItemObj == null || cursorObj == null)
        {
            return false;
        }

        F_PlayerController playerController = cursorObj.playerController;
        F_PlayerInventory playerInventory = playerController != null
            ? playerController.playerInventory
            : null;
        F_GUI_CharacterScreen_Manager screenManager = playerController != null
            ? playerController.characterScreenManager
            : null;

        if (playerInventory == null || screenManager == null || !screenManager.isMenuOpen)
        {
            return false;
        }

        bool isContainerSlot = playerInventory.invSlotContainer != null &&
                               playerInventory.invSlotContainer.Contains(this);
        if (isContainerSlot)
        {
            F_Utility_Helper_Inventory.MoveItemFromContainerToInventory(
                slotItemObj,
                this,
                playerInventory);
        }
        else
        {
            F_Utility_Helper_Inventory.MoveItemToContainerOrDrop(
                slotItemObj,
                this,
                playerInventory,
                screenManager.containerScreen);
        }

        SetSlotLocked(slotContainerTakeOnly && slotItemObj == null);
        return true;
    }


    /// <summary>Opens the shared item context menu with the actions exposed by this slot's item.</summary>
    private void ShowItemContextMenu(PointerEventData eventData)
    {
        if (slotItemObj == null || cursorObj == null || cursorObj.itemContextMenu == null)
        {
            return;
        }

        F_PlayerInventory playerInventory = cursorObj.playerController != null
            ? cursorObj.playerController.playerInventory
            : null;
        cursorObj.itemContextMenu.Show(slotItemObj, eventData.position, playerInventory);
    }

    private bool TryMergeHeldItemStack()
    {
        F_Item heldItem = cursorObj.cursorHeldItemObj;
        int transferredCount = F_Utility_Helper_Inventory.MergeItemStacks(heldItem, slotItemObj);
        if (transferredCount <= 0)
        {
            return false;
        }

        if (heldItem.itemCount == 0)
        {
            F_PlayerInventory playerInventory = cursorObj.playerController != null
                ? cursorObj.playerController.playerInventory
                : null;
            F_Utility_Helper_Inventory.RemoveItemFromInventory(heldItem, playerInventory);
            cursorObj.cursorHeldItemObj = null;
        }

        return true;
    }

    /// <summary>Marks this slot as hovered by the pointer.</summary>
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!isSlotLocked && !IsMirrorSlot())
        {
            isSlotHovered = true;
        }
    }

    /// <summary>Turns this slot into a non-interactive display that mirrors the source slot's item, lock state and hotkey, with the key hint centred above it.</summary>
    /// <param name="sourceSlot">The real inventory slot to mirror.</param>
    public void ConfigureAsMirror(F_GUI_Inventory_Slot sourceSlot)
    {
        slotMirrorSource = sourceSlot;
        isSlotHovered = false;

        foreach (Collider slotCollider in GetComponentsInChildren<Collider>(true))
        {
            slotCollider.enabled = false;
        }

        if (HasHotkeyBinding() && slotHotkeyText == null)
        {
            CreateSlotHotkeyHint();
        }

        if (slotHotkeyText != null)
        {
            RectTransform keyHintRect = slotHotkeyText.rectTransform;
            keyHintRect.anchorMin = new Vector2(0f, 1f);
            keyHintRect.anchorMax = Vector2.one;
            keyHintRect.pivot = new Vector2(0.5f, 0f);
            keyHintRect.offsetMin = new Vector2(0f, mirrorHotkeyLabelGap);
            keyHintRect.offsetMax = new Vector2(0f, mirrorHotkeyLabelGap + hotkeyLabelHeight);
            slotHotkeyText.alignment = TextAlignmentOptions.Bottom;
        }

        SyncFromMirrorSource();
        ApplySlotLockState();
    }

    /// <summary>Returns true when this slot is a display-only mirror of another slot.</summary>
    public bool IsMirrorSlot()
    {
        return slotMirrorSource != null;
    }

    private void SyncFromMirrorSource()
    {
        if (!IsMirrorSlot())
        {
            return;
        }

        slotItemObj = slotMirrorSource.slotItemObj;
        isSlotLocked = slotMirrorSource.isSlotLocked;
    }

    /// <summary>Clears the hover state when the pointer leaves this slot.</summary>
    public void OnPointerExit(PointerEventData eventData)
    {
        isSlotHovered = false;
    }

    /// <summary>Sets whether this slot is locked and immediately updates its input, border, and icon state.</summary>
    /// <param name="locked">True to prevent interaction with the slot.</param>
    public void SetSlotLocked(bool locked)
    {
        if (isSlotLocked == locked)
        {
            return;
        }

        isSlotLocked = locked;
        ApplySlotLockState();
        DrawSlotIcon();
    }

    /// <summary>Configures this container slot to allow taking items but prevent placing items when take-only is enabled.</summary>
    /// <param name="takeOnly">True to prevent items being placed into the slot.</param>
    public void SetContainerTakeOnly(bool takeOnly)
    {
        slotContainerTakeOnly = takeOnly;
        SetSlotLocked(takeOnly && slotItemObj == null);
    }

    private void ApplySlotLockState()
    {
        if (isSlotLocked)
        {
            isSlotHovered = false;
        }

        if (slotCanvasGroup != null)
        {
            bool canInteract = !isSlotLocked && !IsMirrorSlot();
            slotCanvasGroup.interactable = canInteract;
            slotCanvasGroup.blocksRaycasts = canInteract;
        }

        slotDrawFrameObj.SetBorderVisible(!isSlotLocked);
    }

    private void OnDisable()
    {
        isSlotHovered = false;
    }

    private void Awake()
    {
        slotCanvasGroup = GetComponent<CanvasGroup>();
        if (slotCanvasGroup == null)
        {
            slotCanvasGroup = gameObject.AddComponent<CanvasGroup>();
        }

        ApplySlotLockState();

        CreateDurabilityGui();
        ApplySlotTextStyle(slotItemCountText);

        if (HasHotkeyBinding() && slotHotkeyText == null)
        {
            CreateSlotHotkeyHint();
        }
    }

    private bool HasHotkeyBinding()
    {
        return slotHotkeyGroup != enumInventorySlotHotkeyGroup.None && slotHotkeyIndex >= firstHotkeySlotIndex;
    }

    private void CreateSlotHotkeyHint()
    {
        slotHotkeyText = F_Utility_Helper_Gui.CreateText("Slot_KeyHint", transform, string.Empty, enumGuiTextStyle.Body, TextAlignmentOptions.BottomLeft);
        F_Utility_Helper_Gui.PlaceRect(slotHotkeyText.rectTransform, Vector2.zero, Vector2.one * slotContentPadding, new Vector2(hotkeyLabelWidth, hotkeyLabelHeight));
        ApplySlotTextStyle(slotHotkeyText);
    }

    // Small bold text that shrinks to fit its corner of the slot
    private static void ApplySlotTextStyle(TMP_Text slotText)
    {
        F_Utility_Helper_Gui.ApplyTextStyle(slotText, enumGuiTextStyle.Body);
        slotText.fontStyle = FontStyles.Bold;
        slotText.overflowMode = TextOverflowModes.Overflow;
        slotText.enableAutoSizing = true;
        slotText.fontSizeMin = F_Utility_Config_Gui.cfgGuiFontSizeMin;
        slotText.fontSizeMax = F_Utility_Config_Gui.cfgGuiFontSizeBody;
    }

    private void DrawSlotIcon()
    {
        if (slotDrawItemObj == null)
        {
            return;
        }

        Sprite slotIconToDraw = isSlotLocked
            ? slotIconLocked
            : slotItemObj != null ? slotItemObj.ItemSprite : slotIconPlaceHolder;

        slotDrawItemObj.sprite = slotIconToDraw;
        slotDrawItemObj.enabled = slotIconToDraw != null;
        slotDrawItemObj.preserveAspect = true;
        slotDrawItemObj.rectTransform.localScale = Vector3.one;
    }

    // Hover takes priority so the slot under the pointer stays readable while compatible slots are highlighted
    private Color GetSlotBorderColour()
    {
        if (isSlotHovered)
        {
            return F_Utility_Config_Gui.cfgGuiColourSlotBorderHovered;
        }

        return CanAcceptCursorHeldItem()
            ? F_Utility_Config_Gui.cfgGuiColourSlotBorderCompatible
            : F_Utility_Config_Gui.cfgGuiColourSlotBorderDefault;
    }

    /// <summary>Returns true when this is an equipment slot that accepts the item currently held on the cursor.</summary>
    public bool CanAcceptCursorHeldItem()
    {
        return IsEquipmentSlot() &&
               cursorObj != null &&
               cursorObj.cursorHeldItemObj != null &&
               F_Utility_Helper_Inventory.CheckIfItemTypeMatchesSlotType(this, cursorObj.cursorHeldItemObj);
    }

    /// <summary>Returns true for typed equipment slots; general inventory and container slots accept any item.</summary>
    public bool IsEquipmentSlot()
    {
        return slotType != enumSlotType.MiscAny;
    }

    private void UpdateSlotHotkeyHint()
    {
        if (slotHotkeyText == null)
        {
            return;
        }

        if (controlsObj == null)
        {
            F_Logic_GameManager gameManager = FindFirstObjectByType<F_Logic_GameManager>();
            if (gameManager != null)
            {
                controlsObj = gameManager.controlsObject;
            }
        }

        string keyHint = isSlotLocked || controlsObj == null
            ? string.Empty
            : controlsObj.GetSlotKeyDisplayName(slotHotkeyGroup, slotHotkeyIndex);
        if (slotHotkeyText.text != keyHint)
        {
            slotHotkeyText.text = keyHint;
        }
    }

    private void CreateDurabilityGui()
    {
        if (durabilityBrokenOverlay == null)
        {
            durabilityBrokenOverlay = F_Utility_Helper_Gui.CreateIcon("Slot_BrokenOverlay", transform, slotBrokenSprite);
            F_Utility_Helper_Gui.AnchorRectToSpriteArea(durabilityBrokenOverlay.rectTransform, slotBrokenSprite);
            durabilityBrokenOverlay.enabled = false;
        }

        if (durabilityBar == null)
        {
            durabilityBar = F_GUI_Durability_Bar.Create("Slot_DurabilityBar", transform);
            F_Utility_Helper_Gui.PlaceRectBottomStretch((RectTransform)durabilityBar.transform, slotContentPadding,
                F_Utility_Config_Gui.cfgGuiBarHeightSmall, slotContentPadding);
            durabilityBar.Hide();
        }

        if (slotDrawItemObj != null && slotDrawItemObj.transform.parent == transform)
        {
            int itemSiblingIndex = slotDrawItemObj.transform.GetSiblingIndex();
            durabilityBrokenOverlay.transform.SetSiblingIndex(itemSiblingIndex + 1);
            durabilityBar.transform.SetSiblingIndex(itemSiblingIndex + 2);
        }
    }

    private void UpdateDurabilityGui()
    {
        F_Item_Weapon weapon = isSlotLocked ? null : slotItemObj as F_Item_Weapon;
        if (durabilityBar != null)
        {
            durabilityBar.SetDurability(weapon);
        }

        if (durabilityBrokenOverlay != null)
        {
            durabilityBrokenOverlay.enabled = weapon != null && weapon.IsBroken() && slotBrokenSprite != null;
        }
    }

    private void Update()
    {
        SyncFromMirrorSource();
        ApplySlotLockState();
        slotDrawFrameObj.SetBorderColour(GetSlotBorderColour());

        DrawSlotIcon();
        UpdateSlotHotkeyHint();
        UpdateDurabilityGui();

        if (slotItemCountText != null)
        {
            slotItemCountText.text = isSlotLocked || slotItemObj == null || slotItemObj.itemCount == 1
                ? string.Empty
                : slotItemObj.itemCount.ToString();
        }
    }
}
