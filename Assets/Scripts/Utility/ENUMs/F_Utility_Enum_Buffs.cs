/// <summary>Whether a buff helps, harms or neither; sets the colour of its HUD square.</summary>
public enum enumBuffPolarity
{
    Positive,
    Negative,
    Neutral
}

/// <summary>What happens when a buff is applied again while already active.</summary>
public enum enumBuffStackBehaviour
{
    // The timer goes back to the base duration
    ResetTimeLeftOnStack,
    // The buff's add duration is added to the time left, up to the max duration
    AddTimeToLeftOnStack,
    // Stacks are still added, but the time left stays as it is
    DontAffectDuration,
    // A separate buff with its own stacks and timer is added, leaving the existing ones untouched
    AddNewUniqueStack
}

/// <summary>Stats that buffs multiply while they are active.</summary>
public enum enumBuffStat
{
    Speed,
    MaxCarryWeight,
    StaminaRegenRate,
    StaminaRegenStartDelay,
    HealsReceived,
    DamageDealtMelee,
    DamageDealtBullet,
    DamageDealtEnergy,
    DamageDealtFire,
    DamageDealtExplosive,
    DamageDealtToxic,
    DamageDealtTypeless,
    ResistanceMelee,
    ResistanceBullet,
    ResistanceEnergy,
    ResistanceFire,
    ResistanceExplosive,
    ResistanceToxic
}

/// <summary>How a stat is compared with a buff stage's percentage.</summary>
public enum enumBuffStageCondition
{
    AtOrBelow,
    Below,
    Above,
    AtOrAbove
}

/// <summary>What a buff change does to the character it is applied to.</summary>
public enum enumBuffChangeType
{
    Give,
    RemoveStacks,
    RemoveAll
}
