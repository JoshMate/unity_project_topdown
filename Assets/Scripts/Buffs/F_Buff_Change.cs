using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A buff to give to or take from a character. Add a list of these to anything that should affect buffs, such as
/// consumables, and call Apply on each.
/// </summary>
[Serializable]
public class F_Buff_Change
{
    [Header("Constants Private")]
    private const int buffChangeStacksMin = 1;
    private const string buffChangeGiveFormat = "{0}: +{1} {2}";
    private const string buffChangeRemoveFormat = "{0}: -{1} {2}";
    private const string buffChangeRemoveAllFormat = "{0}: Removes All Stacks";
    private const string buffChangeStackSingular = "Stack";
    private const string buffChangeStackPlural = "Stacks";

    [Header("Buff Change")]
    public F_Buff buffChangeBuff;
    public enumBuffChangeType buffChangeType = enumBuffChangeType.Give;
    // Stacks to give or remove; ignored by Remove All
    [Min(buffChangeStacksMin)] public int buffChangeStacks = buffChangeStacksMin;

    /// <summary>Stacks given or removed, never below the minimum.</summary>
    public int Stacks => Mathf.Max(buffChangeStacksMin, buffChangeStacks);

    /// <summary>Returns the buff's name and how its stacks change, e.g. "Bleeding: -2 Stacks". Needs a buff to be assigned.</summary>
    public virtual string GetTooltipText()
    {
        if (buffChangeType == enumBuffChangeType.RemoveAll)
        {
            return string.Format(buffChangeRemoveAllFormat, buffChangeBuff.buffName);
        }

        string changeFormat = buffChangeType == enumBuffChangeType.Give ? buffChangeGiveFormat : buffChangeRemoveFormat;
        string stackLabel = Stacks == buffChangeStacksMin ? buffChangeStackSingular : buffChangeStackPlural;
        return string.Format(changeFormat, buffChangeBuff.buffName, Stacks, stackLabel);
    }

    /// <summary>Applies every buff change to an ent that was hit. Only characters (player and NPCs) are affected.</summary>
    /// <param name="buffChanges">The changes to apply, in order.</param>
    /// <param name="target">The ent that was hit.</param>
    /// <param name="source">The object responsible, may be null.</param>
    public static void ApplyAll(IReadOnlyList<F_Buff_Change> buffChanges, F_Ent target, GameObject source)
    {
        if (buffChanges == null || !(target is F_Character targetCharacter))
        {
            return;
        }

        foreach (F_Buff_Change buffChange in buffChanges)
        {
            buffChange.Apply(targetCharacter, source);
        }
    }

    /// <summary>Corrects invalid inspector data; call from the owner's OnValidate.</summary>
    public virtual void ValidateData()
    {
        buffChangeStacks = Stacks;
    }

    /// <summary>Gives or removes the configured buff.</summary>
    /// <param name="target">The character to change.</param>
    /// <param name="source">The object responsible, may be null.</param>
    public virtual void Apply(F_Character target, GameObject source = null)
    {
        if (target == null || target.CharacterBuffs == null || buffChangeBuff == null)
        {
            return;
        }

        switch (buffChangeType)
        {
            case enumBuffChangeType.Give:
                target.CharacterBuffs.ApplyBuff(buffChangeBuff, Stacks, source);
                break;
            case enumBuffChangeType.RemoveStacks:
                target.CharacterBuffs.RemoveBuff(buffChangeBuff, Stacks);
                break;
            case enumBuffChangeType.RemoveAll:
                target.CharacterBuffs.RemoveBuff(buffChangeBuff);
                break;
        }
    }
}
