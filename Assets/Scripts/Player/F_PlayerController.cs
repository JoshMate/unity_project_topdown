using UnityEngine;

public class F_PlayerController : MonoBehaviour
{
    [Header("Constants Private")]
    private const int oneBasedIndexOffset = 1;

    [Header("Object Refs")]
    public Camera playerCamera;
    public F_PlayerStats playerStats;
    public F_GUI_CharacterScreen_Manager characterScreenManager;
    public Rigidbody2D rb;
    public F_PlayerHeldWeapon playerHeldWeapon;
    public F_PlayerInventory playerInventory;
    public F_Logic_Cursor playerCursor;
    public F_Logic_Controls controls;

    [Header("Privates")]
    private Vector2 moveDirection;
    private Vector2 mousePosition;
    private F_PlayerItemUse playerItemUse;

    /// <summary>The player's timed item use (consumables), added automatically when the player doesn't have one.</summary>
    public F_PlayerItemUse PlayerItemUse
    {
        get
        {
            if (playerItemUse == null)
            {
                playerItemUse = GetComponent<F_PlayerItemUse>();
            }

            if (playerItemUse == null)
            {
                playerItemUse = gameObject.AddComponent<F_PlayerItemUse>();
            }

            return playerItemUse;
        }
    }

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        playerCamera.GetComponent<F_Logic_Camera>().playerObject = transform;
    }

    private void Update()
    {
        ProcessInputs();
    }

    private void FixedUpdate()
    {
        Move();
    }

    private void ProcessInputs()
    {
        if (controls.IsInventoryTogglePressed())
        {
            characterScreenManager.ToggleInventoryScreen();
        }

        moveDirection = controls.GetMovementInput();
        mousePosition = playerCamera.ScreenToWorldPoint(controls.GetMouseScreenPosition());

        if (characterScreenManager.isMenuOpen && playerStats.IsSprinting)
        {
            playerStats.SprintEnd();
        }

        if (controls.IsSprintPressed() && !characterScreenManager.isMenuOpen)
        {
            playerStats.SprintStart();
        }

        if (controls.IsSprintReleased())
        {
            playerStats.SprintEnd();
        }

        bool wasItemUseCancelled = TryCancelItemUseFromInput();

        if (characterScreenManager.isMenuOpen)
        {
            return;
        }

        if (controls.IsSneakPressed())
        {
            playerStats.SneakToggle();
        }

        // Hands are busy while using an item, and the input that cancelled a use is not performed
        if (wasItemUseCancelled || PlayerItemUse.IsUsingItem)
        {
            return;
        }

        ProcessWeaponSlotSelectionInputs();
        if (ProcessQuickSlotUseInputs())
        {
            return;
        }

        bool primaryActionRequested = playerHeldWeapon.IsCurrentWeaponContinuous
            ? controls.IsPrimaryActionHeld()
            : controls.IsPrimaryActionPressed();
        if (primaryActionRequested && playerHeldWeapon.CanUseCurrentWeapon)
        {
            playerHeldWeapon.UseCurrentWeapon();
        }
        else if (primaryActionRequested && controls.IsPrimaryActionPressed())
        {
            playerHeldWeapon.TryPlayDryFireSound();
        }

        if (controls.IsReloadPressed())
        {
            playerHeldWeapon.ReloadCurrentWeapon(playerInventory);
        }
    }

    // Any hand action (shooting/attacking, clicking items in the inventory, reloading, interacting or slot hotkeys) cancels an item use
    private bool TryCancelItemUseFromInput()
    {
        if (!PlayerItemUse.IsUsingItem)
        {
            return false;
        }

        bool isHandActionRequested = controls.IsPrimaryActionPressed() ||
                                     controls.IsReloadPressed() ||
                                     controls.IsInteractPressed() ||
                                     controls.IsAnySlotKeyPressed(enumInventorySlotHotkeyGroup.QuickSlot) ||
                                     controls.IsAnySlotKeyPressed(enumInventorySlotHotkeyGroup.WeaponSlot);
        if (!isHandActionRequested)
        {
            return false;
        }

        PlayerItemUse.CancelItemUse();
        return true;
    }

    // Starts using the usable item in a quick slot when its hotkey is pressed; returns true when a use started
    private bool ProcessQuickSlotUseInputs()
    {
        if (playerInventory == null || playerInventory.invSlotQuickSlots == null)
        {
            return false;
        }

        for (int slotIndex = 0; slotIndex < playerInventory.invSlotQuickSlots.Count; slotIndex++)
        {
            int oneBasedSlotIndex = slotIndex + oneBasedIndexOffset;
            if (!controls.IsSlotKeyPressed(enumInventorySlotHotkeyGroup.QuickSlot, oneBasedSlotIndex))
            {
                continue;
            }

            F_GUI_Inventory_Slot quickSlot = playerInventory.invSlotQuickSlots[slotIndex];
            return quickSlot != null && !quickSlot.isSlotLocked && PlayerItemUse.TryStartItemUse(quickSlot.slotItemObj);
        }

        return false;
    }

    private void ProcessWeaponSlotSelectionInputs()
    {
        if (playerInventory == null || playerInventory.invSlotWeapons == null)
        {
            return;
        }

        for (int slotIndex = 0; slotIndex < playerInventory.invSlotWeapons.Count; slotIndex++)
        {
            int oneBasedSlotIndex = slotIndex + oneBasedIndexOffset;
            if (!controls.IsSlotKeyPressed(enumInventorySlotHotkeyGroup.WeaponSlot, oneBasedSlotIndex))
            {
                continue;
            }

            F_GUI_Inventory_Slot weaponSlot = playerInventory.GetWeaponSlot(oneBasedSlotIndex);
            if (weaponSlot != null)
            {
                playerHeldWeapon.SelectWeaponSlot(weaponSlot);
            }
        }
    }

    private void Move()
    {
        Vector2 aimDirection = mousePosition - rb.position;
        float aimAngle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;
        rb.rotation = aimAngle;

        float finalSpeed = playerStats.GetCurrentMoveSpeed();
        rb.linearVelocity = new Vector2(moveDirection.x, moveDirection.y) * finalSpeed + playerStats.KnockbackVelocity;
    }
}
