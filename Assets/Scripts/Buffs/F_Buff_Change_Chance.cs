using System;
using System.Globalization;
using UnityEngine;

/// <summary>A buff change that only happens some of the time, rolled separately each time it is applied. Used by weapons.</summary>
[Serializable]
public class F_Buff_Change_Chance : F_Buff_Change
{
    [Header("Constants Private")]
    private const float buffChangeChanceMin = 0f;
    private const float buffChangeChanceMax = 100f;
    private const string buffChangeChanceFormat = "{0} ({1:0.##}%)";

    [Header("Buff Change Chance")]
    // Percent chance that this buff change is applied
    [Range(buffChangeChanceMin, buffChangeChanceMax)] public float buffChangeChance = buffChangeChanceMax;

    /// <summary>Returns the buff change text followed by its chance, e.g. "Bleeding: +1 Stack (25%)".</summary>
    public override string GetTooltipText()
    {
        return string.Format(CultureInfo.InvariantCulture, buffChangeChanceFormat, base.GetTooltipText(), buffChangeChance);
    }

    /// <summary>Rolls this buff's chance, and gives or removes the buff when it succeeds.</summary>
    /// <param name="target">The character to change.</param>
    /// <param name="source">The object responsible, may be null.</param>
    public override void Apply(F_Character target, GameObject source = null)
    {
        if (F_Utility_Helper_Random.RollChance(buffChangeChance / buffChangeChanceMax))
        {
            base.Apply(target, source);
        }
    }

    /// <summary>Unity zeroes the first entry added to an empty list, so entries with no buff yet start at full chance.</summary>
    public override void ValidateData()
    {
        base.ValidateData();
        if (buffChangeBuff == null && buffChangeChance <= buffChangeChanceMin)
        {
            buffChangeChance = buffChangeChanceMax;
        }
    }
}
