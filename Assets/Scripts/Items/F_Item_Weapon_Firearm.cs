using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>Weapon that fires projectiles and uses ammo. Durability, damage and deploy timing come from <see cref="F_Item_Weapon"/>.</summary>
public class F_Item_Weapon_Firearm : F_Item_Weapon
{
    [Header("Firearm Draw Type")]
    // Which held weapon sprite is drawn in front of the character holding this firearm
    [FormerlySerializedAs("weaponHeldSprite")]
    public enumWeaponHeldSprite firearmHeldSprite = enumWeaponHeldSprite.SmallArmMedium;

    [Header("Firearm Art Projectile")]
    [FormerlySerializedAs("weaponProjectileSprite")]
    public Sprite firearmProjectileSprite;

    [Header("Firearm Art Sounds")]
    [FormerlySerializedAs("weaponFireSound")]
    public AudioClip firearmFireSound;
    [FormerlySerializedAs("weaponBoltActionSound")]
    public AudioClip firearmBoltActionSound;
    // Played when a full reload cycle begins
    [FormerlySerializedAs("weaponReloadStartSound")]
    public AudioClip firearmReloadStartSound;
    // Played when a full reload cycle is half way complete
    [FormerlySerializedAs("weaponReloadMiddleSound")]
    public AudioClip firearmReloadMiddleSound;
    // Played when a full reload cycle finishes
    [FormerlySerializedAs("weaponReloadEndSound")]
    public AudioClip firearmReloadEndSound;
    // Played once per round at the end of each round's delay when reloading one bullet at a time
    [FormerlySerializedAs("weaponReloadOneAtATimeSound")]
    public AudioClip firearmReloadOneAtATimeSound;

    [Header("Firearm Damage Stats")]
    // How much delay there is between each shot
    [FormerlySerializedAs("weaponFireRateDelay")]
    public float firearmFireRateDelay = 0.5f;
    // How far the projectile moves before beining destroyed
    [FormerlySerializedAs("weaponRange")]
    public float firearmRange = 10f;
    // How much the damage should be reduced to in a linear fashion (As a percent of starting damge) as the projectile travels across its range (Starting damage that grows if firearmIsRangeReverseFallOff is true)
    [FormerlySerializedAs("weaponRangeDamageFallOffMin")]
    public float firearmRangeDamageFallOffMin = 0.30f;
    // The how fast the projectile moves
    [FormerlySerializedAs("weaponProjectileSpeed")]
    public float firearmProjectileSpeed = 10f;
    // How many projectiles the weapon fires each time it shoots (Each projectile has random spread)
    [FormerlySerializedAs("weaponProjectileShotCount")]
    public int firearmProjectileShotCount = 1;
    // How many times the weapon should fire when shot
    [FormerlySerializedAs("weaponProjectileBurstCount")]
    public int firearmProjectileBurstCount = 1;
    // The delay between the extra burst shots (Regular fire rate delay is then put in place after the burst is finished)
    [FormerlySerializedAs("weaponProjectileBurstDelay")]
    public float firearmProjectileBurstDelay = 0.1f;

    
    [Header("Firearm Damage Features")]
    // Wether or not the weapon is automatic, continues to fire with the button held down or if one shot per press
    [FormerlySerializedAs("weaponIsFullyAutomatic")]
    public bool firearmIsFullyAutomatic = false;
    // Wether or not the weapon loses or gains damage as the projectile moves through its range
    [FormerlySerializedAs("weaponIsRangeReverseFallOff")]
    public bool firearmIsRangeReverseFallOff = false;
    // Wether or not the weapon should play a follow up sound after the shot has been fired (Plays firearmBoltActionSound and delays fire rate)
    [FormerlySerializedAs("weaponIsBoltAction")]
    public bool firearmIsBoltAction = false;
    // How long to wait in seconds before playing the bolt action sound after shooting, this delays the normal fire rate delay
    [FormerlySerializedAs("weaponBoltActionDelay")]
    public float firearmBoltActionDelay = 1f;
    

    [Header("Firearm Accuracy Stats")]
    // The starting accuracy of the weapon as a cone
    [FormerlySerializedAs("weaponSpreadStart")]
    public float firearmSpreadStart = 0.01f;
    // The maximum ammount of inaccuracy the weapon can reach from recoil
    [FormerlySerializedAs("weaponSpreadMax")]
    public float firearmSpreadMax = 0.10f;
    // How much the current spread is increased by with each shot
    [FormerlySerializedAs("weaponSpreadRecoilImpulse")]
    public float firearmSpreadRecoilImpulse = 0.02f;
    // How much accuracy is restored each cycle
    [FormerlySerializedAs("weaponSpreadRecoilRecoveryAmount")]
    public float firearmSpreadRecoilRecoveryAmount = 0.01f;
    // How much time delay between each accuracy recovery cycle
    [FormerlySerializedAs("weaponSpreadRecoilRecoveryDelay")]
    public float firearmSpreadRecoilRecoveryDelay = 0.01f;
    // How much to multiply the current spread by when the holder is moving
    [FormerlySerializedAs("weaponSpreadMovementMult")]
    public float firearmSpreadMovementMult = 1.5f;
    
    [Header("Firearm Accuracy Features")]
    // Wether or not the weapon gets more accurate with each shot (starting at max spread and improving to Spread Start)
    [FormerlySerializedAs("weaponIsReverseRecoilImpulse")]
    public bool firearmIsReverseRecoilImpulse = false;

    [Header("Firearm Ammo Stats")]
    // Wether or not the weapon requires ammo to fire
    [FormerlySerializedAs("weaponUsesAmmo")]
    public bool firearmUsesAmmo = true;
    // Enum selector for the ammo prefab used by this weapon
    [FormerlySerializedAs("weaponAmmoType")]
    public enumWeaponAmmoType firearmAmmoType;
    public F_Item WeaponAmmoItem => F_Utility_Config_WeaponAmmo.GetAmmoItem(firearmAmmoType);
    /// <summary>The sprite drawn in front of the character holding this firearm, from the held weapon config.</summary>
    public Sprite WeaponHeldSpriteAsset => F_Utility_Config_HeldWeapons.GetHeldSprite(firearmHeldSprite);
    // How much ammo this weapon can hold before it needs to reload
    [FormerlySerializedAs("weaponAmmoCapacity")]
    public int firearmAmmoCapacity = 5;
    // How much ammo is used per shot (The gun can't fire if there isn't enough loaded)
    [FormerlySerializedAs("weaponAmmoTakenPerShot")]
    public int firearmAmmoTakenPerShot = 1;
    // How many seconds this weapon takes to perform a reload cycle
    [FormerlySerializedAs("weaponReloadDelay")]
    public float firearmReloadDelay = 3.00f;
    // How far around the player the shot can be heard in the world (For use in the custom spatial audio manger system)
    [FormerlySerializedAs("weaponShotLoudness")]
    public EnumSoundLoudness firearmShotLoudness;

    [Header("Firearm Ammo Features")]
    // Wether or not the weapon reloads its entire magazine per reload cycle or just one at a time in a loop (Like loading a shotgun with shells)
    [FormerlySerializedAs("weaponIsReloadOneBulletPerReload")]
    public bool firearmIsReloadOneBulletPerReload = false;

    [Header("Constants Private")]
    private const float minimumSpreadRecoveryDelay = 0.01f;
    private const float minimumHolderMovementSpeedSqr = 0.0001f;
    private const float minimumFireDelay = 0f;
    private const float reloadMiddleFraction = 0.5f;
    private const float reloadCompletionDelay = 0.3f;
    private const float oneAtATimeFirstRoundDelayMultiplier = 2f;
    private const enumItemType firearmDefaultItemType = enumItemType.WeaponFirearmLongArm;

    [Header("Privates")]
    private int currentAmmoLoaded;
    private float currentAccuracySpread;
    private float currentMovementSpread;
    private float nextFireReadyTime;
    // Time at which the current bolt action cycle finishes; reloading is blocked until then
    private float boltActionEndTime;
    private float nextSpreadRecoveryTime;
    private bool isReloading;
    private bool wasHolderMoving;
    private float reloadSegmentStartTime;
    private float reloadSegmentDuration;
    // True during the completion delay at the end of a reload, when the reload can no longer be interrupted by firing
    private bool isFinishingReload;
    private Coroutine reloadRoutine;
    private readonly List<Collider2D> firedProjectileColliders = new List<Collider2D>();

    /// <summary>How many rounds are currently loaded in the weapon.</summary>
    public int CurrentAmmoLoaded => currentAmmoLoaded;

    /// <summary>Whether the weapon is currently mid-reload.</summary>
    public bool IsReloading => isReloading;

    /// <summary>Whether the weapon is in the short completion delay at the end of a reload.</summary>
    public bool IsFinishingReload => isFinishingReload;

    /// <summary>Progress from 0 to 1 of the current reload cycle segment (the whole reload, or a single round when loading one at a time).</summary>
    public float ReloadProgress
    {
        get
        {
            if (!isReloading)
            {
                return 0f;
            }

            if (reloadSegmentDuration <= 0f)
            {
                return 1f;
            }

            return Mathf.Clamp01((HeldTime - reloadSegmentStartTime) / reloadSegmentDuration);
        }
    }

    private void BeginReloadProgressSegment(float segmentDuration)
    {
        reloadSegmentStartTime = HeldTime;
        reloadSegmentDuration = segmentDuration;
    }

    /// <summary>Starts the deploy delay, during which the weapon cannot fire or reload. Cancels any in-progress reload.</summary>
    public override void BeginDeploy()
    {
        InterruptReload();
        base.BeginDeploy();
    }

    /// <summary>Whether holding the primary action keeps firing (fully automatic firearms).</summary>
    public override bool IsUseContinuous => firearmIsFullyAutomatic;

    /// <summary>Firearms can be used when they are able to fire a shot; the holder is not needed.</summary>
    public override bool CanUseWeapon(F_Character weaponHolder)
    {
        return CanFireWeapon();
    }

    /// <summary>Firearm use is blocked when the weapon is broken or out of ammo.</summary>
    public override bool IsUseBlocked(F_Character weaponHolder)
    {
        return IsFireBlockedByBrokenOrEmpty();
    }

    /// <summary>Firearms may only use the gun item types, so they only fit the matching weapon slots.</summary>
    protected override bool IsItemTypeAllowed(enumItemType candidateItemType)
    {
        return F_Utility_Helper_Weapon.IsFirearmItemType(candidateItemType);
    }

    /// <summary>The firearm item type applied when an invalid type is selected.</summary>
    protected override enumItemType DefaultItemType => firearmDefaultItemType;

    /// <summary>The weapon's current accuracy cone half-angle, in radians, including movement spread and its recovery.</summary>
    public float CurrentAccuracySpreadRadians => IsHolderMoving()
        ? currentAccuracySpread * Mathf.Max(0f, firearmSpreadMovementMult)
        : currentAccuracySpread + currentMovementSpread;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        currentAmmoLoaded = 0;
        currentAccuracySpread = GetRestingAccuracySpread();
        nextSpreadRecoveryTime = Time.time + firearmSpreadRecoilRecoveryDelay;
    }

    protected override void Update()
    {
        base.Update();
        UpdateMovementSpread();
        RecoverAccuracySpread();
    }

    /// <summary>Whether the weapon cannot fire because it is broken or has too little ammo loaded.</summary>
    public bool IsFireBlockedByBrokenOrEmpty()
    {
        return IsBroken() || (firearmUsesAmmo && currentAmmoLoaded < firearmAmmoTakenPerShot);
    }

    /// <summary>Returns whether this weapon is currently able to fire a shot.</summary>
    public bool CanFireWeapon()
    {
        if (IsBroken() || IsDeploying || isFinishingReload || HeldTime < nextFireReadyTime)
        {
            return false;
        }

        // An in-progress reload does not block firing as long as enough ammo is already loaded
        return !firearmUsesAmmo || currentAmmoLoaded >= firearmAmmoTakenPerShot;
    }

    /// <summary>Stops an in-progress reload without loading further ammo; rounds already loaded are kept.</summary>
    private void InterruptReload()
    {
        if (!isReloading)
        {
            return;
        }

        if (reloadRoutine != null)
        {
            StopCoroutine(reloadRoutine);
            reloadRoutine = null;
        }

        isReloading = false;
        isFinishingReload = false;
    }

    /// <summary>Consumes ammo and cooldown for a single shot, applies recoil, and plays the fire sound.</summary>
    /// <param name="firePositionWorld">World position where the shot was fired.</param>
    /// <returns>True when the shot was successfully fired.</returns>
    public bool TryFireShot(Vector3 firePositionWorld)
    {
        if (!CanFireWeapon() || !TryConsumeAmmoForShot())
        {
            return false;
        }

        InterruptReload();
        ApplyDurabilityLossForUse();
        ProcessShot(firePositionWorld);
        return true;
    }

    /// <summary>Consumes ammo and processes a follow-up shot in an active burst without applying the regular fire-rate cooldown.</summary>
    /// <param name="firePositionWorld">World position where the shot was fired.</param>
    /// <returns>True when the follow-up shot was successfully fired.</returns>
    public bool TryFireBurstFollowupShot(Vector3 firePositionWorld)
    {
        if (IsBroken() || IsDeploying || isFinishingReload || !TryConsumeAmmoForShot())
        {
            return false;
        }

        InterruptReload();
        ApplyDurabilityLossForUse();
        ProcessShot(firePositionWorld);
        return true;
    }

    /// <summary>Completes a firing sequence, playing any configured bolt-action sound and applying cooldowns.</summary>
    /// <param name="firePositionWorld">World position where the weapon fired.</param>
    public void CompleteFireSequence(Vector3 firePositionWorld)
    {
        float boltActionDelay = firearmIsBoltAction
            ? Mathf.Max(minimumFireDelay, firearmBoltActionDelay)
            : minimumFireDelay;
        float fireRateDelay = Mathf.Max(minimumFireDelay, firearmFireRateDelay);
        nextFireReadyTime = HeldTime + boltActionDelay + fireRateDelay;
        boltActionEndTime = HeldTime + boltActionDelay;

        if (!firearmIsBoltAction || firearmBoltActionSound == null)
        {
            return;
        }

        if (boltActionDelay <= minimumFireDelay)
        {
            PlayBoltActionSound(firePositionWorld);
            return;
        }

        StartCoroutine(PlayBoltActionSoundRoutine(firePositionWorld, boltActionDelay));
    }

    private IEnumerator PlayBoltActionSoundRoutine(Vector3 firePositionWorld, float delay)
    {
        yield return WaitForHeldSeconds(delay);
        PlayBoltActionSound(firePositionWorld);
    }

    private void PlayBoltActionSound(Vector3 firePositionWorld)
    {
        F_Logic_Audio.PlaySound(
            firearmBoltActionSound,
            HeldSoundType,
            weaponHandlingSoundLoudness,
            100f,
            firePositionWorld,
            HeldSoundOwner);
    }

    private bool TryConsumeAmmoForShot()
    {
        if (!firearmUsesAmmo)
        {
            return true;
        }

        if (currentAmmoLoaded < firearmAmmoTakenPerShot)
        {
            return false;
        }

        currentAmmoLoaded -= firearmAmmoTakenPerShot;
        return true;
    }

    private void ProcessShot(Vector3 firePositionWorld)
    {
        ApplyRecoilImpulse();

        if (firearmFireSound != null)
        {
            F_Logic_Audio.PlaySound(
                firearmFireSound,
                HeldSoundType,
                firearmShotLoudness,
                100f,
                firePositionWorld,
                HeldSoundOwner);
        }
    }

    /// <summary>Prevents this weapon's newly fired projectile colliders from colliding with its active projectiles.</summary>
    /// <param name="projectileColliders">The colliders belonging to a newly spawned projectile.</param>
    public void IgnoreCollisionsWithPreviouslyFiredProjectiles(Collider2D[] projectileColliders)
    {
        if (projectileColliders == null || projectileColliders.Length == 0)
        {
            return;
        }

        for (int existingIndex = firedProjectileColliders.Count - 1; existingIndex >= 0; existingIndex--)
        {
            Collider2D existingCollider = firedProjectileColliders[existingIndex];
            if (existingCollider == null)
            {
                firedProjectileColliders.RemoveAt(existingIndex);
                continue;
            }

            for (int newIndex = 0; newIndex < projectileColliders.Length; newIndex++)
            {
                Collider2D newCollider = projectileColliders[newIndex];
                if (newCollider != null)
                {
                    Physics2D.IgnoreCollision(existingCollider, newCollider);
                }
            }
        }

        for (int newIndex = 0; newIndex < projectileColliders.Length; newIndex++)
        {
            Collider2D newCollider = projectileColliders[newIndex];
            if (newCollider != null)
            {
                firedProjectileColliders.Add(newCollider);
            }
        }
    }

    /// <summary>Rotates an aim direction randomly within the weapon's current accuracy cone.</summary>
    /// <param name="aimDirection">The unmodified aim direction, e.g. the fire point's forward vector.</param>
    public Vector2 ApplyAccuracySpreadToDirection(Vector2 aimDirection)
    {
        float currentSpread = CurrentAccuracySpreadRadians;
        float randomSpreadRadians = Random.Range(-currentSpread, currentSpread);
        float randomSpreadDegrees = randomSpreadRadians * Mathf.Rad2Deg;
        return Quaternion.Euler(0f, 0f, randomSpreadDegrees) * aimDirection;
    }

    /// <summary>Returns the damage this weapon's projectile should deal after range falloff (or buildup, if reversed).</summary>
    /// <param name="distanceTraveled">How far the projectile has traveled from its firing position.</param>
    public float GetDamageAtDistance(float distanceTraveled)
    {
        float rangeFraction = firearmRange > 0f ? Mathf.Clamp01(distanceTraveled / firearmRange) : 1f;
        float falloffMultiplier = firearmIsRangeReverseFallOff
            ? Mathf.Lerp(firearmRangeDamageFallOffMin, 1f, rangeFraction)
            : Mathf.Lerp(1f, firearmRangeDamageFallOffMin, rangeFraction);

        return weaponDamage * falloffMultiplier;
    }

    /// <summary>Starts the weapon's reload cycle, drawing rounds from the ammo reserve as needed.</summary>
    /// <param name="ammoReserve">Where the reload draws ammo from (the player inventory, or an NPC's virtual ammo).</param>
    public void StartReload(IF_Item_Weapon_AmmoReserve ammoReserve)
    {
        if (ammoReserve == null || IsBroken() || isReloading || IsDeploying || HeldTime < boltActionEndTime || !firearmUsesAmmo || currentAmmoLoaded >= firearmAmmoCapacity || !HasReserveAmmo(ammoReserve))
        {
            return;
        }

        if (reloadRoutine != null)
        {
            StopCoroutine(reloadRoutine);
        }

        reloadRoutine = StartCoroutine(ReloadRoutine(ammoReserve));
    }

    /// <summary>Whether the weapon could start a reload from the given reserve right now, ignoring timing (deploy, bolt action).</summary>
    /// <param name="ammoReserve">Where the reload would draw ammo from.</param>
    public bool CanReloadFrom(IF_Item_Weapon_AmmoReserve ammoReserve)
    {
        return ammoReserve != null && !IsBroken() && !isReloading && firearmUsesAmmo && currentAmmoLoaded < firearmAmmoCapacity && HasReserveAmmo(ammoReserve);
    }

    private bool HasReserveAmmo(IF_Item_Weapon_AmmoReserve ammoReserve)
    {
        return ammoReserve.GetReserveAmmoCount(WeaponAmmoItem) > 0;
    }

    private void PlayReloadSound(AudioClip reloadSound)
    {
        PlayWeaponSound(reloadSound);
    }

    private IEnumerator ReloadRoutine(IF_Item_Weapon_AmmoReserve ammoReserve)
    {
        isReloading = true;

        if (firearmIsReloadOneBulletPerReload)
        {
            PlayReloadSound(firearmReloadStartSound);

            int roundsLoadedThisCycle = 0;

            while (currentAmmoLoaded < firearmAmmoCapacity)
            {
                if (!HasReserveAmmo(ammoReserve))
                {
                    break;
                }

                float roundDelay = roundsLoadedThisCycle == 0
                    ? firearmReloadDelay * oneAtATimeFirstRoundDelayMultiplier
                    : firearmReloadDelay;
                BeginReloadProgressSegment(roundDelay);
                yield return WaitForHeldSeconds(roundDelay);

                int consumedAmmo = ammoReserve.ConsumeReserveAmmo(WeaponAmmoItem, 1);
                if (consumedAmmo <= 0)
                {
                    break;
                }

                PlayReloadSound(firearmReloadOneAtATimeSound);

                currentAmmoLoaded += consumedAmmo;
                roundsLoadedThisCycle++;
            }

            if (roundsLoadedThisCycle > 0)
            {
                PlayReloadSound(firearmReloadEndSound);
                isFinishingReload = true;
                BeginReloadProgressSegment(0f);
                yield return WaitForHeldSeconds(reloadCompletionDelay);
            }
        }
        else
        {
            PlayReloadSound(firearmReloadStartSound);
            BeginReloadProgressSegment(firearmReloadDelay);
            yield return WaitForHeldSeconds(firearmReloadDelay * reloadMiddleFraction);
            if (HasReserveAmmo(ammoReserve))
            {
                PlayReloadSound(firearmReloadMiddleSound);
            }

            yield return WaitForHeldSeconds(firearmReloadDelay * (1f - reloadMiddleFraction));

            int neededAmmo = firearmAmmoCapacity - currentAmmoLoaded;
            int availableAmmo = ammoReserve.GetReserveAmmoCount(WeaponAmmoItem);
            int ammoToLoad = Mathf.Min(neededAmmo, availableAmmo);

            if (ammoToLoad > 0)
            {
                PlayReloadSound(firearmReloadEndSound);
                int consumedAmmo = ammoReserve.ConsumeReserveAmmo(WeaponAmmoItem, ammoToLoad);
                currentAmmoLoaded += consumedAmmo;
                isFinishingReload = true;
                BeginReloadProgressSegment(0f);
                yield return WaitForHeldSeconds(reloadCompletionDelay);
            }
        }

        isReloading = false;
        isFinishingReload = false;
        reloadRoutine = null;
    }

    private void UpdateMovementSpread()
    {
        bool holderIsMoving = IsHolderMoving();
        if (holderIsMoving || wasHolderMoving)
        {
            currentMovementSpread = currentAccuracySpread * (Mathf.Max(0f, firearmSpreadMovementMult) - 1f);
        }

        wasHolderMoving = holderIsMoving;
    }

    private bool IsHolderMoving()
    {
        return IsHeld && HeldByRigidbody != null &&
            HeldByRigidbody.linearVelocity.sqrMagnitude > minimumHolderMovementSpeedSqr;
    }

    private void RecoverAccuracySpread()
    {
        if (!Application.isPlaying || Time.time < nextSpreadRecoveryTime)
        {
            return;
        }

        nextSpreadRecoveryTime = Time.time + Mathf.Max(firearmSpreadRecoilRecoveryDelay, minimumSpreadRecoveryDelay);
        float recoveryAmount = Mathf.Max(0f, firearmSpreadRecoilRecoveryAmount);
        currentAccuracySpread = Mathf.MoveTowards(
            currentAccuracySpread,
            GetRestingAccuracySpread(),
            recoveryAmount);
        if (!IsHolderMoving())
        {
            currentMovementSpread = Mathf.MoveTowards(currentMovementSpread, 0f, recoveryAmount);
        }
    }

    private void ApplyRecoilImpulse()
    {
        if (firearmIsReverseRecoilImpulse)
        {
            currentAccuracySpread = Mathf.Max(currentAccuracySpread - firearmSpreadRecoilImpulse, firearmSpreadStart);
        }
        else
        {
            currentAccuracySpread = Mathf.Min(currentAccuracySpread + firearmSpreadRecoilImpulse, firearmSpreadMax);
        }
    }

    private float GetRestingAccuracySpread()
    {
        return firearmIsReverseRecoilImpulse ? firearmSpreadMax : firearmSpreadStart;
    }

    /// <summary>Whether the weapon currently holds ammo that can be removed (not possible mid-reload).</summary>
    public bool CanUnloadAmmo => firearmUsesAmmo && WeaponAmmoItem != null && !isReloading && currentAmmoLoaded > 0;

    /// <summary>Empties the weapon's magazine and returns how many rounds were removed.</summary>
    /// <remarks>Only changes the weapon's own state; the caller is responsible for giving the rounds to an inventory.</remarks>
    public int TakeLoadedAmmo()
    {
        if (!CanUnloadAmmo)
        {
            return 0;
        }

        int removedAmmo = currentAmmoLoaded;
        currentAmmoLoaded = 0;
        return removedAmmo;
    }

    /// <summary>Adds the Unload action for weapons that use ammo, on top of the shared item actions.</summary>
    public override List<enumItemContextAction> GetContextMenuActions()
    {
        List<enumItemContextAction> actions = base.GetContextMenuActions();
        if (firearmUsesAmmo && WeaponAmmoItem != null)
        {
            actions.Insert(0, enumItemContextAction.Unload);
        }

        return actions;
    }

    /// <summary>Adds weapon-specific stats on top of the shared item tooltip details.</summary>
    public override List<F_ItemTooltipDetail> GetTooltipDetails()
    {
        List<F_ItemTooltipDetail> tooltipDetails = base.GetTooltipDetails();
        tooltipDetails.Add(new F_ItemTooltipDetail("Fire Rate", firearmFireRateDelay.ToString("0.##", CultureInfo.InvariantCulture) + "s"));
        tooltipDetails.Add(new F_ItemTooltipDetail("Range", firearmRange.ToString("0.##", CultureInfo.InvariantCulture)));

        if (firearmUsesAmmo)
        {
            tooltipDetails.Add(new F_ItemTooltipDetail(
                "Ammo",
                currentAmmoLoaded.ToString(CultureInfo.InvariantCulture) + "/" + firearmAmmoCapacity.ToString(CultureInfo.InvariantCulture)));
        }

        return tooltipDetails;
    }
}
