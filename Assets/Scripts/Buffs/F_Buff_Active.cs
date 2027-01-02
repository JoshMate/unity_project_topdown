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

        AddAlterDetail(tooltipDetails, buffTooltipLabelHealth, buffDefinition.buffAlterHealth);
        AddAlterDetail(tooltipDetails, buffTooltipLabelStamina, buffDefinition.buffAlterStamina);
        AddAlterDetail(tooltipDetails, buffTooltipLabelHunger, buffDefinition.buffAlterHunger);
        AddAlterDetail(tooltipDetails, buffTooltipLabelThirst, buffDefinition.buffAlterThirst);
        AddAlterDetail(tooltipDetails, buffTooltipLabelToxic, buffDefinition.buffAlterToxic);

        // Every buff stat is listed from its enum, so new stats appear without changes here
        foreach (enumBuffStat buffStat in buffTooltipStats)
        {
            AddMultiplierDetail(tooltipDetails, F_Utility_Helper_Gui.FormatDisplayName(buffStat.ToString()), buffStat);
        }

        return tooltipDetails;
    }

    /// <summary>Lists what this buff multiplies a stat by, as a percentage change; adds nothing when it doesn't affect the stat.</summary>
    /// <param name="tooltipDetails">The list to add to.</param>
    /// <param name="label">The text before the change.</param>
    /// <param name="buffStat">The stat being multiplied.</param>
    /// <param name="isLowerBetter">Whether a decrease is good, which swaps the colours.</param>
    public void AddMultiplierDetail(List<F_ItemTooltipDetail> tooltipDetails, string label, enumBuffStat buffStat, bool isLowerBetter = false)
    {
        AddEffectDetail(tooltipDetails, label, (GetStatMultiplier(buffStat) - 1f) * buffTooltipPercentScale, buffTooltipPercentSuffix, isLowerBetter);
    }

    /// <summary>Lists what this buff adds to a stat every tick, across all stacks; adds nothing when it doesn't affect the stat.</summary>
    /// <param name="tooltipDetails">The list to add to.</param>
    /// <param name="label">The text before the change.</param>
    /// <param name="alterPerStack">The definition's Buff Alter value for the stat.</param>
    /// <param name="isLowerBetter">Whether a decrease is good, which swaps the colours.</param>
    public void AddAlterDetail(List<F_ItemTooltipDetail> tooltipDetails, string label, float alterPerStack, bool isLowerBetter = false)
    {
        AddTickDetail(tooltipDetails, label, alterPerStack * buffStacks, buffDefinition.TickDelay, isLowerBetter);
    }

    /// <summary>Lists a change that repeats, e.g. "-1 every 30s"; adds nothing when the change is zero.</summary>
    /// <param name="tooltipDetails">The list to add to.</param>
    /// <param name="label">The text before the change.</param>
    /// <param name="tickChange">Signed change per tick.</param>
    /// <param name="tickDelay">Seconds between ticks.</param>
    /// <param name="isLowerBetter">Whether a decrease is good, which swaps the colours.</param>
    public static void AddTickDetail(List<F_ItemTooltipDetail> tooltipDetails, string label, float tickChange, float tickDelay, bool isLowerBetter = false)
    {
        AddEffectDetail(tooltipDetails, label, tickChange, string.Format(CultureInfo.InvariantCulture, buffTooltipTickSuffixFormat, tickDelay), isLowerBetter);
    }

    // Lists a signed change coloured by whether it is good, skipping stats that aren't affected
    private static void AddEffectDetail(List<F_ItemTooltipDetail> tooltipDetails, string statLabel, float statChange, string valueSuffix, bool isLowerBetter)
    {
        if (Mathf.Approximately(statChange, 0f))
        {
            return;
        }

        string changeText = statChange.ToString(buffTooltipChangeFormat, CultureInfo.InvariantCulture) + valueSuffix;
        tooltipDetails.Add(new F_ItemTooltipDetail(statLabel, F_Utility_Helper_Gui.ColourTextBySign(changeText, isLowerBetter ? -statChange : statChange)));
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
