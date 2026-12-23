using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class F_Effects_Projectile : MonoBehaviour
{
    [Header("Constants Private")]
    // Ignore near-zero vectors so stopped bullets don't produce unstable angles.
    private const float directionEpsilon = 0.0001f;

    // Nudge particles just outside the contact surface to avoid clipping into it.
    private const float impactSurfaceOffset = 0.005f;

    [Header("Object Refs")]
    public Rigidbody2D rb;
    public GameObject projectileImpactObject;

    [Header("Art")]
    public Color bloodColour;

    [Header("Privates")]
    // Cache motion before collision response can reduce the Rigidbody velocity to zero.
    private Vector2 lastTravelDirection;
    private Vector3 spawnPositionWorld;
    private float projectileDamage;
    private enumDamageType projectileDamageType = enumDamageType.Typeless;
    private float projectileRange;
    private float projectileRangeDamageFalloffMinPercent;
    private bool projectileUsesReverseRangeFalloff;
    private bool hasCombatData;
    private GameObject projectileSource;
    private IReadOnlyList<F_Buff_Change> projectileBuffChanges;

    // Damage computed for the most recent impact, already applied to any hit F_Ent.
    private float lastImpactDamage;
    private enumDamageType lastImpactDamageType;

    /// <summary>The range-falloff-adjusted damage computed at the moment of the most recent impact.</summary>
    public float LastImpactDamage => lastImpactDamage;

    /// <summary>The damage type captured from the weapon when this projectile was fired.</summary>
    public enumDamageType LastImpactDamageType => lastImpactDamageType;

    /// <summary>Copies the required combat values so this projectile has no dependency on the weapon's lifetime.</summary>
    /// <param name="damage">Base damage for this projectile.</param>
    /// <param name="damageType">Damage category for the projectile.</param>
    /// <param name="range">Maximum travel distance; non-positive values are unlimited.</param>
    /// <param name="rangeDamageFalloffMinPercent">Damage multiplier at the end of range.</param>
    /// <param name="usesReverseRangeFalloff">Whether damage grows rather than falls across the range.</param>
    /// <param name="source">The object that fired this projectile, used to attribute damage.</param>
    /// <param name="buffChanges">Buffs given to or removed from a character this projectile hits.</param>
    public void ConfigureCombatData(
        float damage,
        enumDamageType damageType,
        float range,
        float rangeDamageFalloffMinPercent,
        bool usesReverseRangeFalloff,
        GameObject source = null,
        IReadOnlyList<F_Buff_Change> buffChanges = null)
    {
        projectileSource = source;
        projectileBuffChanges = buffChanges;
        projectileDamage = damage;
        projectileDamageType = damageType;
        projectileRange = range;
        projectileRangeDamageFalloffMinPercent = rangeDamageFalloffMinPercent;
        projectileUsesReverseRangeFalloff = usesReverseRangeFalloff;
        spawnPositionWorld = transform.position;
        hasCombatData = true;
    }

    void Awake()
    {
        F_Utility_Helper_Physics.AssignPhysicsLayer(gameObject, F_Utility_Config_Physics.cfgPhysicsLayerProjectile);
    }

    void Start()
    {
        if (!hasCombatData)
        {
            spawnPositionWorld = transform.position;
        }
    }

    void Update()
    {
        Vector2 velocity = rb.linearVelocity;
        if (velocity.sqrMagnitude > directionEpsilon)
        {
            lastTravelDirection = velocity.normalized;
            float aimAngle = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
            rb.rotation = aimAngle;
        }

        if (projectileRange > 0f && Vector3.Distance(transform.position, spawnPositionWorld) >= projectileRange)
        {
            Destroy(gameObject);
        }
    }

    void OnCollisionEnter2D(Collision2D other)
    {
        // Shoot-through ents never reach here; their colliders exclude the projectile layer.
        F_Ent hitEntity = other.collider.GetComponentInParent<F_Ent>();

        float distanceTraveled = Vector3.Distance(transform.position, spawnPositionWorld);
        lastImpactDamage = hasCombatData ? GetDamageAtDistance(distanceTraveled) : 0f;
        lastImpactDamageType = hasCombatData ? projectileDamageType : enumDamageType.Typeless;

        if (hitEntity != null)
        {
            hitEntity.TakeDamage(lastImpactDamage, lastImpactDamageType, projectileSource);
            F_Buff_Change.ApplyAll(projectileBuffChanges, hitEntity, projectileSource);
        }

        // Prefer cached incoming motion; relative velocity is a fallback if the bullet has not moved yet.
        Vector2 incomingDirection = lastTravelDirection;
        if (incomingDirection.sqrMagnitude <= directionEpsilon)
        {
            incomingDirection = other.relativeVelocity.normalized;
        }

        // Default to the direction opposite travel until a valid contact normal is available.
        Vector2 outwardDirection = incomingDirection.sqrMagnitude > directionEpsilon
            ? -incomingDirection
            : Vector2.up;
        Vector2 impactPosition = transform.position;

        if (other.contactCount > 0)
        {
            ContactPoint2D contact = other.GetContact(0);
            Vector2 surfaceNormal = contact.normal;

            if (surfaceNormal.sqrMagnitude > directionEpsilon)
            {
                surfaceNormal.Normalize();

                // Contact normal orientation depends on the collision pair; flip it if it points with the bullet.
                if (incomingDirection.sqrMagnitude > directionEpsilon && Vector2.Dot(surfaceNormal, incomingDirection) > 0f)
                {
                    surfaceNormal = -surfaceNormal;
                }

                outwardDirection = surfaceNormal;
                impactPosition = contact.point + outwardDirection * impactSurfaceOffset;
            }
        }

        CreateProjectileImpact(hitEntity, impactPosition, outwardDirection);
        Destroy(gameObject);
    }

    private float GetDamageAtDistance(float distanceTraveled)
    {
        float rangeFraction = projectileRange > 0f ? Mathf.Clamp01(distanceTraveled / projectileRange) : 1f;
        float minimumDamageMultiplier = Mathf.Clamp01(projectileRangeDamageFalloffMinPercent);
        float damageMultiplier = projectileUsesReverseRangeFalloff
            ? Mathf.Lerp(minimumDamageMultiplier, 1f, rangeFraction)
            : Mathf.Lerp(1f, minimumDamageMultiplier, rangeFraction);

        return projectileDamage * damageMultiplier;
    }

    void CreateProjectileImpact(F_Ent hitEntity, Vector2 impactPosition, Vector2 outwardDirection)
    {
        // Only entities have the material data used for the impact colour.
        if (projectileImpactObject == null || hitEntity == null || !hitEntity.entFeatureCreateBloodOnHit)
        {
            return;
        }

        float targetAngle = Mathf.Atan2(outwardDirection.y, outwardDirection.x) * Mathf.Rad2Deg;

        // Rotate the authored prefab emission axis toward the surface normal without discarding its setup rotation.
        Vector3 prefabEmissionAxis = projectileImpactObject.transform.forward;
        float prefabAxisAngle = Mathf.Atan2(prefabEmissionAxis.y, prefabEmissionAxis.x) * Mathf.Rad2Deg;
        Quaternion prefabRotation = projectileImpactObject.transform.rotation;
        Quaternion impactRotation = Quaternion.AngleAxis(targetAngle - prefabAxisAngle, Vector3.forward) * prefabRotation;
        GameObject impactObject = Instantiate(projectileImpactObject, impactPosition, impactRotation);

        if (impactObject.TryGetComponent<F_Effects_Projectile_Impact>(out F_Effects_Projectile_Impact impactEffect))
        {
            impactEffect.bloodColour = hitEntity.entMaterialBloodColour;
        }
    }
}
