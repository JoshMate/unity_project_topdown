using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>One level of a stat and the buff a character has while the stat is there.</summary>
[Serializable]
public class F_Buff_Stage
{
    [Header("Constants Private")]
    private const float stagePercentMin = 0f;
    private const float stagePercentMax = 100f;

    [Header("Buff Stage")]
    // Should have infinite duration, as the stage decides when it ends
    public F_Buff stageBuff;
    public enumBuffStageCondition stageCondition = enumBuffStageCondition.Below;
    // Percentage of the stat's maximum that the condition compares against
    [Range(stagePercentMin, stagePercentMax)] public float stagePercent = stagePercentMax;

    /// <summary>Returns whether a stat is within this stage.</summary>
    /// <param name="statValue">The stat's current value.</param>
    /// <param name="statValueMax">The stat's maximum value.</param>
    public bool IsMet(float statValue, float statValueMax)
    {
        float statThreshold = statValueMax * stagePercent / stagePercentMax;
        switch (stageCondition)
        {
            case enumBuffStageCondition.AtOrBelow: return statValue <= statThreshold;
            case enumBuffStageCondition.Below: return statValue < statThreshold;
            case enumBuffStageCondition.Above: return statValue > statThreshold;
            case enumBuffStageCondition.AtOrAbove: return statValue >= statThreshold;
            default: return false;
        }
    }
}

/// <summary>
/// Keeps a character on the one buff that matches the level of a stat, such as hunger or thirst. Add one of these per
/// stat to a character and call Refresh every frame.
/// </summary>
[Serializable]
public class F_Buff_Stages
{
    [Header("Buff Stages")]
    // Checked from the top and the first match wins, so list the lowest levels first. No buff is given when none match
    // or when the matching stage has no buff set
    public List<F_Buff_Stage> stagesList = new List<F_Buff_Stage>();

    [Header("Constants Public")]
    // Returned by FindStageIndex when the stat is not in any stage
    public const int stagesIndexNone = -1;

    [Header("Privates")]
    private F_Buff stagesCurrentBuff;

    /// <summary>Swaps the character's buff when the stat has moved to another stage.</summary>
    /// <param name="target">The character to give the buff to.</param>
    /// <param name="statValue">The stat's current value.</param>
    /// <param name="statValueMax">The stat's maximum value; nothing changes while it is zero or below.</param>
    public void Refresh(F_Character target, float statValue, float statValueMax)
    {
        if (target.CharacterBuffs == null || statValueMax <= 0f)
        {
            return;
        }

        F_Buff matchingBuff = FindMatchingBuff(statValue, statValueMax);
        if (stagesCurrentBuff != null && stagesCurrentBuff != matchingBuff)
        {
            target.CharacterBuffs.RemoveBuff(stagesCurrentBuff);
        }

        stagesCurrentBuff = matchingBuff;
        // Also gives the buff back if something else removed it while the stat is still in this stage
        if (matchingBuff != null && !target.CharacterBuffs.HasBuff(matchingBuff))
        {
            target.CharacterBuffs.ApplyBuff(matchingBuff);
        }
    }

    /// <summary>Returns the position in the list of the stage a stat is in, or stagesIndexNone when none match.</summary>
    /// <param name="statValue">The stat's current value.</param>
    /// <param name="statValueMax">The stat's maximum value.</param>
    public int FindStageIndex(float statValue, float statValueMax)
    {
        return stagesList.FindIndex(stage => stage.IsMet(statValue, statValueMax));
    }

    private F_Buff FindMatchingBuff(float statValue, float statValueMax)
    {
        int stageIndex = FindStageIndex(statValue, statValueMax);
        return stageIndex == stagesIndexNone ? null : stagesList[stageIndex].stageBuff;
    }
}
