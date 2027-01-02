using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Generic base for all characters (player, NPCs, enemies). Adds stamina, toxic, resistances, movement speeds, sprinting
/// and material-specific footsteps on top of the shared ent stats.
/// </summary>
public class F_Character : F_Ent
{
    [Header("Character Faction")]
    // Which side this character fights for; relationships between factions are set in OB_Config_Factions
    public enumFaction characterFaction = F_Utility_Config_Factions.cfgFactionCharacterDefault;

    [Header("Character Stamina Stats")]
    // Current stamina, drained while sprinting and regenerated while resting.
    public float characterStatStamina;
    // Max stamina, current stamina can't go above this.
    public float characterStatStaminaMax;
    // Seconds between each stamina point regenerated.
    public float characterStatStaminaRegenDelay;
    // Seconds between each stamina point drained while sprinting.
    public float characterStatStaminaSprintDrainDelay;
    // When true, stamina is never checked or spent: sprinting and stamina actions (such as melee swings) always succeed.
    public bool characterStatStaminaIsInfinite = false;
    // Whether this character may sprint at all; for NPCs, when false their personality's sprinting is ignored.
    [FormerlySerializedAs("npcCanSprint")]
    public bool characterStatStaminaCanSprint = false;

    [Header("Character Toxic Stats")]
    // Current toxic, filled by toxic damage instead of losing health.
    public float characterStatToxic = 0f;
    // Max toxic, current toxic can't go above this.
    public float characterStatToxicMax = 1000f;

    [Header("Character Resistance Stats")]
    // How much incoming damage of each type is reduced by: 0 takes full damage, 1 is fully immune.
    [Range(characterResistanceMin, characterResistanceMax)] public float characterResistanceMelee = 0f;
    [Range(characterResistanceMin, characterResistanceMax)] public float characterResistanceBullet = 0f;
    [Range(characterResistanceMin, characterResistanceMax)] public float characterResistanceEnergy = 0f;
    [Range(characterResistanceMin, characterResistanceMax)] public float characterResistanceFire = 0f;
    [Range(characterResistanceMin, characterResistanceMax)] public float characterResistanceExplosive = 0f;
    [Range(characterResistanceMin, characterResistanceMax)] public float characterResistanceToxic = 0f;

    [Header("Character Movement Stats")]
    // Normal movement speed.
    public float characterStatSpeedMove;
    // Movement speed while sprinting with stamina remaining.
    public float characterStatSpeedSprint;

    [Header("Character Features")]
    // Whether this character plays footstep sounds while moving; turn off for silent NPCs.
    public bool characterFeatureFootstepsEnabled = true;

    [Header("Constants Private")]
    private const float characterStaminaRegenStartDelay = 2f;
    private const float characterStaminaStepAmount = 1f;
    // Keeps stamina per second finite when a step delay is zero
    private const float characterStaminaStepDelayMin = 0.001f;
    private const float characterStatFloor = 0f;
    private const float characterResistanceMin = 0f;
    private const float characterResistanceMax = 1f;
    private const float characterFootstepMaxSpeed = 7f;
    private const float characterFootstepMinimumMaxSpeed = 0.01f;
    private const float characterFootstepMaxSoundsPerSecond = 5f;
    private const float characterFootstepSneakLoudnessMaxSpeedRatio = 0.33f;
    private const float characterFootstepWalkLoudnessMaxSpeedRatio = 0.66f;
    private const float characterFootstepMaxVolume = 100f;

    [Header("Privates")]
    // Whether this character is currently trying to sprint.
    private bool characterStatusIsSprinting;
    // Whether this character is currently sneaking (slower movement, which also quietens footsteps).
    private bool characterStatusIsSneaking;
    private float characterLastStaminaUseTime = 0f;
    private float characterLastStaminaRegenTime = 0f;
    private float characterLastStaminaSprintDrainTime = 0f;
    private Rigidbody2D characterMovementRigidbody;
    private F_Character_Buffs characterBuffs;
    private Vector2 characterFootstepLastPosition;
    private float characterFootstepRateAccumulator;
    private static readonly List<F_Character> characterActiveCharacters = new List<F_Character>();

    /// <summary>Every enabled character in the loaded scenes, used by NPCs to find targets without scene searches.</summary>
    public static IReadOnlyList<F_Character> ActiveCharacters => characterActiveCharacters;

    /// <summary>The buffs on this character.</summary>
    public F_Character_Buffs CharacterBuffs => characterBuffs;

    /// <summary>Whether this character is currently sprinting.</summary>
    public bool IsSprinting => characterStatusIsSprinting;

    /// <summary>Whether this character is currently sneaking.</summary>
    public bool IsSneaking => characterStatusIsSneaking;

    /// <summary>Whether this character has stamina left to sprint with.</summary>
    public bool CanSprint => characterStatStaminaIsInfinite || characterStatStamina > characterStatFloor;

    /// <summary>Normal movement speed, including buffs.</summary>
    public float SpeedMoveCurrent => characterStatSpeedMove * GetStatMultiplier(enumBuffStat.Speed);

    /// <summary>Movement speed while sprinting, including buffs.</summary>
    public float SpeedSprintCurrent => characterStatSpeedSprint * GetStatMultiplier(enumBuffStat.Speed);

    /// <summary>Movement speed while sneaking, including buffs.</summary>
    public float SpeedSneakCurrent => SpeedMoveCurrent * F_Utility_Config_Stealth.cfgStealthSneakSpeedMultiplier;

    /// <summary>Seconds without using stamina before it starts regenerating, before buffs.</summary>
    public float StaminaRegenStartDelayBase => characterStaminaRegenStartDelay;

    /// <summary>Seconds without using stamina before it starts regenerating, including buffs.</summary>
    public float StaminaRegenStartDelayCurrent => StaminaRegenStartDelayBase * GetStatMultiplier(enumBuffStat.StaminaRegenStartDelay);

    /// <summary>Stamina regenerated per second while resting, before buffs.</summary>
    public float StaminaRegenPerSecondBase => GetStaminaPerSecond(characterStatStaminaRegenDelay);

    /// <summary>Stamina regenerated per second while resting, including buffs.</summary>
    public float StaminaRegenPerSecond => StaminaRegenPerSecondBase * GetStatMultiplier(enumBuffStat.StaminaRegenRate);

    /// <summary>Stamina drained per second while sprinting.</summary>
    public float StaminaSprintDrainPerSecond => characterStatStaminaIsInfinite ? characterStatFloor : GetStaminaPerSecond(characterStatStaminaSprintDrainDelay);

    // Converts the seconds between stamina steps into stamina per second
    private static float GetStaminaPerSecond(float stepDelay) => characterStaminaStepAmount / Mathf.Max(characterStaminaStepDelayMin, stepDelay);

    /// <summary>Returns whether this character currently has at least the given amount of stamina (always true with infinite stamina).</summary>
    /// <param name="staminaAmount">The stamina an action requires.</param>
    public bool HasStamina(float staminaAmount)
    {
        return characterStatStaminaIsInfinite || characterStatStamina >= staminaAmount;
    }

    /// <summary>Spends stamina for an action and delays regeneration, failing without spending when there is not enough.</summary>
    /// <param name="staminaAmount">The stamina to spend.</param>
    /// <returns>True when the stamina was spent.</returns>
    public bool TryConsumeStamina(float staminaAmount)
    {
        if (characterStatStaminaIsInfinite)
        {
            return true;
        }

        if (!HasStamina(staminaAmount))
        {
            return false;
        }

        characterStatStamina = Math.Clamp(characterStatStamina - Mathf.Max(characterStatFloor, staminaAmount), characterStatFloor, characterStatStaminaMax);
        characterLastStaminaUseTime = Time.time;
        return true;
    }

    /// <summary>Changes stamina by a signed amount, clamped between zero and the maximum.</summary>
    /// <param name="amount">Signed stamina change.</param>
    /// <returns>The signed amount stamina actually changed by.</returns>
    public float ChangeStamina(float amount)
    {
        float previousStamina = characterStatStamina;
        characterStatStamina = Mathf.Clamp(characterStatStamina + amount, characterStatFloor, characterStatStaminaMax);
        return characterStatStamina - previousStamina;
    }

    /// <summary>Changes hunger by a signed amount. Only characters with hunger (the player) are affected.</summary>
    /// <param name="amount">Signed hunger change.</param>
    /// <returns>The signed amount hunger actually changed by.</returns>
    public virtual float ChangeHunger(float amount) => 0f;

    /// <summary>Changes thirst by a signed amount. Only characters with thirst (the player) are affected.</summary>
    /// <param name="amount">Signed thirst change.</param>
    /// <returns>The signed amount thirst actually changed by.</returns>
    public virtual float ChangeThirst(float amount) => 0f;

    /// <summary>Changes the toxic stat by a signed amount, clamped between zero and the maximum, ignoring toxic resistance.</summary>
    /// <param name="amount">Signed toxic change.</param>
    /// <returns>The signed amount toxic actually changed by.</returns>
    public float ChangeToxic(float amount)
    {
        if (IsDead)
        {
            return 0f;
        }

        float previousToxic = characterStatToxic;
        characterStatToxic = Mathf.Clamp(characterStatToxic + amount, characterStatFloor, characterStatToxicMax);
        return characterStatToxic - previousToxic;
    }

    // Toxic damage fills the toxic stat instead of reducing health.
    protected override void ApplyDamageToStats(float finalDamage, enumDamageType damageType)
    {
        if (damageType == enumDamageType.Toxic)
        {
            ChangeToxic(finalDamage);
            return;
        }

        base.ApplyDamageToStats(finalDamage, damageType);
    }

    /// <summary>Applies signed changes to every stat at once, used by consumables and buffs.</summary>
    /// <param name="changeSource">The object that caused the change, if known.</param>
    public void ApplyStatChanges(float healthChange, float staminaChange, float hungerChange, float thirstChange, float toxicChange, GameObject changeSource = null)
    {
        ChangeStamina(staminaChange);
        ChangeHunger(hungerChange);
        ChangeThirst(thirstChange);
        ChangeToxic(toxicChange);
        // Applied last, as a negative change can kill the character
        ChangeHealth(healthChange, changeSource);
    }

    /// <summary>Returns the combined multiplier of this character's buffs for a stat.</summary>
    /// <param name="buffStat">The stat being multiplied.</param>
    public override float GetStatMultiplier(enumBuffStat buffStat)
    {
        return characterBuffs != null ? characterBuffs.GetStatMultiplier(buffStat) : base.GetStatMultiplier(buffStat);
    }

    // Characters walk around, so they pass through walk-through ents.
    protected override bool IsMover => true;

    protected override void Awake()
    {
        base.Awake();
        characterMovementRigidbody = GetComponent<Rigidbody2D>();
        if (!TryGetComponent(out characterBuffs))
        {
            characterBuffs = gameObject.AddComponent<F_Character_Buffs>();
        }
        characterFootstepLastPosition = transform.position;
    }

    protected virtual void OnEnable()
    {
        characterFootstepLastPosition = transform.position;
        characterFootstepRateAccumulator = 0f;
        if (!characterActiveCharacters.Contains(this))
        {
            characterActiveCharacters.Add(this);
        }
    }

    protected virtual void OnDisable()
    {
        characterActiveCharacters.Remove(this);
    }

    protected override void Update()
    {
        base.Update();
        StaminaUpdate();
        FootstepsUpdate();
    }

    /// <summary>Starts sprinting; stamina drains while sprinting.</summary>
    public void SprintStart()
    {
        characterStatusIsSprinting = true;
    }

    /// <summary>Stops sprinting and stamps the time so stamina regen waits before starting.</summary>
    public void SprintEnd()
    {
        characterLastStaminaUseTime = Time.time;
        characterStatusIsSprinting = false;
    }

    /// <summary>Sets whether this character is sneaking.</summary>
    /// <param name="isSneaking">True to start sneaking, false to stop.</param>
    public void SetSneaking(bool isSneaking)
    {
        characterStatusIsSneaking = isSneaking;
    }

    /// <summary>Toggles sneaking on or off.</summary>
    public void SneakToggle()
    {
        SetSneaking(!characterStatusIsSneaking);
    }

    /// <summary>Returns the sprint speed while sprinting with stamina remaining, otherwise the normal move speed, scaled by buffs and down while sneaking.</summary>
    /// <returns>The speed this character should currently move at.</returns>
    public float GetCurrentMoveSpeed()
    {
        float baseSpeed = characterStatusIsSprinting && CanSprint ? SpeedSprintCurrent : SpeedMoveCurrent;
        return characterStatusIsSneaking ? baseSpeed * F_Utility_Config_Stealth.cfgStealthSneakSpeedMultiplier : baseSpeed;
    }

    // Handles stamina regeneration while resting and drain while sprinting.
    private void StaminaUpdate()
    {
        float regenRateMultiplier = GetStatMultiplier(enumBuffStat.StaminaRegenRate);
        if (!characterStatusIsSprinting && regenRateMultiplier > 0f && Time.time > characterLastStaminaUseTime + StaminaRegenStartDelayCurrent)
        {
            if (Time.time > characterLastStaminaRegenTime + characterStatStaminaRegenDelay / regenRateMultiplier)
            {
                characterLastStaminaRegenTime = Time.time;
                characterStatStamina = Math.Clamp(characterStatStamina + characterStaminaStepAmount, characterStatFloor, characterStatStaminaMax);
            }
        }
        if (characterStatusIsSprinting && CanSprint && !characterStatStaminaIsInfinite)
        {
            if (Time.time > characterLastStaminaSprintDrainTime + characterStatStaminaSprintDrainDelay)
            {
                characterLastStaminaSprintDrainTime = Time.time;
                characterStatStamina = Math.Clamp(characterStatStamina - characterStaminaStepAmount, characterStatFloor, characterStatStaminaMax);
            }
        }
    }

    // Movement speed directly controls both the footstep rate and playback volume, up to the max speed.
    private void FootstepsUpdate()
    {
        float deltaTime = Time.deltaTime;
        if (!characterFeatureFootstepsEnabled || IsDead || deltaTime <= 0f || characterFootstepMaxSpeed < characterFootstepMinimumMaxSpeed)
        {
            characterFootstepLastPosition = transform.position;
            characterFootstepRateAccumulator = 0f;
            return;
        }

        Vector2 currentPosition = transform.position;
        float measuredSpeed = Vector2.Distance(currentPosition, characterFootstepLastPosition) / deltaTime;
        characterFootstepLastPosition = currentPosition;

        float currentSpeed = characterMovementRigidbody != null
            ? characterMovementRigidbody.linearVelocity.magnitude
            : measuredSpeed;
        if (currentSpeed <= 0f)
        {
            characterFootstepRateAccumulator = 0f;
            return;
        }

        float cappedSpeed = Mathf.Min(currentSpeed, characterFootstepMaxSpeed);
        float speedRatio = cappedSpeed / characterFootstepMaxSpeed;
        float soundsPerSecond = speedRatio * characterFootstepMaxSoundsPerSecond * F_Utility_Config_Footsteps.cfgFootstepFrequencyCoefficient;
        characterFootstepRateAccumulator += soundsPerSecond * deltaTime;
        while (characterFootstepRateAccumulator >= 1f)
        {
            characterFootstepRateAccumulator -= 1f;
            PlayFootstep(speedRatio);
        }
    }

    // Selects the loudness enum from speed bands and scales playback volume linearly with speed.
    private void PlayFootstep(float speedRatio)
    {
        EnumSoundLoudness loudness = speedRatio <= characterFootstepSneakLoudnessMaxSpeedRatio
            ? EnumSoundLoudness.FootstepSneak
            : speedRatio <= characterFootstepWalkLoudnessMaxSpeedRatio
                ? EnumSoundLoudness.FootstepWalk
                : EnumSoundLoudness.FootstepRun;
        float volume = speedRatio * characterFootstepMaxVolume;

        if (!F_Utility_Helper_Ground.TryGetGroundMaterial(transform.position, out enumMaterialType groundMaterial))
        {
            return;
        }

        F_Ent_MaterialSettings materialSettings = F_Logic_Globals.GetEntMaterialSettings(groundMaterial);
        AudioClip[] footstepSounds = materialSettings?.materialFootStepSounds;
        if (footstepSounds == null || footstepSounds.Length == 0)
        {
            return;
        }

        AudioClip footstepClip = footstepSounds[UnityEngine.Random.Range(0, footstepSounds.Length)];
        F_Logic_Audio.PlaySound(footstepClip, EnumSoundType.Spatial, loudness, volume, transform.position, gameObject);
    }
}
