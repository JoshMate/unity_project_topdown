using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// An item used up when activated from the inventory context menu or a quick slot hotkey. After its use delay it changes
/// the user's stats (positive values add up to the stat's maximum, negative values remove down to zero) and one is consumed.
/// </summary>
public class F_Item_Consumable : F_Item
{
    [Header("Constants Private")]
    private const float consumableUseTimeDelayMin = 0f;
    private const string consumableTooltipChangeFormat = "+0.##;-0.##";
    private const string consumableTooltipTimeFormat = "0.##";
    private const string consumableTooltipTimeSuffix = "s";
    private const string consumableTooltipLabelUseTime = "Use Time";
    private const string consumableTooltipLabelHealth = "Health";
    private const string consumableTooltipLabelStamina = "Stamina";
    private const string consumableTooltipLabelHunger = "Hunger";
    private const string consumableTooltipLabelThirst = "Thirst";
    private const string consumableTooltipLabelToxic = "Toxic";
    private const int consumableUseActionMenuIndex = 0;
    private const EnumSoundType consumableSoundType = EnumSoundType.Spatial;
    private const EnumSoundLoudness consumableSoundUseLoudness = EnumSoundLoudness.EffectImpactTiny;
    private const float consumableSoundVolume = 100f;
    // Applied when an item type that isn't a consumable type is selected
    private const enumItemType consumableDefaultItemType = enumItemType.ConsumableUtility;

    [Header("Consumable Stats")]
    // Seconds after activating before the effects apply and the item is consumed; the player's hands are busy meanwhile
    public float consumableUseTimeDelay = 1f;
    // Health added (up to max) when positive, removed (down to zero) when negative
    public float consumableHealthChange = 0f;
    // Stamina added (up to max) when positive, removed (down to zero) when negative
    public float consumableStaminaChange = 0f;
    // Hunger added (up to max) when positive, removed (down to zero) when negative
    public float consumableHungerChange = 0f;
    // Thirst added (up to max) when positive, removed (down to zero) when negative
    public float consumableThirstChange = 0f;
    // Toxic added (up to max) when positive, removed (down to zero) when negative
    public float consumableToxicChange = 0f;

    [Header("Consumable Buffs")]
    // Buffs given to or removed from the user, applied in order after the stat changes
    public List<F_Buff_Change> consumableBuffChanges = new List<F_Buff_Change>();

    [Header("Consumable Art")]
    // Played at the user when they start using the consumable
    [FormerlySerializedAs("consumableSoundUse")]
    public AudioClip consumableSoundUseStart;
    // Played at the user when the use delay is over and the effects are applied
    public AudioClip consumableSoundUseFinish;

    /// <summary>Consumables can always be used.</summary>
    public override bool IsUsable => true;

    /// <summary>Seconds between starting to use this consumable and its effects being applied.</summary>
    public override float ItemUseDelay => Mathf.Max(consumableUseTimeDelayMin, consumableUseTimeDelay);

    /// <summary>Keeps the item type as one of the consumable types, so it fits quick slots, and the use delay non-negative.</summary>
    protected override void ValidateItemData()
    {
        base.ValidateItemData();
        if (!F_Utility_Helper_Inventory.IsConsumableItemType(itemType))
        {
            itemType = consumableDefaultItemType;
        }

        consumableUseTimeDelay = Mathf.Max(consumableUseTimeDelayMin, consumableUseTimeDelay);
    }

    /// <summary>Plays the use start sound at the user, credited to them, when one is assigned.</summary>
    /// <param name="itemUser">The character starting to use the consumable.</param>
    public override void OnItemUseStarted(F_Character itemUser)
    {
        PlayConsumableSound(consumableSoundUseStart, itemUser);
    }

    // Plays a consumable sound at the user, credited to them, when both are present
    private void PlayConsumableSound(AudioClip consumableSound, F_Character itemUser)
    {
        if (consumableSound == null || itemUser == null)
        {
            return;
        }

        F_Logic_Audio.PlaySound(consumableSound, consumableSoundType, consumableSoundUseLoudness,
            consumableSoundVolume, itemUser.transform.position, itemUser.gameObject);
    }

    /// <summary>Applies every configured stat and buff change to the user; hunger and thirst only apply to the player.</summary>
    /// <param name="itemUser">The character using the consumable.</param>
    /// <returns>True when the consumable should be consumed.</returns>
    public override bool ApplyUseEffects(F_Character itemUser)
    {
        if (itemUser == null || itemUser.IsDead)
        {
            return false;
        }

        PlayConsumableSound(consumableSoundUseFinish, itemUser);
        itemUser.ApplyStatChanges(consumableHealthChange, consumableStaminaChange, consumableHungerChange,
            consumableThirstChange, consumableToxicChange, itemUser.gameObject);
        foreach (F_Buff_Change buffChange in consumableBuffChanges)
        {
            buffChange.Apply(itemUser, itemUser.gameObject);
        }

        return true;
    }

    /// <summary>Adds the Use action at the top of the shared item actions.</summary>
    public override List<enumItemContextAction> GetContextMenuActions()
    {
        List<enumItemContextAction> contextActions = base.GetContextMenuActions();
        contextActions.Insert(consumableUseActionMenuIndex, enumItemContextAction.Use);
        return contextActions;
    }

    /// <summary>Adds the use time and every non-zero stat change on top of the generic item tooltip details.</summary>
    public override List<F_ItemTooltipDetail> GetTooltipDetails()
    {
        List<F_ItemTooltipDetail> tooltipDetails = base.GetTooltipDetails();
        tooltipDetails.Add(new F_ItemTooltipDetail(
            consumableTooltipLabelUseTime,
            ItemUseDelay.ToString(consumableTooltipTimeFormat, CultureInfo.InvariantCulture) + consumableTooltipTimeSuffix));
        AddStatChangeDetail(tooltipDetails, consumableTooltipLabelHealth, consumableHealthChange);
        AddStatChangeDetail(tooltipDetails, consumableTooltipLabelStamina, consumableStaminaChange);
        AddStatChangeDetail(tooltipDetails, consumableTooltipLabelHunger, consumableHungerChange);
        AddStatChangeDetail(tooltipDetails, consumableTooltipLabelThirst, consumableThirstChange);
        AddStatChangeDetail(tooltipDetails, consumableTooltipLabelToxic, consumableToxicChange);
        return tooltipDetails;
    }

    /// <summary>Returns the buffs this consumable gives or removes.</summary>
    public override IReadOnlyList<F_Buff_Change> GetTooltipBuffChanges() => consumableBuffChanges;

    // Lists a signed stat change, skipping stats the consumable doesn't affect
    private static void AddStatChangeDetail(List<F_ItemTooltipDetail> tooltipDetails, string statLabel, float statChange)
    {
        if (Mathf.Approximately(statChange, 0f))
        {
            return;
        }

        tooltipDetails.Add(new F_ItemTooltipDetail(statLabel, statChange.ToString(consumableTooltipChangeFormat, CultureInfo.InvariantCulture)));
    }
}
