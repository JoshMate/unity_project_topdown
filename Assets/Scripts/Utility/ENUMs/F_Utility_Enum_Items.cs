public enum enumItemType
{
    MiscJunk,
    MiscMaterial,
    MiscAmmo,
    MiscQuestItem,
    MiscMod,
    ActiveConsumable,
    WeaponMeleeOneHanded,
    WeaponMeleeTwoHanded,
    WeaponGunOneHanded,
    WeaponGunTwoHanded,
    GearHelmet,
    GearFace,
    GearChest,
    GearLegs,
    GearGloves,
    GearBoots,
    GearAccesory,
    GearBackpack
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
    GearAccesory,
    GearBackpack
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
