using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;

/// <summary>Character info page listing the player's current stats, including everything currently affecting them. Hovering a stat explains it.</summary>
/// <remarks>To show another stat, add one line to BuildContent and a description for its tooltip.</remarks>
public class F_GUI_CharacterTab_Stats : F_GUI_CharacterTab
{
    [Header("Constants Private")]
    private const float statsPercentScale = 100f;
    private const float statsMultiplierUnchanged = 1f;
    private const string statsFormatNumber = "{0:0.##}";
    private const string statsFormatPercent = "{0:0.#}%";
    private const string statsFormatSpeed = "{0:0.##} m/s";
    private const string statsFormatPerSecond = "{0:0.##} / s";
    private const string statsFormatSeconds = "{0:0.##} s";
    private const string statsRowPrefix = "Stat_";
    private const string statsHeadingPrefix = "Heading_";
    private const string statsPaddingName = "Category_Padding";
    private const string statsSeparatorSuffix = "_Separator";
    private const string statsLabelSuffix = "_Label";
    private const string statsBarSuffix = "_Bar";
    private const string statsValueSuffix = "_Value";
    // Tooltip lines
    private const string statsTooltipLabelBase = "Base";
    private const string statsTooltipLabelMaximum = "Base Maximum";
    private const string statsTooltipLabelCurrent = "Current";
    private const string statsTooltipLabelEffects = "Effects";
    private const string statsTooltipLabelDrain = "Natural Drain";
    private const string statsTooltipNoEffects = "None";
    // Tooltip titles for rows whose label only makes sense under its heading; {0} is the damage type
    private const string statsTitleResistance = "{0} Resistance";
    private const string statsTitleDamage = "{0} Damage";
    // Tooltip descriptions; {0} is the damage type in lower case
    private const string statsDescriptionHealth = "How much damage you can take. You die when it reaches zero.";
    private const string statsDescriptionStamina = "Spent by sprinting and melee attacks, and recovers while you rest. At half or below, thirst drains twice as fast.";
    private const string statsDescriptionHunger = "Staying well fed improves healing. Going hungry weakens healing and lowers carry weight, and at zero you lose health. Drains twice as fast while health is at half or below.";
    private const string statsDescriptionThirst = "Staying hydrated speeds up stamina regen. Going thirsty slows it, and at zero you lose health. Drains twice as fast while stamina is at half or below.";
    private const string statsDescriptionToxic = "Toxic damage builds this up instead of taking your health. Lower is better.";
    private const string statsDescriptionResistance = "Reduces the {0} damage you take. At 100% you are immune.";
    private const string statsDescriptionSpeedMove = "How fast you walk. Moving faster makes louder footsteps.";
    private const string statsDescriptionSpeedSprint = "How fast you move while sprinting, which uses stamina and makes louder footsteps.";
    private const string statsDescriptionSpeedSneak = "How fast you move while sneaking, which makes quieter footsteps.";
    private const string statsDescriptionStaminaRegen = "How much stamina you recover each second while resting.";
    private const string statsDescriptionStaminaDelay = "How long after using stamina it starts to recover. Lower is better.";
    private const string statsDescriptionStaminaCost = "How much stamina sprinting uses each second. Lower is better.";
    private const string statsDescriptionHealing = "How much health you get from all healing. Above 100% you heal more, below it you heal less.";
    private const string statsDescriptionCarryWeight = "The most weight you can carry before you are overloaded.";
    private const string statsDescriptionInventorySlots = "How many inventory slots you can use.";
    private const string statsDescriptionDamage = "How much {0} damage you deal to others. Above 100% you deal more, below it you deal less.";

    [Header("Privates")]
    // One per row, each updating that row from the player
    private readonly List<Action<F_PlayerStats>> statsRowRefreshers = new List<Action<F_PlayerStats>>();
    // The player last shown, read by the tooltips
    private F_PlayerStats statsPlayer;

    protected override void BuildContent(RectTransform contentRect)
    {
        AddHeading(contentRect, "Vitals");
        AddVital(contentRect, "Health", statsDescriptionHealth, F_Utility_Config_Gui.cfgGuiColourBarHealth,
            stats => stats.entStatHealth, stats => stats.entStatHealthMax, buff => buff.buffAlterHealth);
        AddVital(contentRect, "Stamina", statsDescriptionStamina, F_Utility_Config_Gui.cfgGuiColourBarStamina,
            stats => stats.characterStatStamina, stats => stats.characterStatStaminaMax, buff => buff.buffAlterStamina);
        AddVital(contentRect, "Hunger", statsDescriptionHunger, F_Utility_Config_Gui.cfgGuiColourBarHunger,
            stats => stats.playerStatHunger, stats => stats.playerStatHungerMax, buff => buff.buffAlterHunger, stats => stats.HungerDrainDelayCurrent);
        AddVital(contentRect, "Thirst", statsDescriptionThirst, F_Utility_Config_Gui.cfgGuiColourBarThirst,
            stats => stats.playerStatThirst, stats => stats.playerStatThirstMax, buff => buff.buffAlterThirst, stats => stats.ThirstDrainDelayCurrent);
        AddVital(contentRect, "Toxic", statsDescriptionToxic, F_Utility_Config_Gui.cfgGuiColourBarToxic,
            stats => stats.characterStatToxic, stats => stats.characterStatToxicMax, buff => buff.buffAlterToxic, null, true);

        AddHeading(contentRect, "Resistances");
        foreach (enumDamageType damageType in F_Utility_Config_Damage.cfgDamageResistibleTypes)
        {
            AddResistance(contentRect, damageType);
        }

        AddHeading(contentRect, "Movement");
        AddStat(contentRect, "Move Speed", statsDescriptionSpeedMove, statsFormatSpeed,
            stats => stats.characterStatSpeedMove, stats => stats.SpeedMoveCurrent, enumBuffStat.Speed);
        AddStat(contentRect, "Sprint Speed", statsDescriptionSpeedSprint, statsFormatSpeed,
            stats => stats.characterStatSpeedSprint, stats => stats.SpeedSprintCurrent, enumBuffStat.Speed);
        AddStat(contentRect, "Sneak Speed", statsDescriptionSpeedSneak, statsFormatSpeed,
            stats => stats.characterStatSpeedMove * F_Utility_Config_Stealth.cfgStealthSneakSpeedMultiplier, stats => stats.SpeedSneakCurrent, enumBuffStat.Speed);

        AddHeading(contentRect, "Recovery");
        AddStat(contentRect, "Stamina Regen Speed", statsDescriptionStaminaRegen, statsFormatPerSecond,
            stats => stats.StaminaRegenPerSecondBase, stats => stats.StaminaRegenPerSecond, enumBuffStat.StaminaRegenRate);
        AddStat(contentRect, "Stamina Regen Delay", statsDescriptionStaminaDelay, statsFormatSeconds,
            stats => stats.StaminaRegenStartDelayBase, stats => stats.StaminaRegenStartDelayCurrent, enumBuffStat.StaminaRegenStartDelay, true);
        AddStat(contentRect, "Sprint Stamina Cost", statsDescriptionStaminaCost, statsFormatPerSecond,
            stats => stats.StaminaSprintDrainPerSecond, stats => stats.StaminaSprintDrainPerSecond);
        AddMultiplier(contentRect, "Healing Received", "Healing Received", statsDescriptionHealing, enumBuffStat.HealsReceived);

        AddHeading(contentRect, "Carrying");
        AddStat(contentRect, "Max Carry Weight", statsDescriptionCarryWeight, statsFormatNumber,
            stats => stats.playerStatWeightMax, stats => stats.WeightMaxCurrent, enumBuffStat.MaxCarryWeight);
        AddStat(contentRect, "Inventory Slots", statsDescriptionInventorySlots, statsFormatNumber,
            stats => stats.playerStatInventorySlotsAvailable, stats => stats.playerStatInventorySlotsAvailable);

        AddHeading(contentRect, "Damage Dealt");
        AddDamageDealt(contentRect, enumDamageType.Melee, enumBuffStat.DamageDealtMelee);
        AddDamageDealt(contentRect, enumDamageType.Bullet, enumBuffStat.DamageDealtBullet);
        AddDamageDealt(contentRect, enumDamageType.Energy, enumBuffStat.DamageDealtEnergy);
        AddDamageDealt(contentRect, enumDamageType.Fire, enumBuffStat.DamageDealtFire);
        AddDamageDealt(contentRect, enumDamageType.Explosive, enumBuffStat.DamageDealtExplosive);
        AddDamageDealt(contentRect, enumDamageType.Toxic, enumBuffStat.DamageDealtToxic);
        AddCategoryPadding(contentRect);
    }

    /// <summary>Updates every stat.</summary>
    /// <param name="playerStats">The player to show.</param>
    public override void Refresh(F_PlayerStats playerStats)
    {
        statsPlayer = playerStats;
        foreach (Action<F_PlayerStats> refreshRow in statsRowRefreshers)
        {
            refreshRow(playerStats);
        }
    }

    private static void AddHeading(RectTransform contentRect, string heading)
    {
        string headingName = statsHeadingPrefix + heading;
        AddCategoryPadding(contentRect);
        TMP_Text headingText = F_Utility_Helper_Gui.CreateText(headingName, contentRect, heading, enumGuiTextStyle.Heading, TextAlignmentOptions.BottomLeft);
        F_Utility_Helper_Gui.SetPreferredHeight(headingText, F_Utility_Config_Gui.cfgGuiOptionHeight);
        F_Utility_Helper_Gui.SetPreferredHeight(F_Utility_Helper_Gui.CreateSeparator(headingName + statsSeparatorSuffix, contentRect), F_Utility_Config_Gui.cfgGuiBorderThicknessThin);
        AddCategoryPadding(contentRect);
    }

    private static void AddCategoryPadding(RectTransform contentRect)
    {
        F_Utility_Helper_Gui.SetPreferredHeight(F_Utility_Helper_Gui.CreateRect(statsPaddingName, contentRect), F_Utility_Config_Gui.cfgGuiStatCategoryPadding);
    }

    // A coloured bar like the HUD's, with the minimum, current and maximum values on it. The drain delay is the seconds
    // between each point lost naturally, for vitals that drain by themselves
    private void AddVital(RectTransform contentRect, string label, string description, Color barColour, Func<F_PlayerStats, float> getValue,
        Func<F_PlayerStats, float> getValueMax, Func<F_Buff, float> getBuffAlter, Func<F_PlayerStats, float> getDrainDelay = null, bool isLowerBetter = false)
    {
        RectTransform rowRect = CreateRow(contentRect, label, F_Utility_Config_Gui.cfgGuiBarHeight);
        F_GUI_HUD_Bar statBar = F_Utility_Helper_Gui.CreateBar(rowRect.name + statsBarSuffix, rowRect, enumGuiFrameStyle.Bar).gameObject.AddComponent<F_GUI_HUD_Bar>();
        PlaceInRow((RectTransform)statBar.transform, F_Utility_Config_Gui.cfgGuiStatLabelFraction, 1f);
        statBar.SetFillColour(barColour);
        statsRowRefreshers.Add(stats => statBar.SetStatRange(getValue(stats), getValueMax(stats)));

        AddTooltip(rowRect, label, description, statsTooltipLabelMaximum, statsFormatNumber, getValueMax, getValue, (stats, effectDetails) =>
        {
            if (getDrainDelay != null)
            {
                F_Buff_Active.AddTickDetail(effectDetails, statsTooltipLabelDrain, -F_PlayerStats.playerSurvivalStepAmount, getDrainDelay(stats));
            }

            foreach (F_Buff_Active activeBuff in stats.CharacterBuffs.ActiveBuffs)
            {
                activeBuff.AddAlterDetail(effectDetails, activeBuff.Definition.buffName, getBuffAlter(activeBuff.Definition), isLowerBetter);
            }
        });
    }

    // A white bar that is full at 100%. The percentage sits beside it, as it would be unreadable on top of the fill
    private void AddResistance(RectTransform contentRect, enumDamageType damageType)
    {
        string damageName = F_Utility_Helper_Gui.FormatDisplayName(damageType.ToString());
        RectTransform rowRect = CreateRow(contentRect, damageName, F_Utility_Config_Gui.cfgGuiStatRowHeight);
        F_GUI_Bar resistanceBar = F_Utility_Helper_Gui.CreateBar(rowRect.name + statsBarSuffix, rowRect, enumGuiFrameStyle.Bar);
        PlaceInRow((RectTransform)resistanceBar.transform, F_Utility_Config_Gui.cfgGuiStatLabelFraction, F_Utility_Config_Gui.cfgGuiStatBarEndFraction);
        resistanceBar.SetFillColour(F_Utility_Config_Colours.cfgColourWhite);
        TMP_Text valueText = CreateValueText(rowRect, F_Utility_Config_Gui.cfgGuiStatBarEndFraction);

        float shownResistance = float.NaN;
        statsRowRefreshers.Add(stats =>
        {
            float resistance = F_Utility_Helper_Damage.GetResistance(stats, damageType);
            if (resistance != shownResistance)
            {
                shownResistance = resistance;
                resistanceBar.SetFill(resistance);
                valueText.text = FormatValue(statsFormatPercent, resistance * statsPercentScale);
            }
        });

        AddTooltip(rowRect, string.Format(statsTitleResistance, damageName), string.Format(statsDescriptionResistance, damageName.ToLowerInvariant()),
            statsTooltipLabelBase, statsFormatPercent,
            stats => F_Utility_Helper_Damage.TryGetBaseResistance(stats, damageType, out float baseResistance, out _) ? baseResistance * statsPercentScale : 0f,
            stats => F_Utility_Helper_Damage.GetResistance(stats, damageType) * statsPercentScale,
            (stats, effectDetails) =>
            {
                if (F_Utility_Helper_Damage.TryGetBaseResistance(stats, damageType, out _, out enumBuffStat resistanceStat))
                {
                    AddMultiplierDetails(stats, effectDetails, resistanceStat, false);
                }
            });
    }

    private void AddDamageDealt(RectTransform contentRect, enumDamageType damageType, enumBuffStat buffStat)
    {
        string damageName = F_Utility_Helper_Gui.FormatDisplayName(damageType.ToString());
        AddMultiplier(contentRect, damageName, string.Format(statsTitleDamage, damageName), string.Format(statsDescriptionDamage, damageName.ToLowerInvariant()), buffStat);
    }

    // A stat that is only a buff multiplier, shown as a percentage of normal
    private void AddMultiplier(RectTransform contentRect, string label, string tooltipTitle, string description, enumBuffStat buffStat)
    {
        AddStat(contentRect, label, description, statsFormatPercent, stats => statsPercentScale,
            stats => stats.GetStatMultiplier(buffStat) * statsPercentScale, buffStat, false, tooltipTitle);
    }

    // A label and number. With a buff stat, the number turns green while that stat is improved and red while it is worsened
    private void AddStat(RectTransform contentRect, string label, string description, string valueFormat, Func<F_PlayerStats, float> getValueBase,
        Func<F_PlayerStats, float> getValue, enumBuffStat? buffStat = null, bool isLowerBetter = false, string tooltipTitle = null)
    {
        RectTransform rowRect = CreateRow(contentRect, label, F_Utility_Config_Gui.cfgGuiStatRowHeight);
        TMP_Text valueText = CreateValueText(rowRect, F_Utility_Config_Gui.cfgGuiStatLabelFraction);

        float shownValue = float.NaN;
        float shownMultiplier = float.NaN;
        statsRowRefreshers.Add(stats =>
        {
            float value = getValue(stats);
            float multiplier = buffStat.HasValue ? stats.GetStatMultiplier(buffStat.Value) : statsMultiplierUnchanged;
            if (value != shownValue || multiplier != shownMultiplier)
            {
                shownValue = value;
                shownMultiplier = multiplier;
                float improvement = isLowerBetter ? statsMultiplierUnchanged - multiplier : multiplier - statsMultiplierUnchanged;
                valueText.text = F_Utility_Helper_Gui.ColourTextBySign(FormatValue(valueFormat, value), improvement);
            }
        });

        AddTooltip(rowRect, tooltipTitle ?? label, description, statsTooltipLabelBase, valueFormat, getValueBase, getValue, (stats, effectDetails) =>
        {
            if (buffStat.HasValue)
            {
                AddMultiplierDetails(stats, effectDetails, buffStat.Value, isLowerBetter);
            }
        });
    }

    // Shows a stat's base value, everything affecting it and the resulting value while its row is hovered
    private void AddTooltip(RectTransform rowRect, string title, string description, string baseLabel, string valueFormat,
        Func<F_PlayerStats, float> getValueBase, Func<F_PlayerStats, float> getValue, Action<F_PlayerStats, List<F_ItemTooltipDetail>> addEffectDetails)
    {
        F_GUI_TooltipTrigger.Add(rowRect, title, description, () =>
        {
            List<F_ItemTooltipDetail> tooltipDetails = new List<F_ItemTooltipDetail>();
            if (statsPlayer == null)
            {
                return tooltipDetails;
            }

            tooltipDetails.Add(new F_ItemTooltipDetail(baseLabel, FormatValue(valueFormat, getValueBase(statsPlayer))));
            int detailCountBeforeEffects = tooltipDetails.Count;
            addEffectDetails(statsPlayer, tooltipDetails);
            if (tooltipDetails.Count == detailCountBeforeEffects)
            {
                tooltipDetails.Add(new F_ItemTooltipDetail(statsTooltipLabelEffects, statsTooltipNoEffects));
            }

            tooltipDetails.Add(new F_ItemTooltipDetail(statsTooltipLabelCurrent, FormatValue(valueFormat, getValue(statsPlayer))));
            return tooltipDetails;
        });
    }

    // One line per active buff that multiplies the stat
    private static void AddMultiplierDetails(F_PlayerStats stats, List<F_ItemTooltipDetail> effectDetails, enumBuffStat buffStat, bool isLowerBetter)
    {
        foreach (F_Buff_Active activeBuff in stats.CharacterBuffs.ActiveBuffs)
        {
            activeBuff.AddMultiplierDetail(effectDetails, activeBuff.Definition.buffName, buffStat, isLowerBetter);
        }
    }

    private static RectTransform CreateRow(RectTransform contentRect, string label, float rowHeight)
    {
        RectTransform rowRect = F_Utility_Helper_Gui.CreateRect(statsRowPrefix + label, contentRect);
        F_Utility_Helper_Gui.SetPreferredHeight(rowRect, rowHeight);
        TMP_Text labelText = F_Utility_Helper_Gui.CreateText(rowRect.name + statsLabelSuffix, rowRect, label, enumGuiTextStyle.BodyMuted, TextAlignmentOptions.MidlineLeft);
        PlaceInRow(labelText.rectTransform, 0f, F_Utility_Config_Gui.cfgGuiStatLabelFraction);
        return rowRect;
    }

    // Right-aligned text from a fraction of the row's width to its end
    private static TMP_Text CreateValueText(RectTransform rowRect, float fromFraction)
    {
        TMP_Text valueText = F_Utility_Helper_Gui.CreateText(rowRect.name + statsValueSuffix, rowRect, string.Empty, enumGuiTextStyle.Body, TextAlignmentOptions.MidlineRight);
        PlaceInRow(valueText.rectTransform, fromFraction, 1f);
        return valueText;
    }

    // Stretches an element between two fractions of the row's width
    private static void PlaceInRow(RectTransform elementRect, float fromFraction, float toFraction)
    {
        F_Utility_Helper_Gui.StretchRect(elementRect);
        elementRect.anchorMin = new Vector2(fromFraction, 0f);
        elementRect.anchorMax = new Vector2(toFraction, 1f);
    }

    private static string FormatValue(string valueFormat, float value)
    {
        return string.Format(CultureInfo.InvariantCulture, valueFormat, value);
    }
}
