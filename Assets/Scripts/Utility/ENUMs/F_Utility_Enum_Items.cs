/// <summary>
/// The category of an item, used by inventory slots, loot tables and tooltips.
/// Prefabs and loot tables save the number, not the name: never change or reuse one. Entries can be reordered freely;
/// give new entries the next unused number (currently 23).
/// </summary>
public enum enumItemType
{
    Junk                    = 0,
    Material                = 1,
    Currency                = 18,
    Ammo                    = 2,
    QuestItem               = 3,

    ConsumableFood          = 19,
    ConsumableDrink         = 20,
    ConsumableMedicine      = 5,
    ConsumableUtility       = 21,

    Gadget                  = 22,
    ModWeapon               = 4,

    WeaponMeleeOneHanded    = 6,
    WeaponMeleeTwoHanded    = 7,
    WeaponFirearmSmallArm   = 8,
    WeaponFirearmLongArm    = 9,

    GearHelmet              = 10,
    GearFace                = 11,
    GearChest               = 12,
    GearLegs                = 13,
    GearGloves              = 14,
    GearBoots               = 15,
    GearBack                = 17,
    GearAccessory           = 16
}

public enum enumItemRarity
{
    Rarity00Junk,
    Rarity01Common,
    Rarity02Uncommon,
    Rarity03Rare,
    Rarity04Epic,
    Rarity05Legendary
}

public enum enumSlotType
{
    MiscAny,
    MiscActive,
    WeaponPrimary,
    WeaponSecondary,
    GearHelmet,
    GearFace,
    GearChest,
    GearLegs,
    GearGloves,
    GearBoots,
    GearAccessory,
    GearBack
}

public enum enumInventorySlotHotkeyGroup
{
    None,
    QuickSlot,
    WeaponSlot
}

/// <summary>Actions selectable from an inventory item's right-click context menu.</summary>
public enum enumItemContextAction
{
    Drop,
    Unload,
    Use
}

public enum enumItemMaxCount
{
    CountMaxSingle          = 1,

    CountMaxItemResource   = 1000,
    CountMaxItemMoney      = 1000,

    CountMaxConsumableMedical = 3,

    CountMaxAmmoPistol      = 90,
    CountMaxAmmoShotgun     = 32,
    CountMaxAmmoRifle       = 60,
    CountMaxAmmoMagnum      = 20,
    CountMaxAmmoEnergy      = 100,
    CountMaxAmmoOrdnance    = 10,
    CountMaxAmmoArrow       = 10
    
}
