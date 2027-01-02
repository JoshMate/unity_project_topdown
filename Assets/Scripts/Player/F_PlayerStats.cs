using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

/// <summary>
/// Player-only stats on top of the shared character stats: HUD, hunger and thirst survival, and inventory slots and carry weight.
/// </summary>
public class F_PlayerStats : F_Character
{
    [Header("Constants Private")]
    private const int playerDefaultInventorySlotsAvailable = 9;
    private const float playerDefaultMaxCarryWeight = 50f;
    // Survival drain tuning.
    private const float playerSurvivalLowStatRatio = 0.5f;
    private const float playerSurvivalFastDrainDivisor = 2f;
    private const float playerSurvivalStatFloor = 0f;

    [Header("Constants Public")]
    // Hunger and thirst lost each time they drain.
    public const float playerSurvivalStepAmount = 1f;

    [Header("Player Object Refs")]
    public F_GUI_HUD_Manager playerRefHudManager;
    public F_GUI_CharacterScreen_Manager playerRefCharacterScreenManager;

    [Header("Player Survival Stats")]
    public float playerStatHunger;
    public float playerStatHungerMax;
    public float playerStatHungerDrainRateDelay;
    public float playerStatThirst;
    public float playerStatThirstMax;
    public float playerStatThirstDrainRateDelay;

    [Header("Player Survival Buffs")]
    // The buff the player has at each level of hunger and thirst
    public F_Buff_Stages playerBuffStagesHunger;
    public F_Buff_Stages playerBuffStagesThirst;

    [Header("Player Weight Buffs")]
    // The buff the player has at each weight class. Needs one stage per enumWeightClass value, in the same order, as
    // these percentages also decide the weight class
    public F_Buff_Stages playerBuffStagesWeight;

    [Header("Player Inventory Stats")]
    public float playerStatWeight;
    public float playerStatWeightMax = playerDefaultMaxCarryWeight;
    // Carry-weight classification, set from the matching stage in playerBuffStagesWeight.
    public enumWeightClass playerStatWeightClass;
    public int playerStatInventorySlotsAvailable = playerDefaultInventorySlotsAvailable;
    public int playerStatInventorySlotsMax;

    [Header("Privates")]
    private F_PlayerInventory playerInventory;
    private float playerLastHungerDrainTime = 0f;
    private float playerLastThirstDrainTime = 0f;


    protected override void Awake()
    {
        base.Awake();
        playerInventory = GetComponent<F_PlayerInventory>();
        RefreshInventorySlotStats();
        if (playerStatWeightMax <= 0f)
        {
            playerStatWeightMax = playerDefaultMaxCarryWeight;
        }

        UpdateInventoryWeight();
    }

    /// <summary>Sets the number of inventory slots the player can currently use.</summary>
    /// <param name="availableSlotCount">The requested number of unlocked inventory slots.</param>
    public void SetInventorySlotsAvailable(int availableSlotCount)
    {
        playerStatInventorySlotsAvailable = availableSlotCount;
        RefreshInventorySlotStats();
    }

    /// <summary>Unlocks additional inventory slots without exceeding the configured maximum.</summary>
    /// <param name="slotsToUnlock">The number of additional slots to unlock.</param>
    public void UnlockInventorySlots(int slotsToUnlock)
    {
        if (slotsToUnlock <= 0)
        {
            return;
        }

        RefreshInventorySlotStats();
        int remainingSlots = playerStatInventorySlotsMax - playerStatInventorySlotsAvailable;
        playerStatInventorySlotsAvailable += slotsToUnlock >= remainingSlots ? remainingSlots : slotsToUnlock;
        RefreshInventorySlotStats();
    }

    /// <summary>The most weight the player can currently carry, including buffs.</summary>
    public float WeightMaxCurrent => playerStatWeightMax * GetStatMultiplier(enumBuffStat.MaxCarryWeight);

    /// <summary>Seconds between each point of hunger lost; shorter while health is low.</summary>
    public float HungerDrainDelayCurrent => GetSurvivalDrainDelay(playerStatHungerDrainRateDelay, entStatHealth, entStatHealthMax);

    /// <summary>Seconds between each point of thirst lost; shorter while stamina is low.</summary>
    public float ThirstDrainDelayCurrent => GetSurvivalDrainDelay(playerStatThirstDrainRateDelay, characterStatStamina, characterStatStaminaMax);

    // Shortens a drain delay while the stat that speeds it up is low
    private static float GetSurvivalDrainDelay(float drainDelay, float linkedStat, float linkedStatMax)
    {
        return linkedStat <= linkedStatMax * playerSurvivalLowStatRatio ? drainDelay / playerSurvivalFastDrainDivisor : drainDelay;
    }

    /// <summary>Changes hunger by a signed amount, clamped between zero and the maximum.</summary>
    /// <param name="amount">Signed hunger change.</param>
    /// <returns>The signed amount hunger actually changed by.</returns>
    public override float ChangeHunger(float amount)
    {
        float previousHunger = playerStatHunger;
        playerStatHunger = Mathf.Clamp(playerStatHunger + amount, playerSurvivalStatFloor, playerStatHungerMax);
        return playerStatHunger - previousHunger;
    }

    /// <summary>Changes thirst by a signed amount, clamped between zero and the maximum.</summary>
    /// <param name="amount">Signed thirst change.</param>
    /// <returns>The signed amount thirst actually changed by.</returns>
    public override float ChangeThirst(float amount)
    {
        float previousThirst = playerStatThirst;
        playerStatThirst = Mathf.Clamp(playerStatThirst + amount, playerSurvivalStatFloor, playerStatThirstMax);
        return playerStatThirst - previousThirst;
    }

    private void RefreshInventorySlotStats()
    {
        if (playerInventory == null)
        {
            playerInventory = GetComponent<F_PlayerInventory>();
        }

        playerStatInventorySlotsMax = playerInventory != null && playerInventory.invSlotInventory != null
            ? playerInventory.invSlotInventory.Count
            : 0;
        playerStatInventorySlotsAvailable = Mathf.Clamp(playerStatInventorySlotsAvailable, 0, playerStatInventorySlotsMax);
        if (playerInventory != null)
        {
            playerInventory.ApplyInventorySlotAvailability(playerStatInventorySlotsAvailable);
        }
    }

    // Start is called before the first frame update
    protected override void Start()
    {
        base.Start();
    }

    // The player persists after death to avoid breaking systems that reference it.
    protected override bool DestroyOnDeath => false;

    // The HUD already shows the player's health.
    protected override bool ShowsHealthBar => false;

    // Logs player death; death UI is out of scope for now.
    protected override void OnDeath()
    {
        Debug.Log("Player died.");
    }

    protected override void Update()
    {
        base.Update();
        UpdateInventoryWeight();
        UpdateWeightClass();
        HUDUpdate();
        FoodHungerUpdate();
        playerBuffStagesHunger.Refresh(this, playerStatHunger, playerStatHungerMax);
        playerBuffStagesThirst.Refresh(this, playerStatThirst, playerStatThirstMax);
        playerBuffStagesWeight.Refresh(this, playerStatWeight, WeightMaxCurrent);
    }

    private void UpdateInventoryWeight()
    {
        if (playerInventory != null)
        {
            playerStatWeight = playerInventory.CalculateCurrentWeight();
        }
    }

    // Sets playerStatWeightClass from the weight stage that the carried weight is in.
    private void UpdateWeightClass()
    {
        int stageIndex = playerBuffStagesWeight.FindStageIndex(playerStatWeight, WeightMaxCurrent);
        if (stageIndex != F_Buff_Stages.stagesIndexNone)
        {
            playerStatWeightClass = (enumWeightClass)stageIndex;
        }
    }

    // Update HUD
    private void HUDUpdate()
    {
        playerRefHudManager.healthBar.SetStat(entStatHealth, entStatHealthMax);
        playerRefHudManager.staminaBar.SetStat(characterStatStamina, characterStatStaminaMax);
        playerRefHudManager.hungerBar.SetStat(playerStatHunger, playerStatHungerMax);
        playerRefHudManager.thirstBar.SetStat(playerStatThirst, playerStatThirstMax);
        playerRefHudManager.toxicBar.SetStat(characterStatToxic, characterStatToxicMax);

        playerRefHudManager.weightBar.SetValue(playerStatWeight, WeightMaxCurrent,
            playerStatWeight.ToString("0.##", CultureInfo.InvariantCulture), WeightMaxCurrent.ToString("0.##", CultureInfo.InvariantCulture));
        playerRefHudManager.weightBar.SetWeightClass(playerStatWeightClass);
    }

    // Handle Food and Water Drain
    private void FoodHungerUpdate()
    {
        // Hunger
        if (Time.time > playerLastHungerDrainTime + HungerDrainDelayCurrent)
        {
            playerLastHungerDrainTime = Time.time;
            playerStatHunger = Math.Clamp(playerStatHunger - playerSurvivalStepAmount, playerSurvivalStatFloor, playerStatHungerMax);
        }

        // Thirst
        if (Time.time > playerLastThirstDrainTime + ThirstDrainDelayCurrent)
        {
            playerLastThirstDrainTime = Time.time;
            playerStatThirst = Math.Clamp(playerStatThirst - playerSurvivalStepAmount, playerSurvivalStatFloor, playerStatThirstMax);
        }
    }
}
