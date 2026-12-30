using UnityEngine;

public static class F_Utility_Helper_Damage
{
    [Header("Constants Private")]
    private const float cfgDamageResistanceMin = 0f;
    private const float cfgDamageResistanceMax = 1f;
    private const float cfgDamageDealtMultiplierUnchanged = 1f;

    /// <summary>Returns the multiplier for a damage type dealt by the character behind a damage source. Damage to themselves is never multiplied.</summary>
    /// <param name="target">The ent receiving damage.</param>
    /// <param name="damageSource">The object credited with the damage, may be null.</param>
    /// <param name="damageType">The damage type being dealt.</param>
    public static float GetDamageDealtMultiplier(F_Ent target, GameObject damageSource, enumDamageType damageType)
    {
        F_Character sourceCharacter = F_Utility_Helper_Faction.GetSourceCharacter(damageSource);
        if (sourceCharacter == null || sourceCharacter == target)
        {
            return cfgDamageDealtMultiplierUnchanged;
        }

        switch (damageType)
        {
            case enumDamageType.Melee: return sourceCharacter.GetStatMultiplier(enumBuffStat.DamageDealtMelee);
            case enumDamageType.Bullet: return sourceCharacter.GetStatMultiplier(enumBuffStat.DamageDealtBullet);
            case enumDamageType.Energy: return sourceCharacter.GetStatMultiplier(enumBuffStat.DamageDealtEnergy);
            case enumDamageType.Fire: return sourceCharacter.GetStatMultiplier(enumBuffStat.DamageDealtFire);
            case enumDamageType.Explosive: return sourceCharacter.GetStatMultiplier(enumBuffStat.DamageDealtExplosive);
            case enumDamageType.Toxic: return sourceCharacter.GetStatMultiplier(enumBuffStat.DamageDealtToxic);
            case enumDamageType.Typeless: return sourceCharacter.GetStatMultiplier(enumBuffStat.DamageDealtTypeless);
            default: return cfgDamageDealtMultiplierUnchanged;
        }
    }

    /// <summary>Resolves a character's resistance to a damage type, including buffs. Only characters have resistances.</summary>
    /// <param name="ent">The ent receiving damage.</param>
    /// <param name="damageType">The incoming damage type.</param>
    /// <returns>Resistance clamped to 0-1; typeless damage and ents that are not characters always return 0.</returns>
    public static float GetResistance(F_Ent ent, enumDamageType damageType)
    {
        if (!(ent is F_Character character))
        {
            return cfgDamageResistanceMin;
        }

        float resistance;
        switch (damageType)
        {
            case enumDamageType.Melee: resistance = character.characterResistanceMelee * character.GetStatMultiplier(enumBuffStat.ResistanceMelee); break;
            case enumDamageType.Bullet: resistance = character.characterResistanceBullet * character.GetStatMultiplier(enumBuffStat.ResistanceBullet); break;
            case enumDamageType.Energy: resistance = character.characterResistanceEnergy * character.GetStatMultiplier(enumBuffStat.ResistanceEnergy); break;
            case enumDamageType.Fire: resistance = character.characterResistanceFire * character.GetStatMultiplier(enumBuffStat.ResistanceFire); break;
            case enumDamageType.Explosive: resistance = character.characterResistanceExplosive * character.GetStatMultiplier(enumBuffStat.ResistanceExplosive); break;
            case enumDamageType.Toxic: resistance = character.characterResistanceToxic * character.GetStatMultiplier(enumBuffStat.ResistanceToxic); break;
            default: resistance = cfgDamageResistanceMin; break;
        }

        return Mathf.Clamp(resistance, cfgDamageResistanceMin, cfgDamageResistanceMax);
    }

    /// <summary>Applies the target's resistance to raw damage; ents that are not characters take it in full.</summary>
    /// <param name="ent">The ent receiving damage.</param>
    /// <param name="rawDamage">Damage before resistance.</param>
    /// <param name="damageType">The incoming damage type.</param>
    /// <returns>The damage remaining after resistance.</returns>
    public static float CalculateFinalDamage(F_Ent ent, float rawDamage, enumDamageType damageType)
    {
        return Mathf.Max(0f, rawDamage) * (cfgDamageResistanceMax - GetResistance(ent, damageType));
    }

    /// <summary>Gets the combined visual bounds of an ent's sprites, or a point at its transform if it has none.</summary>
    /// <param name="ent">The ent to measure.</param>
    /// <returns>World-space bounds.</returns>
    public static Bounds GetEntBounds(F_Ent ent)
    {
        Bounds bounds = new Bounds(ent.transform.position, Vector3.zero);
        bool hasBounds = false;
        foreach (SpriteRenderer spriteRenderer in ent.GetComponentsInChildren<SpriteRenderer>())
        {
            if (!spriteRenderer.enabled || spriteRenderer.sprite == null)
            {
                continue;
            }

            if (hasBounds)
            {
                bounds.Encapsulate(spriteRenderer.bounds);
            }
            else
            {
                bounds = spriteRenderer.bounds;
                hasBounds = true;
            }
        }

        return bounds;
    }

    /// <summary>Finds the sorting layer and highest sorting order used by an ent's sprites.</summary>
    /// <param name="ent">The ent to inspect.</param>
    /// <param name="sortingLayerId">The sorting layer id of the top sprite.</param>
    /// <param name="sortingOrder">The highest sorting order.</param>
    public static void GetEntSorting(F_Ent ent, out int sortingLayerId, out int sortingOrder)
    {
        sortingLayerId = 0;
        sortingOrder = 0;
        bool found = false;
        foreach (SpriteRenderer spriteRenderer in ent.GetComponentsInChildren<SpriteRenderer>())
        {
            if (!found || spriteRenderer.sortingOrder > sortingOrder)
            {
                sortingLayerId = spriteRenderer.sortingLayerID;
                sortingOrder = spriteRenderer.sortingOrder;
                found = true;
            }
        }
    }
}
