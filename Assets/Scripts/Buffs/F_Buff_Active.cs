using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

/// <summary>One buff currently on a character: its stacks, time left and tick progress.</summary>
public class F_Buff_Active
{
    [Header("Constants Private")]
    // Absorbs float drift, so a 10 second buff ticking every second always ticks 10 times
    private const float buffTickTolerance = 0.001f;
    private const float buffTooltipPercentScale = 100f;
    private const string buffTooltipPercentSuffix = "%";
    private const string buffTooltipChangeFormat = "+0.##;-0.##";
    private const string buffTooltipStacksFormat = "{0} / {1}";
    private const string buffTooltipTickSuffixFormat = " every {0:0.##}s";
    private const string buffTooltipLabelStacks = "Stacks";
    private const string buffTooltipLabelHealth = "Health";
    private const string buffTooltipLabelStamina = "Stamina";
    private const string buffTooltipLabelHunger = "Hunger";
    private const string buffTooltipLabelThirst = "Thirst";
    private const string buffTooltipLabelToxic = "Toxic";
    private static readonly enumBuffStat[] buffTooltipStats = (enumBuffStat[])Enum.GetValues(typeof(enumBuffStat));

    [Header("Privates")]
    private readonly F_Buff buffDefinition;
    private int buffStacks;
    private float buffTimeLeft;
    private float buffTickTimer;
    private GameObject buffSource;

    /// <summary>The buff asset this was created from.</summary>
    public F_Buff Definition => buffDefinition;

    /// <summary>How many stacks the character has.</summary>
    public int Stacks => buffStacks;

    /// <summary>Seconds left; meaningless for infinite buffs.</summary>
    public float TimeLeft => buffTimeLeft;

    /// <summary>Whether the buff has run out of time or stacks.</summary>
    public bool IsExpired => buffStacks <= 0 || (!buffDefinition.buffFeatureIsInfiniteDuration && buffTimeLeft <= 0f);

    /// <summary>Starts tracking a buff with no stacks; call AddStacks to activate it.</summary>
    /// <param name="definition">The buff asset.</param>
    public F_Buff_Active(F_Buff definition)
    {
        buffDefinition = definition;
    }

    /// <summary>Adds stacks up to the buff's maximum. A new buff starts at its base duration; an active one updates its timer using the buff's stack behaviour.</summary>
    /// <param name="stackCount">Stacks to add.</param>
    /// <param name="source">The object that applied the buff, may be null.</param>
    public void AddStacks(int stackCount, GameObject source)
    {
        // Checked before the stacks change, as a buff with no stacks counts as expired
        buffTimeLeft = IsExpired ? buffDefinition.buffDurationBase : GetTimeLeftAfterStacking();
        buffStacks = Mathf.Min(buffDefinition.buffStackMax, buffStacks + stackCount);
        buffSource = source;
    }

    // The time an already active buff has left once it is applied again
    private float GetTimeLeftAfterStacking()
    {
        switch (buffDefinition.buffStackBehaviour)
        {
            case enumBuffStackBehaviour.AddTimeToLeftOnStack:
                return Mathf.Min(buffDefinition.buffDurationMax, buffTimeLeft + buffDefinition.buffDurationAdd);
            case enumBuffStackBehaviour.DontAffectDuration:
                return buffTimeLeft;
            default:
                return buffDefinition.buffDurationBase;
        }
    }

    /// <summary>Removes stacks; the buff expires when none are left.</summary>
    /// <param name="stackCount">Stacks to remove.</param>
    public void RemoveStacks(int stackCount)
    {
        buffStacks = Mathf.Max(0, buffStacks - stackCount);
    }

    /// <summary>Returns this buff's multiplier for a stat, compounded once per stack.</summary>
    /// <param name="buffStat">The stat being multiplied.</param>
    public float GetStatMultiplier(enumBuffStat buffStat)
    {
        return Mathf.Pow(buffDefinition.GetEffectMultiplier(buffStat), buffStacks);
    }

    /// <summary>Returns the stacks and every stat this buff changes, totalled across its stacks, for the tooltip.</summary>
    public List<F_ItemTooltipDetail> GetTooltipDetails()
    {
        List<F_ItemTooltipDetail> tooltipDetails = new List<F_ItemTooltipDetail>
        {
            new F_ItemTooltipDetail(buffTooltipLabelStacks, string.Format(buffTooltipStacksFormat, buffStacks, buffDefinition.buffStackMax))
        };

        string tickSuffix = string.Format(CultureInfo.InvariantCulture, buffTooltipTickSuffixFormat, buffDefinition.TickDelay);
        AddEffectDetail(tooltipDetails, buffTooltipLabelHealth, buffDefinition.buffAlterHealth * buffStacks, tickSuffix);
        AddEffectDetail(tooltipDetails, buffTooltipLabelStamina, buffDefinition.buffAlterStamina * buffStacks, tickSuffix);
        AddEffectDetail(tooltipDetails, buffTooltipLabelHunger, buffDefinition.buffAlterHunger * buffStacks, tickSuffix);
        AddEffectDetail(tooltipDetails, buffTooltipLabelThirst, buffDefinition.buffAlterThirst * buffStacks, tickSuffix);
        AddEffectDetail(tooltipDetails, buffTooltipLabelToxic, buffDefinition.buffAlterToxic * buffStacks, tickSuffix);

        // Every buff stat is listed from its enum, so new stats appear without changes here
        foreach (enumBuffStat buffStat in buffTooltipStats)
        {
            float percentChange = (GetStatMultiplier(buffStat) - 1f) * buffTooltipPercentScale;
            AddEffectDetail(tooltipDetails, F_Utility_Helper_Gui.FormatDisplayName(buffStat.ToString()), percentChange, buffTooltipPercentSuffix);
        }

        return tooltipDetails;
    }

    // Lists a signed change coloured by its sign, skipping stats the buff doesn't affect
    private static void AddEffectDetail(List<F_ItemTooltipDetail> tooltipDetails, string statLabel, float statChange, string valueSuffix)
    {
        if (Mathf.Approximately(statChange, 0f))
        {
            return;
        }

        string changeText = statChange.ToString(buffTooltipChangeFormat, CultureInfo.InvariantCulture) + valueSuffix;
        tooltipDetails.Add(new F_ItemTooltipDetail(statLabel, F_Utility_Helper_Gui.ColourTextBySign(changeText, statChange)));
    }

    /// <summary>Counts down the timer and applies every tick that is due.</summary>
    /// <param name="deltaTime">Seconds passed.</param>
    /// <param name="buffOwner">The character the buff is on.</param>
    public void Advance(float deltaTime, F_Character buffOwner)
    {
        float elapsedTime = deltaTime;
        if (!buffDefinition.buffFeatureIsInfiniteDuration)
        {
            elapsedTime = Mathf.Min(deltaTime, buffTimeLeft);
            buffTimeLeft -= elapsedTime;
        }

        buffTickTimer += elapsedTime;
        while (buffTickTimer + buffTickTolerance >= buffDefinition.TickDelay && buffStacks > 0 && !buffOwner.IsDead)
        {
            buffTickTimer -= buffDefinition.TickDelay;
            ApplyTick(buffOwner);
        }
    }

    // Ticks are credited to nobody, so damage over time neither alerts NPCs nor reveals where the attacker is. The
    // attacker's typeless damage dealt multiplier still counts, matching the damage type ChangeHealth deals.
    private void ApplyTick(F_Character buffOwner)
    {
        float healthChange = buffDefinition.buffAlterHealth * buffStacks;
        if (healthChange < 0f)
        {
            healthChange *= F_Utility_Helper_Damage.GetDamageDealtMultiplier(buffOwner, buffSource, enumDamageType.Typeless);
        }

        buffOwner.ApplyStatChanges(
            healthChange,
            buffDefinition.buffAlterStamina * buffStacks,
            buffDefinition.buffAlterHunger * buffStacks,
            buffDefinition.buffAlterThirst * buffStacks,
            buffDefinition.buffAlterToxic * buffStacks);
    }
}
