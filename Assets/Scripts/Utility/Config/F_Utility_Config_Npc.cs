using UnityEngine;

/// <summary>
/// How one combat personality behaves. Every NPC decision reads from its profile, so a new personality is a new
/// enumNpcPersonalityCombatApproach value plus a profile in F_Utility_Config_Npc.GetCombatProfile, with no new AI code.
/// </summary>
public readonly struct F_NpcCombatProfile
{
    // Whether the NPC ever moves while engaged
    public readonly bool profileCanMove;
    // How the NPC closes in while it has a usable firearm but can't shoot its target from where it is
    public readonly enumNpcApproachMode profileApproachFirearm;
    // How the NPC closes in when it only has a melee weapon, is out of ammo, or is unarmed
    public readonly enumNpcApproachMode profileApproachMelee;
    // Whether the NPC stops moving once it can shoot its target from within range
    public readonly bool profileHoldsAtFiringRange;
    // Whether the NPC heads to cover while reloading
    public readonly bool profileCoverWhenReloading;
    // Whether the NPC heads to cover for the hold time after being hit
    public readonly bool profileCoverWhenHit;
    // Whether the NPC heads to cover for the hold time when it first notices its target
    public readonly bool profileCoverWhenNoticed;
    // Seconds spent in cover after being hit or noticing a target, before peeking out again
    public readonly float profileCoverHoldTime;
    // Whether the NPC sprints while closing in on its target
    public readonly bool profileSprintsWhenApproaching;
    // Whether the NPC attacks whenever it has a line of fire, ignoring weapon range
    public readonly bool profileAttacksOutOfRange;
    // Whether the NPC keeps pulling the trigger on an empty firearm with no ammo left
    public readonly bool profileDryFiresWhenEmpty;

    public F_NpcCombatProfile(bool canMove, enumNpcApproachMode approachFirearm, enumNpcApproachMode approachMelee,
        bool holdsAtFiringRange, bool coverWhenReloading, bool coverWhenHit, bool coverWhenNoticed, float coverHoldTime,
        bool sprintsWhenApproaching, bool attacksOutOfRange, bool dryFiresWhenEmpty)
    {
        profileCanMove = canMove;
        profileApproachFirearm = approachFirearm;
        profileApproachMelee = approachMelee;
        profileHoldsAtFiringRange = holdsAtFiringRange;
        profileCoverWhenReloading = coverWhenReloading;
        profileCoverWhenHit = coverWhenHit;
        profileCoverWhenNoticed = coverWhenNoticed;
        profileCoverHoldTime = coverHoldTime;
        profileSprintsWhenApproaching = sprintsWhenApproaching;
        profileAttacksOutOfRange = attacksOutOfRange;
        profileDryFiresWhenEmpty = dryFiresWhenEmpty;
    }
}

/// <summary>
/// How an NPC works with its allies. Kept apart from its combat profile so any teamwork personality works with any combat
/// approach; a new one is a new enumNpcPersonalityTeamwork value plus a profile in F_Utility_Config_Npc.GetTeamworkProfile.
/// </summary>
public readonly struct F_NpcTeamworkProfile
{
    // Whether the NPC joins in when a nearby ally gets into a fight
    public readonly bool profileHelpsAllies;
    // While fighting alongside an ally, the furthest the NPC strays from it before catching up
    public readonly float profileCombatLeashDistance;
    // Whether the NPC stays near an ally (the player when nearby, otherwise the closest) while not fighting, wandering around it instead of its spawn point
    public readonly bool profileStaysWithAllies;
    // While not fighting, the NPC catches up once further than this from the ally it stays with
    public readonly float profileFollowDistance;

    public F_NpcTeamworkProfile(bool helpsAllies, float combatLeashDistance, bool staysWithAllies, float followDistance)
    {
        profileHelpsAllies = helpsAllies;
        profileCombatLeashDistance = combatLeashDistance;
        profileStaysWithAllies = staysWithAllies;
        profileFollowDistance = followDistance;
    }
}

/// <summary>
/// How well an NPC with a given aiming skill uses firearms. F_NPC reads every firearm aiming decision from its profile,
/// which F_Utility_Config_Npc.GetAimingProfile blends from the key skill level profiles, so retuning aiming is a value
/// change in the config with no new AI code.
/// </summary>
public readonly struct F_NpcAimingProfile
{
    // Degrees per second the NPC turns to track its target while holding a firearm
    public readonly float profileAimTurnSpeed;
    // Chance from 0 to 1 that a shot is aimed on the target; otherwise it is aimed beside the target's body to miss; rolled when it locks on and after every shot
    public readonly float profileAimOnTargetChance;
    // Furthest, in world units beyond the edge of the target's body, a missed shot is aimed (never closer than cfgNpcAimMissOffsetMin)
    public readonly float profileAimMissOffsetMax;
    // Seconds the NPC must keep its target in sight before it pulls the trigger for the first time
    public readonly float profileAimLockOnTime;
    // Multiplies the firearm's fire rate delay between the NPC's shots (1 = as fast as the weapon allows)
    public readonly float profileAimFireDelayMultiplier;
    // Chance from 0 to 1 that the NPC leads its target (aims where it will be when the projectile arrives); rolled when it locks on and after every shot
    public readonly float profileAimLeadChance;
    // Chance from 0 to 1 that the NPC fires anyway when a friendly is in its line of fire; rolled when a friendly steps into the line and after every shot
    public readonly float profileAimFriendlyFireChance;

    public F_NpcAimingProfile(float aimTurnSpeed, float aimOnTargetChance, float aimMissOffsetMax, float aimLockOnTime,
        float aimFireDelayMultiplier, float aimLeadChance, float aimFriendlyFireChance)
    {
        profileAimTurnSpeed = aimTurnSpeed;
        profileAimOnTargetChance = aimOnTargetChance;
        profileAimMissOffsetMax = aimMissOffsetMax;
        profileAimLockOnTime = aimLockOnTime;
        profileAimFireDelayMultiplier = aimFireDelayMultiplier;
        profileAimLeadChance = aimLeadChance;
        profileAimFriendlyFireChance = aimFriendlyFireChance;
    }

    /// <summary>Blends every value of two aiming profiles, so skills between two key levels sit smoothly between them.</summary>
    /// <param name="fromProfile">The profile returned at a blend of 0.</param>
    /// <param name="toProfile">The profile returned at a blend of 1.</param>
    /// <param name="blend">How far from fromProfile to toProfile, from 0 to 1.</param>
    public static F_NpcAimingProfile Lerp(F_NpcAimingProfile fromProfile, F_NpcAimingProfile toProfile, float blend)
    {
        return new F_NpcAimingProfile(
            Mathf.Lerp(fromProfile.profileAimTurnSpeed, toProfile.profileAimTurnSpeed, blend),
            Mathf.Lerp(fromProfile.profileAimOnTargetChance, toProfile.profileAimOnTargetChance, blend),
            Mathf.Lerp(fromProfile.profileAimMissOffsetMax, toProfile.profileAimMissOffsetMax, blend),
            Mathf.Lerp(fromProfile.profileAimLockOnTime, toProfile.profileAimLockOnTime, blend),
            Mathf.Lerp(fromProfile.profileAimFireDelayMultiplier, toProfile.profileAimFireDelayMultiplier, blend),
            Mathf.Lerp(fromProfile.profileAimLeadChance, toProfile.profileAimLeadChance, blend),
            Mathf.Lerp(fromProfile.profileAimFriendlyFireChance, toProfile.profileAimFriendlyFireChance, blend));
    }
}

/// <summary>Global NPC AI tuning, the behaviour profile for each combat personality, and the aiming profile for any aiming skill.</summary>
public static class F_Utility_Config_Npc
{
    // Constants Public: Decisions (combat decisions run every F_NPC repath interval)
    // Seconds an NPC keeps its current weapon before it may switch again
    public const float cfgNpcWeaponSwitchCooldown = 1f;
    // Seconds between an NPC's searches for the closest visible hostile character; while engaged this also re-picks the closest known hostile
    public const float cfgNpcTargetScanInterval = 0.3f;

    // Constants Public: Combat targeting
    // An engaged NPC only drops a target it can see for another hostile in sight that is at least this much closer, so its focus doesn't flicker between enemies at similar distances
    public const float cfgNpcCombatRetargetCloserMargin = 1.5f;
    // Sight cone width in degrees an engaged NPC uses to keep track of every hostile around it (360 = alert to all sides); never narrower than its own sight cone
    public const float cfgNpcCombatAlertSightConeSize = 360f;

    // Constants Public: Sight
    // An NPC loses sight of its target beyond its sight range multiplied by this, which starts its combat memory running out
    // Distance in world units at or within which an NPC notices a target after its minimum awareness delay; the delay
    // blends linearly from there up to its maximum awareness delay at its sight range
    public const float cfgNpcSightAwarenessPointBlankDistance = 1f;

    public const float cfgNpcSightLoseTargetRangeMultiplier = 1.5f;

    // Constants Public: Hearing
    // Seconds an NPC stays at a heard sound's position, looking around, before giving up its investigation
    public const float cfgNpcHearingInvestigateWaitTime = 3f;
    // Fraction of the current move speed used while heading to a heard sound
    public const float cfgNpcHearingInvestigateSpeedMultiplier = 0.75f;

    // Constants Public: Aiming
    // Degrees per second an engaged NPC turns to face its target with a melee weapon (firearms use the aiming skill profile)
    public const float cfgNpcAimTurnSpeed = 540f;
    // An NPC only attacks when facing within this many degrees of its target
    public const float cfgNpcAimToleranceDegrees = 12f;
    // Degrees per second an NPC turns to track a target it is noticing (before it engages)
    public const float cfgNpcNoticeTurnSpeed = 270f;

    // Constants Public: Attacking
    // Fraction of firearm range an NPC closes to before it counts as in range
    public const float cfgNpcFiringRangeFraction = 0.85f;
    // Fraction of melee range the target must be within before an NPC swings
    public const float cfgNpcMeleeEngageRangeFraction = 0.9f;
    // NPCs prefer their firearm, only switching to melee when the target is within melee range multiplied by this...
    public const float cfgNpcMeleeReadyRangeMultiplier = 1f;
    // ...or within this distance, whichever is larger
    public const float cfgNpcMeleeReadyRangeMin = 0f;
    // An NPC without the stamina for a melee swing switches to its firearm (when it has ammo) and only goes back to
    // melee once its stamina is this much above the swing cost, so it doesn't flicker between weapons
    public const float cfgNpcMeleeStaminaResumeMargin = 20f;
    // Seconds between dry-fire clicks for NPCs that keep pulling the trigger on an empty firearm
    public const float cfgNpcDryFireInterval = 0.75f;

    // Constants Public: Approaching
    // Within this distance of its target an NPC stops flanking or cover hopping and charges straight in
    public const float cfgNpcChargeDistance = 3f;
    // NPCs only sprint while further than this from their target
    public const float cfgNpcSprintMinDistance = 2f;
    // NPCs stop sprinting when their stamina drops to their melee stamina cost multiplied by this, keeping enough to swing
    public const float cfgNpcSprintStaminaReserveMultiplier = 1f;
    // After stopping, NPCs only sprint again once their stamina is this much above that reserve, so they don't flicker in and out of sprinting
    public const float cfgNpcSprintStaminaResumeMargin = 20f;
    // Degrees around the target, away from the direct line, that a flanking NPC aims for
    public const float cfgNpcFlankAngleDegrees = 75f;
    // Fraction of its current distance a flanking NPC keeps from its target while circling round
    public const float cfgNpcFlankDistanceFraction = 0.7f;

    // Constants Public: Obstacle breaking (see enumNpcPersonalityCombatWallBehaviour)
    // How far in front of the obstacle's surface, towards itself, an NPC heads when moving up to break it
    public const float cfgNpcObstacleApproachOffset = 0.5f;
    // Radius around the end of its closest route to the goal in which an NPC looks for the weakest wall part to break
    public const float cfgNpcObstacleWeakestSearchRadius = 2f;
    // Seconds an NPC ignores a target it lost interest in because walls stopped it reaching it, before it can notice it again
    public const float cfgNpcObstacleLoseInterestDuration = 10f;

    // Constants Public: Cover
    // Furthest distance from itself an NPC looks for cover
    public const float cfgNpcCoverSearchRadius = 6f;
    // How many rings of points are tested when searching for cover
    public const int cfgNpcCoverSearchRings = 3;
    // How many points are tested on each cover search ring
    public const int cfgNpcCoverSearchPointsPerRing = 10;
    // Cover closer than this to the target is ignored
    public const float cfgNpcCoverMinTargetDistance = 2f;
    // When cover hopping, the next cover must be at least this much closer to the target
    public const float cfgNpcCoverHopMinAdvance = 1f;
    // Furthest distance from itself an NPC looks for a spot to peek out and shoot from
    public const float cfgNpcPeekSearchRadius = 3f;
    // How many rings of points are tested when searching for a peek spot
    public const int cfgNpcPeekSearchRings = 2;
    // How many points are tested on each peek search ring
    public const int cfgNpcPeekSearchPointsPerRing = 8;

    // Constants Public: Friendly fire
    // Radius swept along an NPC's line of fire; a friendly character within it counts as in the way
    public const float cfgNpcFriendlyFireClearanceRadius = 0.3f;
    // Seconds an NPC sticks to melee after switching to it because a friendly blocked its shot and it found no clear shot nearby
    public const float cfgNpcFriendlyFireMeleeModeDuration = 3f;

    // Constants Public: Teamwork (see enumNpcPersonalityTeamwork)
    // An NPC that helps its allies joins fights involving an ally within this distance
    public const float cfgNpcTeamworkHelpRange = 15f;
    // Seconds between an NPC's checks for which ally it should stay with
    public const float cfgNpcTeamworkCompanionScanInterval = 0.5f;
    // Furthest distance an NPC looks for an ally to stay with; it lets go of an ally further than this
    public const float cfgNpcTeamworkCompanionSearchRange = 15f;
    // A friendly player within this distance is always the ally an NPC stays with
    public const float cfgNpcTeamworkPlayerPriorityRange = 10f;
    // An NPC catching up with an ally sprints (when it can sprint) while further than this from it
    public const float cfgNpcTeamworkSprintDistance = 4f;
    // An NPC catching up heads for this fraction of the distance it is allowed from its ally, so it doesn't stop and start at the edge
    public const float cfgNpcTeamworkArriveFraction = 0.6f;
    // An NPC staying with an ally picks wander points within this fraction of its follow distance from that ally
    public const float cfgNpcTeamworkWanderRangeFraction = 0.6f;

    // Constants Private: Teamwork profile values (distances in units)
    private const float cfgNpcProfileTeamworkDistanceNone = 0f;
    // Longer than typical firing ranges, so melee allies can still reach whatever the ally they are helping is shooting at
    private const float cfgNpcProfileTeamworkCombatLeashDistance = 12f;
    private const float cfgNpcProfileTeamworkFollowDistance = 5f;

    // Constants Private: Profile values (the personality profiles below are built from these)
    private const float cfgNpcProfileCoverHoldTimeBalanced = 1.5f;
    private const float cfgNpcProfileCoverHoldTimeDefensive = 3f;
    private const float cfgNpcProfileCoverHoldTimeNone = 0f;

    // Constants Public: Aiming skill misses
    // A missed shot is aimed at least this far, in world units, beyond the edge of the target's body, so it passes beside them
    public const float cfgNpcAimMissOffsetMin = 0.15f;
    // Chance from 0 to 1 that a missed shot is aimed to the left of the target rather than the right
    public const float cfgNpcAimMissLeftChance = 0.5f;

    // Constants Private: Aiming skill key levels (0-100). An NPC's aiming profile blends between the two key levels either
    // side of its skill; add a key level by adding its constants here and an entry to both key arrays below
    private const float cfgNpcAimSkillKeyLevel0 = 0f;
    private const float cfgNpcAimSkillKeyLevel25 = 25f;
    private const float cfgNpcAimSkillKeyLevel50 = 50f;
    private const float cfgNpcAimSkillKeyLevel75 = 75f;
    private const float cfgNpcAimSkillKeyLevel90 = 90f;
    private const float cfgNpcAimSkillKeyLevel100 = 100f;

    // Constants Private: Aiming skill turn speed in degrees per second at each key level
    private const float cfgNpcAimSkillTurnSpeedAt0 = 120f;
    private const float cfgNpcAimSkillTurnSpeedAt25 = 200f;
    private const float cfgNpcAimSkillTurnSpeedAt50 = 320f;
    private const float cfgNpcAimSkillTurnSpeedAt75 = 450f;
    private const float cfgNpcAimSkillTurnSpeedAt90 = 720f;
    // Large enough to snap onto the target every physics step
    private const float cfgNpcAimSkillTurnSpeedAt100 = 100000f;

    // Constants Private: Aiming skill chance from 0 to 1 that a shot is aimed on the target at each key level
    private const float cfgNpcAimSkillOnTargetChanceAt0 = 0.2f;
    private const float cfgNpcAimSkillOnTargetChanceAt25 = 0.5f;
    private const float cfgNpcAimSkillOnTargetChanceAt50 = 0.8f;
    private const float cfgNpcAimSkillOnTargetChanceAt75 = 0.85f;
    private const float cfgNpcAimSkillOnTargetChanceAt90 = 0.95f;
    private const float cfgNpcAimSkillOnTargetChanceAt100 = 1f;

    // Constants Private: Aiming skill furthest miss in world units beyond the target's body at each key level
    private const float cfgNpcAimSkillMissOffsetMaxAt0 = 1.5f;
    private const float cfgNpcAimSkillMissOffsetMaxAt25 = 1.2f;
    private const float cfgNpcAimSkillMissOffsetMaxAt50 = 0.8f;
    private const float cfgNpcAimSkillMissOffsetMaxAt75 = 0.5f;
    private const float cfgNpcAimSkillMissOffsetMaxAt90 = 0.3f;
    private const float cfgNpcAimSkillMissOffsetMaxAt100 = 0f;

    // Constants Private: Aiming skill lock-on time in seconds at each key level
    private const float cfgNpcAimSkillLockOnTimeAt0 = 1f;
    private const float cfgNpcAimSkillLockOnTimeAt25 = 0.7f;
    private const float cfgNpcAimSkillLockOnTimeAt50 = 0.45f;
    private const float cfgNpcAimSkillLockOnTimeAt75 = 0.25f;
    private const float cfgNpcAimSkillLockOnTimeAt90 = 0.12f;
    private const float cfgNpcAimSkillLockOnTimeAt100 = 0f;

    // Constants Private: Aiming skill fire delay multiplier at each key level
    private const float cfgNpcAimSkillFireDelayMultiplierAt0 = 2f;
    private const float cfgNpcAimSkillFireDelayMultiplierAt25 = 1.6f;
    private const float cfgNpcAimSkillFireDelayMultiplierAt50 = 1.3f;
    private const float cfgNpcAimSkillFireDelayMultiplierAt75 = 1.15f;
    private const float cfgNpcAimSkillFireDelayMultiplierAt90 = 1.05f;
    private const float cfgNpcAimSkillFireDelayMultiplierAt100 = 1f;

    // Constants Private: Aiming skill chance from 0 to 1 to lead the target at each key level (none until past 50)
    private const float cfgNpcAimSkillLeadChanceAt0 = 0f;
    private const float cfgNpcAimSkillLeadChanceAt25 = 0f;
    private const float cfgNpcAimSkillLeadChanceAt50 = 0f;
    private const float cfgNpcAimSkillLeadChanceAt75 = 0.35f;
    private const float cfgNpcAimSkillLeadChanceAt90 = 0.75f;
    private const float cfgNpcAimSkillLeadChanceAt100 = 1f;

    // Constants Private: Aiming skill chance from 0 to 1 to fire through a friendly at each key level
    private const float cfgNpcAimSkillFriendlyFireChanceAt0 = 0.5f;
    private const float cfgNpcAimSkillFriendlyFireChanceAt25 = 0.25f;
    private const float cfgNpcAimSkillFriendlyFireChanceAt50 = 0.05f;
    private const float cfgNpcAimSkillFriendlyFireChanceAt75 = 0f;
    private const float cfgNpcAimSkillFriendlyFireChanceAt90 = 0f;
    private const float cfgNpcAimSkillFriendlyFireChanceAt100 = 0f;

    // Aiming skill key levels in ascending order, matching cfgNpcAimSkillKeyProfiles entry for entry
    private static readonly float[] cfgNpcAimSkillKeyLevels =
    {
        cfgNpcAimSkillKeyLevel0, cfgNpcAimSkillKeyLevel25, cfgNpcAimSkillKeyLevel50,
        cfgNpcAimSkillKeyLevel75, cfgNpcAimSkillKeyLevel90, cfgNpcAimSkillKeyLevel100
    };

    // The aiming profile at each key level in cfgNpcAimSkillKeyLevels
    private static readonly F_NpcAimingProfile[] cfgNpcAimSkillKeyProfiles =
    {
        new F_NpcAimingProfile(cfgNpcAimSkillTurnSpeedAt0, cfgNpcAimSkillOnTargetChanceAt0, cfgNpcAimSkillMissOffsetMaxAt0,
            cfgNpcAimSkillLockOnTimeAt0, cfgNpcAimSkillFireDelayMultiplierAt0, cfgNpcAimSkillLeadChanceAt0, cfgNpcAimSkillFriendlyFireChanceAt0),
        new F_NpcAimingProfile(cfgNpcAimSkillTurnSpeedAt25, cfgNpcAimSkillOnTargetChanceAt25, cfgNpcAimSkillMissOffsetMaxAt25,
            cfgNpcAimSkillLockOnTimeAt25, cfgNpcAimSkillFireDelayMultiplierAt25, cfgNpcAimSkillLeadChanceAt25, cfgNpcAimSkillFriendlyFireChanceAt25),
        new F_NpcAimingProfile(cfgNpcAimSkillTurnSpeedAt50, cfgNpcAimSkillOnTargetChanceAt50, cfgNpcAimSkillMissOffsetMaxAt50,
            cfgNpcAimSkillLockOnTimeAt50, cfgNpcAimSkillFireDelayMultiplierAt50, cfgNpcAimSkillLeadChanceAt50, cfgNpcAimSkillFriendlyFireChanceAt50),
        new F_NpcAimingProfile(cfgNpcAimSkillTurnSpeedAt75, cfgNpcAimSkillOnTargetChanceAt75, cfgNpcAimSkillMissOffsetMaxAt75,
            cfgNpcAimSkillLockOnTimeAt75, cfgNpcAimSkillFireDelayMultiplierAt75, cfgNpcAimSkillLeadChanceAt75, cfgNpcAimSkillFriendlyFireChanceAt75),
        new F_NpcAimingProfile(cfgNpcAimSkillTurnSpeedAt90, cfgNpcAimSkillOnTargetChanceAt90, cfgNpcAimSkillMissOffsetMaxAt90,
            cfgNpcAimSkillLockOnTimeAt90, cfgNpcAimSkillFireDelayMultiplierAt90, cfgNpcAimSkillLeadChanceAt90, cfgNpcAimSkillFriendlyFireChanceAt90),
        new F_NpcAimingProfile(cfgNpcAimSkillTurnSpeedAt100, cfgNpcAimSkillOnTargetChanceAt100, cfgNpcAimSkillMissOffsetMaxAt100,
            cfgNpcAimSkillLockOnTimeAt100, cfgNpcAimSkillFireDelayMultiplierAt100, cfgNpcAimSkillLeadChanceAt100, cfgNpcAimSkillFriendlyFireChanceAt100)
    };

    /// <summary>
    /// Returns the firearm aiming profile for an aiming skill, blended between the key level profiles either side of it.
    /// Skills outside the key levels use the nearest end profile.
    /// </summary>
    /// <param name="aimingSkill">The NPC's aiming skill, from 0 (worst) to 100 (perfect).</param>
    public static F_NpcAimingProfile GetAimingProfile(float aimingSkill)
    {
        if (aimingSkill <= cfgNpcAimSkillKeyLevels[0])
        {
            return cfgNpcAimSkillKeyProfiles[0];
        }

        for (int keyIndex = 1; keyIndex < cfgNpcAimSkillKeyLevels.Length; keyIndex++)
        {
            float upperKeyLevel = cfgNpcAimSkillKeyLevels[keyIndex];
            if (aimingSkill <= upperKeyLevel)
            {
                float blend = Mathf.InverseLerp(cfgNpcAimSkillKeyLevels[keyIndex - 1], upperKeyLevel, aimingSkill);
                return F_NpcAimingProfile.Lerp(cfgNpcAimSkillKeyProfiles[keyIndex - 1], cfgNpcAimSkillKeyProfiles[keyIndex], blend);
            }
        }

        return cfgNpcAimSkillKeyProfiles[cfgNpcAimSkillKeyProfiles.Length - 1];
    }

    /// <summary>Returns the behaviour profile for a combat personality.</summary>
    /// <param name="personality">The NPC's combat personality.</param>
    public static F_NpcCombatProfile GetCombatProfile(enumNpcPersonalityCombatApproach personality)
    {
        switch (personality)
        {
            case enumNpcPersonalityCombatApproach.ChargerAggressive:
                return new F_NpcCombatProfile(true, enumNpcApproachMode.Direct, enumNpcApproachMode.Direct,
                    false, false, false, false, cfgNpcProfileCoverHoldTimeNone, true, false, false);
            case enumNpcPersonalityCombatApproach.ChargerFlanker:
                return new F_NpcCombatProfile(true, enumNpcApproachMode.Flank, enumNpcApproachMode.Flank,
                    false, true, false, false, cfgNpcProfileCoverHoldTimeNone, true, false, false);
            case enumNpcPersonalityCombatApproach.DefensiveMobile:
                return new F_NpcCombatProfile(true, enumNpcApproachMode.None, enumNpcApproachMode.None,
                    true, true, true, true, cfgNpcProfileCoverHoldTimeDefensive, false, false, false);
            case enumNpcPersonalityCombatApproach.DefensiveStationary:
                return new F_NpcCombatProfile(false, enumNpcApproachMode.None, enumNpcApproachMode.None,
                    true, false, false, false, cfgNpcProfileCoverHoldTimeNone, false, true, true);
            default:
                return new F_NpcCombatProfile(true, enumNpcApproachMode.Direct, enumNpcApproachMode.CoverHop,
                    true, true, true, false, cfgNpcProfileCoverHoldTimeBalanced, true, false, false);
        }
    }

    /// <summary>Returns the teamwork profile for a teamwork personality.</summary>
    /// <param name="teamwork">The NPC's teamwork personality.</param>
    public static F_NpcTeamworkProfile GetTeamworkProfile(enumNpcPersonalityTeamwork teamwork)
    {
        switch (teamwork)
        {
            case enumNpcPersonalityTeamwork.HelpAlliesInNeed:
                return new F_NpcTeamworkProfile(true, cfgNpcProfileTeamworkCombatLeashDistance, false, cfgNpcProfileTeamworkDistanceNone);
            case enumNpcPersonalityTeamwork.StayCloseSquad:
                return new F_NpcTeamworkProfile(true, cfgNpcProfileTeamworkCombatLeashDistance, true, cfgNpcProfileTeamworkFollowDistance);
            default:
                return new F_NpcTeamworkProfile(false, cfgNpcProfileTeamworkDistanceNone, false, cfgNpcProfileTeamworkDistanceNone);
        }
    }
}
