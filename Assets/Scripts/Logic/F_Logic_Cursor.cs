using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public class F_Logic_Cursor : MonoBehaviour
{
    [Header("Object Refs")]
    public F_Item cursorHeldItemObj;
    public F_PlayerController playerController;
    public F_GUI_CharacterScreen_Manager characterScreenManager;
    public Camera playerCamera;
    public F_Logic_Controls controls;
    public SpriteRenderer cursorRendererPointer;
    public SpriteRenderer cursorRendererItem;
    public Transform cursorTransformPointer;
    public Transform cursorTransformItem;
    public TMP_Text  cursorText;
    public F_GUI_ItemTooltip itemTooltip;
    public F_GUI_ItemContextMenu itemContextMenu;
    public F_GUI_Inventory_Slot cursorModifierPickupSlot;

    [Header("Art")]
    public Sprite cursorSpritePointer;
    public Sprite cursorSpriteAim;
    public Sprite cursorSpriteReload;
    public Sprite cursorSpriteOkay;
    public Sprite cursorSpriteDeploy;
    // Shown briefly when a shot is stopped because the gun is obstructed
    public Sprite cursorSpriteBlocked;

    [Header("Stats")]
    private float cursorPlaceMaxDistance = 2.5f;

    [Header("Constants Private")]
    private const float cfgCursorHeldCountScale = 1f;
    private const float cfgCursorHeldCountFontSize = 2f;
    // Seconds the blocked cursor is shown after an obstructed fire attempt
    private const float cfgCursorBlockedDisplayDuration = 0.5f;

    [Header("Privates")]
    private readonly Vector2 cursorHeldItemPadding = new Vector2(0.02f, -0.02f);
    private readonly Vector2 cursorHeldCountPadding = new Vector2(-0.02f, 0.02f);
    private readonly Vector2 cursorHeldCountBoxSize = new Vector2(1f, 1f);
    private readonly List<Collider2D> cursorHoverResults = new List<Collider2D>();
    private TextMeshPro cursorHeldCountText;
    private Vector2 mousePosition;
    private GameObject cursorHoveredObject;
    // Container under the cursor within interact range; outlined and opened by the interact key
    private F_Ent_Container cursorHoveredContainer;
    // World item under the cursor within interact range; outlined like a usable container
    private F_Item cursorHoveredItem;
    private F_GUI_Inventory_Slot cursorHoveredInventorySlot;

    /// <summary>The furthest distance from the player at which items can be picked up or placed and containers opened.</summary>
    public float CursorInteractMaxDistance => cursorPlaceMaxDistance;



    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        // Hide OS hardware cursor
        Cursor.visible = false;

        // Hide Cursor Text on start
        cursorText.text = "";
        cursorText.color = F_Utility_Config_Gui.cfgGuiColourText;

        CreateWeaponCrosshair();
    }

    // Builds the weapon spread crosshair as a child of the pointer so it follows the cursor
    private void CreateWeaponCrosshair()
    {
        GameObject crosshairObject = new GameObject("Cursor_WeaponCrosshair");
        crosshairObject.transform.SetParent(cursorTransformPointer, false);

        F_Logic_CursorCrosshair crosshair = crosshairObject.AddComponent<F_Logic_CursorCrosshair>();
        crosshair.playerHeldWeapon = playerController != null ? playerController.playerHeldWeapon : null;
        crosshair.playerItemUse = playerController != null ? playerController.PlayerItemUse : null;
        crosshair.characterScreenManager = characterScreenManager;
        crosshair.sortingReferenceRenderer = cursorRendererPointer;
    }

    // Update is called once per frame
    void Update()
    {
        CursorTypeSelection();
        CursorItemDisplay();
        processInputs();
        RayCastCursorToGetHoveredElement();
        ProcessInteractInput();
        CursorDropHeldItemWhenMenuClosed();
    }

    void OnTriggerEnter(Collider otherCollider)
    {
        // Store the Game Object of what ever the mouse is hovering over now
        cursorHoveredObject = otherCollider.gameObject;
    }

    void RayCastCursorToGetHoveredElement()
    {
        F_Item hoveredItem = null;
        cursorHoveredInventorySlot = null;
        Vector2 pointerScreenPosition = controls.GetMouseScreenPosition();
        itemContextMenu?.CloseIfPointerMovedAway(pointerScreenPosition);

        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            PointerEventData pointerData = new PointerEventData(EventSystem.current)
            {
                position = pointerScreenPosition
            };

            List<RaycastResult> raycastResults = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointerData, raycastResults);

            F_Buff_Active hoveredBuff = null;
            F_GUI_TooltipTrigger hoveredTrigger = null;
            for (int resultIndex = 0; resultIndex < raycastResults.Count; resultIndex++)
            {
                F_GUI_HUD_Buff_Square hoveredBuffSquare = raycastResults[resultIndex].gameObject.GetComponentInParent<F_GUI_HUD_Buff_Square>();
                if (hoveredBuffSquare != null)
                {
                    hoveredBuff = hoveredBuffSquare.ShownBuff;
                    break;
                }

                hoveredTrigger = raycastResults[resultIndex].gameObject.GetComponentInParent<F_GUI_TooltipTrigger>();
                if (hoveredTrigger != null)
                {
                    break;
                }

                F_GUI_Inventory_Slot hoveredSlot = raycastResults[resultIndex].gameObject.GetComponentInParent<F_GUI_Inventory_Slot>();
                if (hoveredSlot == null)
                {
                    continue;
                }

                cursorHoveredInventorySlot = hoveredSlot;
                hoveredItem = hoveredSlot.slotItemObj;
                break;
            }

            cursorHoveredObject = null;
            SetHoveredContainer(null);
            SetHoveredItem(null);
            cursorText.text = string.Empty;
            UpdateItemTooltip(hoveredItem, hoveredBuff, hoveredTrigger, pointerScreenPosition);
            return;
        }

        // Check everything under the pointer: items take priority, otherwise a container in range can be used
        F_Ent_Container hoveredContainer = null;
        Collider2D firstHoveredCollider = null;
        cursorHoverResults.Clear();
        Physics2D.OverlapPoint(mousePosition, ContactFilter2D.noFilter, cursorHoverResults);
        foreach (Collider2D hoverCollider in cursorHoverResults)
        {
            if (hoverCollider == null)
            {
                continue;
            }

            if (firstHoveredCollider == null)
            {
                firstHoveredCollider = hoverCollider;
            }

            if (hoveredItem == null)
            {
                hoveredItem = hoverCollider.GetComponentInParent<F_Item>();
            }

            if (hoveredContainer == null)
            {
                hoveredContainer = hoverCollider.GetComponentInParent<F_Ent_Container>();
            }
        }

        cursorHoveredObject = hoveredItem != null
            ? hoveredItem.gameObject
            : firstHoveredCollider != null ? firstHoveredCollider.gameObject : null;

        bool canOutlineItem = hoveredItem != null && hoveredItem != cursorHeldItemObj &&
                              !hoveredItem.IsInInventorySlot && IsWithinInteractRange(hoveredItem.transform.position);
        SetHoveredItem(canOutlineItem ? hoveredItem : null);

        bool canUseContainer = hoveredItem == null && hoveredContainer != null && !hoveredContainer.IsDead &&
                               IsWithinInteractRange(hoveredContainer.transform.position);
        SetHoveredContainer(canUseContainer ? hoveredContainer : null);

        if (characterScreenManager.isMenuOpen)
        {
            cursorText.text = string.Empty;
        }
        else if (hoveredItem != null)
        {
            cursorText.transform.position = mousePosition + new Vector2(0.5f, -1.2f);
            cursorText.text = hoveredItem.itemName;
        }
        else
        {
            cursorText.text = string.Empty;
        }

        UpdateItemTooltip(hoveredItem, null, null, pointerScreenPosition);
    }

    private void UpdateItemTooltip(F_Item hoveredItem, F_Buff_Active hoveredBuff, F_GUI_TooltipTrigger hoveredTrigger, Vector2 pointerScreenPosition)
    {
        if (itemContextMenu != null && itemContextMenu.IsOpen)
        {
            itemTooltip.Hide();
            return;
        }

        if (characterScreenManager.isMenuOpen && hoveredBuff != null)
        {
            itemTooltip.Show(hoveredBuff, pointerScreenPosition);
        }
        else if (characterScreenManager.isMenuOpen && hoveredTrigger != null)
        {
            itemTooltip.Show(hoveredTrigger, pointerScreenPosition);
        }
        else if (characterScreenManager.isMenuOpen && hoveredItem != null)
        {
            itemTooltip.Show(hoveredItem, pointerScreenPosition);
        }
        else
        {
            itemTooltip.Hide();
        }
    }

    void processInputs()
    {
        // Handle Cursor Pos
        mousePosition = playerCamera.ScreenToWorldPoint(controls.GetMouseScreenPosition());

        cursorTransformPointer.position = mousePosition;

        // Left Click Controls
        if (controls.IsPrimaryActionPressed() && characterScreenManager.isMenuOpen)
        {
            // Drop held cursor item on the floor at mouse position when no GUI element is in the way.
            if (cursorHeldItemObj != null && !EventSystem.current.IsPointerOverGameObject())
            {
                CursorDropItemAtLocation();
            }

            if (cursorHoveredObject != null)
            {
                F_Item hoveredItem = cursorHoveredObject.GetComponent<F_Item>();
                if (hoveredItem != null)
                {
                    float distanceToPlayer = Vector2.Distance(hoveredItem.transform.position, playerController.transform.position);
                    if (distanceToPlayer <= cursorPlaceMaxDistance)
                    {
                        F_Utility_Helper_Inventory.MoveItemToInventory(hoveredItem, this);
                    }
                }
            }
        }
    }

    private void ProcessInteractInput()
    {
        if (!controls.IsInteractPressed())
        {
            return;
        }

        if (cursorHoveredInventorySlot != null)
        {
            cursorHoveredInventorySlot.TryQuickTransfer();
            return;
        }

        if (cursorHoveredContainer != null)
        {
            characterScreenManager.OpenContainerScreen(cursorHoveredContainer);
            return;
        }

        F_Item hoveredItem = cursorHoveredItem;
        if (hoveredItem == null || !IsWithinInteractRange(hoveredItem.transform.position))
        {
            return;
        }

        if (F_Utility_Helper_Inventory.MoveItemToInventory(hoveredItem, playerController.playerInventory))
        {
            cursorHoveredObject = null;
            SetHoveredItem(null);
        }
    }

    // Whether a world position is close enough to the player to interact with
    private bool IsWithinInteractRange(Vector2 worldPosition)
    {
        return playerController != null &&
               Vector2.Distance(worldPosition, playerController.transform.position) <= cursorPlaceMaxDistance;
    }

    // Moves the hover outline from the previously hovered container to the new one (null clears it)
    private void SetHoveredContainer(F_Ent_Container hoveredContainer)
    {
        if (hoveredContainer == cursorHoveredContainer)
        {
            return;
        }

        if (cursorHoveredContainer != null)
        {
            F_Utility_Helper_Outline.SetOutlineVisible(cursorHoveredContainer.gameObject, false);
        }

        cursorHoveredContainer = hoveredContainer;
        if (cursorHoveredContainer != null)
        {
            F_Utility_Helper_Outline.SetOutlineVisible(cursorHoveredContainer.gameObject, true);
        }
    }

    // Moves the hover outline from the previously hovered world item to the new one (null clears it)
    private void SetHoveredItem(F_Item hoveredItem)
    {
        if (hoveredItem == cursorHoveredItem)
        {
            return;
        }

        if (cursorHoveredItem != null)
        {
            F_Utility_Helper_Outline.SetOutlineVisible(cursorHoveredItem.gameObject, false);
        }

        cursorHoveredItem = hoveredItem;
        if (cursorHoveredItem != null)
        {
            F_Utility_Helper_Outline.SetOutlineVisible(cursorHoveredItem.gameObject, true);
        }
    }


    void CursorTypeSelection()
    {
        // Busy hands show the blocked cursor whether or not the inventory is open
        bool isUsingItem = playerController != null && playerController.PlayerItemUse.IsUsingItem;
        if (isUsingItem && cursorSpriteBlocked != null)
        {
            cursorRendererPointer.sprite = cursorSpriteBlocked;
            return;
        }

        if (characterScreenManager.isMenuOpen == true)
        {
            cursorRendererPointer.sprite = cursorSpritePointer;
        }
        if (characterScreenManager.isMenuOpen == false)
        {
            F_PlayerHeldWeapon playerHeldWeapon = playerController != null ? playerController.playerHeldWeapon : null;
            F_Item_Weapon heldWeapon = playerHeldWeapon != null ? playerHeldWeapon.SelectedWeaponItem : null;
            F_Item_Weapon_Firearm heldFirearm = heldWeapon as F_Item_Weapon_Firearm;
            bool isReloading = heldFirearm != null && heldFirearm.IsReloading && cursorSpriteReload != null;
            bool isDeploying = heldWeapon != null && heldWeapon.IsDeploying;
            bool isFinishingReload = heldFirearm != null && heldFirearm.IsFinishingReload && cursorSpriteOkay != null;
            bool isFireBlocked = playerHeldWeapon != null && cursorSpriteBlocked != null &&
                                 Time.time < playerHeldWeapon.LastFireObstructedTime + cfgCursorBlockedDisplayDuration;
            if (isFireBlocked)
            {
                cursorRendererPointer.sprite = cursorSpriteBlocked;
            }
            else if (isDeploying)
            {
                cursorRendererPointer.sprite = cursorSpriteReload != null ? cursorSpriteReload : cursorSpriteDeploy;
            }
            else if (isFinishingReload)
            {
                cursorRendererPointer.sprite = cursorSpriteOkay;
            }
            else
            {
                cursorRendererPointer.sprite = isReloading ? cursorSpriteReload : cursorSpriteAim;
            }
        }

    }

    void CursorDropHeldItemWhenMenuClosed()
    {
        if (characterScreenManager.isMenuOpen == false)
        {
            CursorDropItemAtLocation();
            itemContextMenu?.Hide();
        }
    }

    void CursorDropItemAtLocation()
    {
        if (cursorHeldItemObj == null) return;

        Vector2 playerPos = playerController.transform.position;
        Vector2 cursorPos = new Vector2(mousePosition.x, mousePosition.y);
        
        Vector2 finalDropPosition;

        // Check if the item is within pickup range
        if (Vector2.Distance(cursorPos, playerPos) <= cursorPlaceMaxDistance)
        {
            finalDropPosition = cursorPos;
        }
        else
        {
            // Calculate the direction from the player to the mouse
            Vector2 directionToCursor = (cursorPos - playerPos).normalized;
            
            // Set the position to the maximum distance in that direction
            finalDropPosition = playerPos + (directionToCursor * cursorPlaceMaxDistance);
        }

        // Apply the drop through the inventory transaction helper.
        F_Utility_Helper_Inventory.DropItemFromInventory(
            cursorHeldItemObj,
            playerController != null ? playerController.playerInventory : null,
            finalDropPosition);
        cursorHeldItemObj = null;
    }

    void CursorItemDisplay()
    {
        if (cursorHeldItemObj != null)
        {
            cursorRendererItem.sprite = cursorHeldItemObj.ItemSprite;
        }
        if (cursorHeldItemObj == null)
        {
            cursorRendererItem.sprite = null;
        }

        PositionHeldItemVisual();
        UpdateHeldItemCountText();
    }

    // Places the held item icon just below and right of the pointer so the two never overlap
    private void PositionHeldItemVisual()
    {
        Sprite itemSprite = cursorRendererItem.sprite;
        if (itemSprite == null || cursorRendererPointer.sprite == null)
        {
            return;
        }

        Bounds pointerBounds = cursorRendererPointer.bounds;
        Vector2 iconTopLeft = new Vector2(pointerBounds.max.x, pointerBounds.min.y) + cursorHeldItemPadding;
        Vector2 iconHalfSize = GetHeldIconHalfSize(itemSprite);
        Vector2 iconCentre = new Vector2(iconTopLeft.x + iconHalfSize.x, iconTopLeft.y - iconHalfSize.y);
        Vector2 iconCentreOffset = GetHeldIconCentreOffset(itemSprite);
        cursorTransformItem.position = new Vector3(
            iconCentre.x - iconCentreOffset.x,
            iconCentre.y - iconCentreOffset.y,
            cursorTransformItem.position.z);
    }

    private Vector2 GetHeldIconHalfSize(Sprite itemSprite)
    {
        Vector3 iconScale = cursorTransformItem.lossyScale;
        return new Vector2(itemSprite.bounds.extents.x * Mathf.Abs(iconScale.x), itemSprite.bounds.extents.y * Mathf.Abs(iconScale.y));
    }

    private Vector2 GetHeldIconCentreOffset(Sprite itemSprite)
    {
        Vector3 iconScale = cursorTransformItem.lossyScale;
        return new Vector2(itemSprite.bounds.center.x * iconScale.x, itemSprite.bounds.center.y * iconScale.y);
    }

    // Builds the small stack counter as a child of the held item visual so it follows the cursor
    private void CreateHeldItemCountText()
    {
        GameObject countObject = new GameObject("Cursor_HeldItemCount");
        countObject.transform.SetParent(cursorTransformItem, false);
        countObject.transform.localScale = Vector3.one * cfgCursorHeldCountScale;

        cursorHeldCountText = countObject.AddComponent<TextMeshPro>();
        cursorHeldCountText.alignment = TextAlignmentOptions.BottomRight;
        cursorHeldCountText.fontSize = cfgCursorHeldCountFontSize;
        cursorHeldCountText.color = F_Utility_Config_Gui.cfgGuiColourText;
        cursorHeldCountText.raycastTarget = false;
        cursorHeldCountText.rectTransform.pivot = new Vector2(1f, 0f);
        cursorHeldCountText.rectTransform.sizeDelta = cursorHeldCountBoxSize;
        if (cursorText != null)
        {
            cursorHeldCountText.font = cursorText.font;
            cursorHeldCountText.fontSharedMaterial = cursorText.fontSharedMaterial;
        }

        MeshRenderer countRenderer = cursorHeldCountText.GetComponent<MeshRenderer>();
        countRenderer.sortingLayerID = cursorRendererItem.sortingLayerID;
        countRenderer.sortingOrder = cursorRendererItem.sortingOrder + 1;
        cursorHeldCountText.text = string.Empty;
    }

    // Shows the held stack count inside the icon's bottom-right corner, hiding it for empty or single-item cursors
    private void UpdateHeldItemCountText()
    {
        if (cursorHeldCountText == null)
        {
            CreateHeldItemCountText();
        }

        string countLabel = cursorHeldItemObj != null && cursorHeldItemObj.itemCount > 1
            ? cursorHeldItemObj.itemCount.ToString()
            : string.Empty;
        if (cursorHeldCountText.text != countLabel)
        {
            cursorHeldCountText.text = countLabel;
        }

        Sprite itemSprite = cursorRendererItem.sprite;
        if (itemSprite != null)
        {
            Vector2 iconHalfSize = GetHeldIconHalfSize(itemSprite);
            Vector2 iconCentre = (Vector2)cursorTransformItem.position + GetHeldIconCentreOffset(itemSprite);
            cursorHeldCountText.transform.position = new Vector3(
                iconCentre.x + iconHalfSize.x + cursorHeldCountPadding.x,
                iconCentre.y - iconHalfSize.y + cursorHeldCountPadding.y,
                cursorTransformItem.position.z);
        }
    }
    
}
