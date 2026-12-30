/// <summary>What an NPC is currently doing. Drives F_NPC movement.</summary>
/// <remarks>Serialised by index: only append new values at the end, never reorder or remove existing ones.</remarks>
public enum enumNpcState
{
    Idle,
    Wander,
    Chase,
    // Standing still while attacking its target
    Attack,
    // Moving to, or holding, a position its target can't shoot
    Cover,
    // Moving around its target's side to attack from another angle
    Flank,
    // Engaged with its target but deliberately not moving
    Hold,
    // Moving to a spot with a clear shot because a friendly is in its line of fire
    Reposition,
    // Catching up with the ally it is staying close to or helping
    Follow,
    // Heading to where it last saw its target, which it can no longer see
    Search,
    // Heading to the last hostile sound it heard, while not engaged
    Investigate
}

/// <summary>What stands between an NPC and its target along its line of fire.</summary>
/// <remarks>Serialised by index: only append new values at the end, never reorder or remove existing ones.</remarks>
public enum enumNpcLineOfFire
{
    // Nothing in the way
    Clear,
    // Only friendly characters are in the way
    BlockedByFriendly,
    // Walls or other shot-blocking ents are in the way
    Blocked
}

/// <summary>How an NPC fights once it notices a target. Each value maps to a behaviour profile in F_Utility_Config_Npc.</summary>
/// <remarks>Serialised by index: only append new values at the end, never reorder or remove existing ones.</remarks>
public enum enumNpcPersonalityCombatApproach
{
    // Mixes offence and defence: uses cover, returns fire, then smartly approaches when out of ammo or melee only
    Balanced,
    // Sprints straight at the target by the fastest route, attacking all the way, and never stops
    ChargerAggressive,
    // Runs at the target around the back of cover or other NPCs, using cover a little when reloading
    ChargerFlanker,
    // Gets to cover and defends itself, but never charges the target
    DefensiveMobile,
    // Never moves; returns fire on the spot, even when out of ammo or out of range
    DefensiveStationary
}

/// <summary>How an NPC works with its allies, whatever its combat approach. Each value maps to a teamwork profile in F_Utility_Config_Npc.</summary>
/// <remarks>Serialised by index: only append new values at the end, never reorder or remove existing ones.</remarks>
public enum enumNpcPersonalityTeamwork
{
    // Does its own thing with no care for what its allies are doing
    LoneWolf,
    // Does its own thing until a nearby ally gets into a fight, then joins in and fights loosely around that ally
    HelpAlliesInNeed,
    // Helps allies in fights, and out of combat stays close to them (the player when nearby), wandering around them
    StayCloseSquad
}

/// <summary>
/// What an NPC does when walls stop it reaching its goal (its target while engaged, or a heard sound while investigating):
/// either it is trapped, or the goal is walled in. Walls only matter while it can neither shoot the target directly nor reach it.
/// </summary>
/// <remarks>Serialised by index: only append new values at the end, never reorder or remove existing ones.</remarks>
public enum enumNpcPersonalityCombatWallBehaviour
{
    // Never attacks walls intentionally; when trapped or the goal is walled in, it loses interest in the goal
    NeverBreakWalls,
    // When blocked, breaks the weakest nearby part of the wall, only until it can shoot the target directly or has a route to it again
    BreakWallsToReachTarget
}

/// <summary>How an NPC moves when it wants to close the distance to its target.</summary>
/// <remarks>Serialised by index: only append new values at the end, never reorder or remove existing ones.</remarks>
public enum enumNpcApproachMode
{
    // Never closes the distance
    None,
    // Straight at the target by the fastest route
    Direct,
    // Around the target's side, preferring points the target can't shoot
    Flank,
    // Hops between cover points that get closer to the target
    CoverHop
}

/// <summary>Which of its equipped weapons an NPC wants to be holding.</summary>
/// <remarks>Serialised by index: only append new values at the end, never reorder or remove existing ones.</remarks>
public enum enumNpcWeaponChoice
{
    None,
    Melee,
    Firearm
}

/// <summary>
/// The thought icon shown above an NPC's head. Each value maps to a sprite and display duration in
/// F_Utility_Config_NpcThoughts, so a new thought is a new value here plus its config entry.
/// </summary>
/// <remarks>Serialised by index: only append new values at the end, never reorder or remove existing ones.</remarks>
public enum enumNpcThought
{
    // Nothing shown
    None,
    // A target is in sight but has not been fully noticed yet (question mark)
    Suspicious,
    // The target has just been fully noticed and engaged (exclamation mark)
    Alerted
}
