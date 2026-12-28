using System.Collections.Generic;
using UnityEngine;

public static class F_Utility_Helper_Random
{
    [Header("Constants Private")]
    // How many rolls the bell, cliff and ramp curves combine; more rolls favour the middle, low or high values more strongly
    private const int randomCurveRollCount = 3;
    private const float randomChanceNever = 0f;
    private const float randomChanceAlways = 1f;

    /// <summary>Rolls a chance from 0 (never) to 1 (always); 0 and 1 are guaranteed outcomes.</summary>
    /// <param name="chance">Probability of success, from 0 to 1.</param>
    /// <returns>True when the roll succeeds.</returns>
    public static bool RollChance(float chance)
    {
        if (chance <= randomChanceNever)
        {
            return false;
        }

        return chance >= randomChanceAlways || Random.value < chance;
    }

    /// <summary>Rolls a whole number between min and max (both inclusive), distributed by the given curve.</summary>
    /// <param name="minValue">The lowest value that can be returned.</param>
    /// <param name="maxValue">The highest value that can be returned; treated as minValue when lower than it.</param>
    /// <param name="curve">How the result is distributed across the range.</param>
    /// <returns>A value from minValue to maxValue.</returns>
    public static int RollIntegerInRange(int minValue, int maxValue, enumRandomCurve curve)
    {
        maxValue = Mathf.Max(minValue, maxValue);
        int possibleValueCount = maxValue - minValue + 1;
        int rolledOffset = Mathf.FloorToInt(RollNormalised(curve) * possibleValueCount);
        return Mathf.Min(minValue + rolledOffset, maxValue);
    }

    /// <summary>Picks one option with probability proportional to its weight.</summary>
    /// <param name="options">The options to pick from.</param>
    /// <param name="getWeight">Returns an option's weight; zero or below means it is never picked.</param>
    /// <returns>The picked option, or null when no option has a weight above zero.</returns>
    public static T PickWeighted<T>(IReadOnlyList<T> options, System.Func<T, float> getWeight) where T : class
    {
        float totalWeight = 0f;
        foreach (T option in options)
        {
            totalWeight += Mathf.Max(0f, getWeight(option));
        }

        float weightRoll = Random.value * totalWeight;
        T lastWeightedOption = null;
        foreach (T option in options)
        {
            float optionWeight = getWeight(option);
            if (optionWeight <= 0f)
            {
                continue;
            }

            lastWeightedOption = option;
            weightRoll -= optionWeight;
            if (weightRoll < 0f)
            {
                break;
            }
        }

        // Random.value can return exactly 1, which lands on the end of the final weighted option
        return lastWeightedOption;
    }

    // Returns a value from 0 to 1, combining several even rolls in the way the curve requires
    private static float RollNormalised(enumRandomCurve curve)
    {
        // A single roll is already even; combining several would favour part of the range
        if (curve == enumRandomCurve.Random)
        {
            return Random.value;
        }

        float rollTotal = 0f;
        float rollLowest = float.MaxValue;
        float rollHighest = float.MinValue;
        for (int rollIndex = 0; rollIndex < randomCurveRollCount; rollIndex++)
        {
            float roll = Random.value;
            rollTotal += roll;
            rollLowest = Mathf.Min(rollLowest, roll);
            rollHighest = Mathf.Max(rollHighest, roll);
        }

        switch (curve)
        {
            case enumRandomCurve.CliffCurve:
                return rollLowest;
            case enumRandomCurve.RampCurve:
                return rollHighest;
            default:
                return rollTotal / randomCurveRollCount;
        }
    }
}
