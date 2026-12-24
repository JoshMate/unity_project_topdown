using UnityEngine;

/// <summary>
/// A reusable buff or debuff definition. Create one asset per buff; characters track their own stacks and time left in
/// F_Character_Buffs, so this asset is never changed at runtime.
/// </summary>
[CreateAssetMenu(fileName = "OB_Buff_New", menuName = "Buffs/Buff")]
public class F_Buff : ScriptableObject
{
    [Header("Constants Private")]
    private const float buffDurationMin = 0.1f;
    private const float buffDurationAddMin = 0f;
    private const float buffDurationTickDelayMin = 0.05f;
    private const int buffStackMin = 1;
    private const float buffEffectMin = 0f;
    private const float buffEffectUnchanged = 1f;

    [Header("Buff Information")]
    public string buffName = "Buff Name";
    [TextArea] public string buffDescription = "Buff Description";

    [Header("Buff Art")]
    public Sprite buffArtIcon;

    [Header("Buff Type")]
    public enumBuffPolarity buffPolarity = enumBuffPolarity.Neutral;

    [Header("Buff Duration")]
    // Seconds the buff lasts when first applied
    [Min(buffDurationMin)] public float buffDurationBase = 10f;
    // Seconds added when applied again while active; only used when the stack behaviour is AddTimeToLeftOnStack
    [Min(buffDurationAddMin)] public float buffDurationAdd = 10f;
    // The most seconds this buff can have left
    [Min(buffDurationMin)] public float buffDurationMax = 10f;
    // Seconds between each time the Buff Alter values are applied
    [Min(buffDurationTickDelayMin)] public float buffDurationTickDelay = 1f;

    [Header("Buff Stacks")]
    // How many stacks a character can have at once; every stack applies the buff's effects again. With AddNewUniqueStack
    // this limits each separate buff, not how many of them there can be
    [Min(buffStackMin)] public int buffStackMax = buffStackMin;
    // What happens when the buff is applied again while active
    public enumBuffStackBehaviour buffStackBehaviour = enumBuffStackBehaviour.ResetTimeLeftOnStack;

    [Header("Buff Features")]
    // When true the buff has no timer and stays until it is removed
    public bool buffFeatureIsInfiniteDuration = false;

    [Header("Buff Alter Stats (added every tick, per stack)")]
    public float buffAlterHealth = 0f;
    public float buffAlterStamina = 0f;
    // Hunger and thirst only affect the player
    public float buffAlterHunger = 0f;
    public float buffAlterThirst = 0f;
    public float buffAlterToxic = 0f;

    [Header("Buff Effect Multipliers (0.5 halves, 1 unchanged, 2 doubles)")]
    [Min(buffEffectMin)] public float buffEffectSpeed = buffEffectUnchanged;
    [Min(buffEffectMin)] public float buffEffectMaxCarryWeight = buffEffectUnchanged;
    [Min(buffEffectMin)] public float buffEffectStaminaRegenRate = buffEffectUnchanged;
    [Min(buffEffectMin)] public float buffEffectStaminaRegenStartDelay = buffEffectUnchanged;
    [Min(buffEffectMin)] public float buffEffectHealsReceived = buffEffectUnchanged;

    [Header("Buff Effect Damage Dealt Multipliers (0.5 halves, 1 unchanged, 2 doubles)")]
    [Min(buffEffectMin)] public float buffEffectDamageDealtMelee = buffEffectUnchanged;
    [Min(buffEffectMin)] public float buffEffectDamageDealtBullet = buffEffectUnchanged;
    [Min(buffEffectMin)] public float buffEffectDamageDealtEnergy = buffEffectUnchanged;
    [Min(buffEffectMin)] public float buffEffectDamageDealtFire = buffEffectUnchanged;
    [Min(buffEffectMin)] public float buffEffectDamageDealtExplosive = buffEffectUnchanged;
    [Min(buffEffectMin)] public float buffEffectDamageDealtToxic = buffEffectUnchanged;
    // Typeless also covers health drained by buffs, such as bleeding
    [Min(buffEffectMin)] public float buffEffectDamageDealtTypeless = buffEffectUnchanged;

    [Header("Buff Effect Resistance Multipliers (0.5 halves, 1 unchanged, 2 doubles)")]
    [Min(buffEffectMin)] public float buffEffectResistanceMelee = buffEffectUnchanged;
    [Min(buffEffectMin)] public float buffEffectResistanceBullet = buffEffectUnchanged;
    [Min(buffEffectMin)] public float buffEffectResistanceEnergy = buffEffectUnchanged;
    [Min(buffEffectMin)] public float buffEffectResistanceFire = buffEffectUnchanged;
    [Min(buffEffectMin)] public float buffEffectResistanceExplosive = buffEffectUnchanged;
    [Min(buffEffectMin)] public float buffEffectResistanceToxic = buffEffectUnchanged;

    // Keeps the max duration from dropping below the base duration
    private void OnValidate()
    {
        buffDurationMax = Mathf.Max(buffDurationBase, buffDurationMax);
    }

    /// <summary>Seconds between ticks, kept above zero.</summary>
    public float TickDelay => Mathf.Max(buffDurationTickDelayMin, buffDurationTickDelay);

    /// <summary>Returns the multiplier a single stack of this buff applies to a stat.</summary>
    /// <param name="buffStat">The stat being multiplied.</param>
    public float GetEffectMultiplier(enumBuffStat buffStat)
    {
        switch (buffStat)
        {
            case enumBuffStat.Speed: return buffEffectSpeed;
            case enumBuffStat.MaxCarryWeight: return buffEffectMaxCarryWeight;
            case enumBuffStat.StaminaRegenRate: return buffEffectStaminaRegenRate;
            case enumBuffStat.StaminaRegenStartDelay: return buffEffectStaminaRegenStartDelay;
            case enumBuffStat.HealsReceived: return buffEffectHealsReceived;
            case enumBuffStat.DamageDealtMelee: return buffEffectDamageDealtMelee;
            case enumBuffStat.DamageDealtBullet: return buffEffectDamageDealtBullet;
            case enumBuffStat.DamageDealtEnergy: return buffEffectDamageDealtEnergy;
            case enumBuffStat.DamageDealtFire: return buffEffectDamageDealtFire;
            case enumBuffStat.DamageDealtExplosive: return buffEffectDamageDealtExplosive;
            case enumBuffStat.DamageDealtToxic: return buffEffectDamageDealtToxic;
            case enumBuffStat.DamageDealtTypeless: return buffEffectDamageDealtTypeless;
            case enumBuffStat.ResistanceMelee: return buffEffectResistanceMelee;
            case enumBuffStat.ResistanceBullet: return buffEffectResistanceBullet;
            case enumBuffStat.ResistanceEnergy: return buffEffectResistanceEnergy;
            case enumBuffStat.ResistanceFire: return buffEffectResistanceFire;
            case enumBuffStat.ResistanceExplosive: return buffEffectResistanceExplosive;
            case enumBuffStat.ResistanceToxic: return buffEffectResistanceToxic;
            default: return buffEffectUnchanged;
        }
    }
}
