using System.Collections.Generic;
using UnityEngine;

/// <summary>Tracks the buffs on a character. Added automatically to every character (player and NPCs) by F_Character.</summary>
public class F_Character_Buffs : MonoBehaviour
{
    [Header("Constants Private")]
    private const float buffMultiplierUnchanged = 1f;

    [Header("Privates")]
    private readonly List<F_Buff_Active> buffsActive = new List<F_Buff_Active>();
    private F_Character buffsOwner;

    /// <summary>Every buff currently on this character, oldest first.</summary>
    public IReadOnlyList<F_Buff_Active> ActiveBuffs => buffsActive;

    private void Awake()
    {
        buffsOwner = GetComponent<F_Character>();
    }

    private void Update()
    {
        for (int buffIndex = buffsActive.Count - 1; buffIndex >= 0 && !buffsOwner.IsDead; buffIndex--)
        {
            F_Buff_Active activeBuff = buffsActive[buffIndex];
            activeBuff.Advance(Time.deltaTime, buffsOwner);
            if (activeBuff.IsExpired)
            {
                buffsActive.Remove(activeBuff);
            }
        }

        // The player object persists after death, so its buffs are cleared here
        if (buffsOwner.IsDead)
        {
            buffsActive.Clear();
        }
    }

    /// <summary>Gives this character stacks of a buff, following its stack behaviour when already active. Ignored when dead.</summary>
    /// <param name="buff">The buff to give.</param>
    /// <param name="stackCount">Stacks to give, capped at the buff's maximum.</param>
    /// <param name="source">The object that applied the buff, may be null.</param>
    public void ApplyBuff(F_Buff buff, int stackCount = 1, GameObject source = null)
    {
        if (buff == null || stackCount <= 0 || buffsOwner.IsDead)
        {
            return;
        }

        bool isUniqueStack = buff.buffStackBehaviour == enumBuffStackBehaviour.AddNewUniqueStack;
        F_Buff_Active activeBuff = isUniqueStack ? null : FindActiveBuff(buff);
        if (activeBuff == null)
        {
            activeBuff = new F_Buff_Active(buff);
            buffsActive.Add(activeBuff);
        }

        activeBuff.AddStacks(stackCount, source);
    }

    /// <summary>Removes stacks of a buff, ending it when none are left. Removes every stack by default.</summary>
    /// <remarks>Buffs using AddNewUniqueStack can be active several times, so stacks are taken from the oldest first.</remarks>
    /// <param name="buff">The buff to remove.</param>
    /// <param name="stackCount">Stacks to remove in total.</param>
    public void RemoveBuff(F_Buff buff, int stackCount = int.MaxValue)
    {
        int stacksToRemove = stackCount;
        int buffIndex = 0;
        while (buffIndex < buffsActive.Count && stacksToRemove > 0)
        {
            F_Buff_Active activeBuff = buffsActive[buffIndex];
            if (activeBuff.Definition == buff)
            {
                int stacksBefore = activeBuff.Stacks;
                activeBuff.RemoveStacks(stacksToRemove);
                stacksToRemove -= stacksBefore - activeBuff.Stacks;
                if (activeBuff.IsExpired)
                {
                    // The next buff moves into this index
                    buffsActive.RemoveAt(buffIndex);
                    continue;
                }
            }

            buffIndex++;
        }
    }

    /// <summary>Returns the combined multiplier of every active buff for a stat; 1 when nothing affects it.</summary>
    /// <param name="buffStat">The stat being multiplied.</param>
    public float GetStatMultiplier(enumBuffStat buffStat)
    {
        float statMultiplier = buffMultiplierUnchanged;
        for (int buffIndex = 0; buffIndex < buffsActive.Count; buffIndex++)
        {
            statMultiplier *= buffsActive[buffIndex].GetStatMultiplier(buffStat);
        }

        return statMultiplier;
    }

    /// <summary>Returns whether a buff is currently active on this character.</summary>
    /// <param name="buff">The buff to look for.</param>
    public bool HasBuff(F_Buff buff) => FindActiveBuff(buff) != null;

    private F_Buff_Active FindActiveBuff(F_Buff buff)
    {
        for (int buffIndex = 0; buffIndex < buffsActive.Count; buffIndex++)
        {
            if (buffsActive[buffIndex].Definition == buff)
            {
                return buffsActive[buffIndex];
            }
        }

        return null;
    }
}
