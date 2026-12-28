using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

public struct F_ItemTooltipDetail
{
    public string Label { get; }
    public string Value { get; }

    public F_ItemTooltipDetail(string label, string value)
    {
        Label = label;
        Value = value;
    }
}

[RequireComponent(typeof(SpriteRenderer), typeof(PolygonCollider2D))]
public class F_Item : MonoBehaviour
{
    [Header("Constants Private")]
    private const int itemCountMinimum = 1;
    private const string defaultPickupSoundAssetPath = "Assets/Sound/Interface/Items/SD_Interface_PickupItem.wav";
    private const string defaultDropSoundAssetPath = "Assets/Sound/Interface/Items/SD_Interface_DropItem.wav";

    [Header("Object Refs")]
    public SpriteRenderer itemSpriteRenderer;

    [Header("Item Information")]
    public string itemName = "<Item Name>";
    public string itemDescription = "<Item Description>";
    public enumItemType itemType = enumItemType.Junk;
    public enumItemRarity itemRarity = enumItemRarity.Rarity00Junk;
    public float itemWeight = 1.0f;
    public int itemValue = 1;
    [F_ItemCountSlider(nameof(itemCountMax))]
    public int itemCount = itemCountMinimum;
    public enumItemMaxCount itemCountMax = enumItemMaxCount.CountMaxSingle;
    // When false, loot tables selecting by item type or rarity never pick this item (e.g. unarmed attacks); manual entries still can
    public bool itemIsLootable = true;

    [Header("Item Art")]
    public AudioClip itemSoundPickup;
    public AudioClip itemSoundDrop;

    [Header("Privates")]
    private bool isInInventorySlot = false;

    /// <summary>Whether the item is currently stored in an inventory slot (managed by the inventory code).</summary>
    public bool IsInInventorySlot => isInInventorySlot;

    /// <summary>The maximum stack size as an integer, read from the item's max count enum.</summary>
    public int ItemCountMaxValue => (int)itemCountMax;

    /// <summary>The sprite shown by this item, read directly from its sprite renderer.</summary>
    public Sprite ItemSprite => itemSpriteRenderer != null ? itemSpriteRenderer.sprite : null;

    /// <summary>Whether this item can be activated with the Use action (context menu or quick slot hotkey); override in usable item types.</summary>
    public virtual bool IsUsable => false;

    /// <summary>Seconds between starting to use this item and its effects being applied; override in usable item types.</summary>

    /// <summary>Called when a character starts using this item, before its use delay; override for start feedback such as sounds.</summary>
    /// <param name="itemUser">The character using the item.</param>
    public virtual void OnItemUseStarted(F_Character itemUser)
    {
    }

    public virtual float ItemUseDelay => 0f;

    /// <summary>Applies this item's use effects to the character using it, after its use delay has finished.</summary>
    /// <param name="itemUser">The character using the item.</param>
    /// <returns>True when one of the item should be consumed from its stack.</returns>
    public virtual bool ApplyUseEffects(F_Character itemUser)
    {
        return false;
    }

    /// <summary>Sets this item's durability; does nothing by default, override in item types that have durability.</summary>
    /// <param name="durabilityCurrent">The durability the item has left.</param>
    /// <param name="durabilityMaxLost">The maximum durability the item has permanently lost.</param>
    public virtual void SetItemDurability(float durabilityCurrent, float durabilityMaxLost)
    {
    }

    private void Awake()
    {
        EnsureSpriteRendererReference();
        ConfigurePickupCollider();
    }

    private void OnValidate()
    {
        EnsureDefaultItemAssets();
        EnsureSpriteRendererReference();
        ConfigurePickupCollider();
        ValidateItemData();
        itemCount = Mathf.Clamp(itemCount, itemCountMinimum, Mathf.Max(itemCountMinimum, ItemCountMaxValue));
    }

    /// <summary>Corrects invalid inspector data when the item is edited; subclasses extend this with their own rules.</summary>
    protected virtual void ValidateItemData()
    {
    }

    /// <summary>Assigns default assets to any empty item references; subclasses extend this with their own defaults.</summary>
    protected virtual void EnsureDefaultItemAssets()
    {
#if UNITY_EDITOR
        if (itemSoundPickup == null)
        {
            itemSoundPickup = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(defaultPickupSoundAssetPath);
        }

        if (itemSoundDrop == null)
        {
            itemSoundDrop = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(defaultDropSoundAssetPath);
        }
#endif
    }

    private void EnsureSpriteRendererReference()
    {
        if (itemSpriteRenderer == null)
        {
            itemSpriteRenderer = GetComponent<SpriteRenderer>();
        }
    }

    // Builds the trigger collider from the sprite's physics shape.
    private void ConfigurePickupCollider()
    {
        PolygonCollider2D itemPolygonCollider = GetComponent<PolygonCollider2D>();
        if (itemPolygonCollider == null)
        {
            return;
        }

        itemPolygonCollider.isTrigger = true;
        F_Utility_Helper_Sprite.ApplyPhysicsShape(itemPolygonCollider, ItemSprite);
    }

    /// <summary>Returns the item properties displayed by the generic item tooltip.</summary>
    public virtual List<F_ItemTooltipDetail> GetTooltipDetails()
    {
        return new List<F_ItemTooltipDetail>
        {
            new F_ItemTooltipDetail("Type", FormatEnumLabel(itemType.ToString(), false)),
            new F_ItemTooltipDetail("Rarity", FormatEnumLabel(itemRarity.ToString(), true)),
            new F_ItemTooltipDetail("Weight", itemWeight.ToString("0.##", CultureInfo.InvariantCulture)),
            new F_ItemTooltipDetail("Value", itemValue.ToString(CultureInfo.InvariantCulture)),
            new F_ItemTooltipDetail("Stack Size", itemCount.ToString(CultureInfo.InvariantCulture)),
            new F_ItemTooltipDetail("Max Stack Size", ItemCountMaxValue.ToString(CultureInfo.InvariantCulture))
        };
    }

    /// <summary>Returns the buff changes shown with icons at the bottom of the tooltip; override in item types that affect buffs.</summary>
    public virtual IReadOnlyList<F_Buff_Change> GetTooltipBuffChanges()
    {
        return System.Array.Empty<F_Buff_Change>();
    }

    /// <summary>Returns the right-click context menu actions available for this item, in display order.</summary>
    /// <remarks>Override in item subclasses to add type-specific actions on top of the shared defaults.</remarks>
    public virtual List<enumItemContextAction> GetContextMenuActions()
    {
        return new List<enumItemContextAction>
        {
            enumItemContextAction.Drop
        };
    }

    /// <summary>Updates the item's inventory state and hides it while it is stored.</summary>
    internal void SetInventoryStoredState(bool isStored)
    {
        isInInventorySlot = isStored;
        if (isStored)
        {
            transform.position = new Vector3(-1000f, -1000f, -1000f);
        }
    }

    private static string FormatEnumLabel(string enumName, bool removeRarityPrefix)
    {
        string readableName = enumName;
        if (removeRarityPrefix && readableName.StartsWith("Rarity"))
        {
            int firstLetterIndex = 6;
            while (firstLetterIndex < readableName.Length && char.IsDigit(readableName[firstLetterIndex]))
            {
                firstLetterIndex++;
            }

            readableName = readableName.Substring(firstLetterIndex);
        }

        StringBuilder formattedName = new StringBuilder(readableName.Length + 8);
        for (int characterIndex = 0; characterIndex < readableName.Length; characterIndex++)
        {
            char currentCharacter = readableName[characterIndex];
            if (characterIndex > 0 && char.IsUpper(currentCharacter) && char.IsLower(readableName[characterIndex - 1]))
            {
                formattedName.Append(' ');
            }

            formattedName.Append(currentCharacter);
        }

        return formattedName.ToString();
    }
}
