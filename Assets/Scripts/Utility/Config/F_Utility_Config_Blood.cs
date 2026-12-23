/// <summary>
/// Global configuration for blood: the spray when an ent is hit, and the decals left on the floor by hits and deaths.
/// Colours are set per material in OB_Config_EntMaterials. Values named Tiny and Huge are blended between by damage.
/// </summary>
public static class F_Utility_Config_Blood
{
    // Constants Public: Damage scaling
    // Damage at or below this gives the Tiny values
    public const float cfgBloodDamageTiny = 1f;
    // Damage at or above this gives the Huge values
    public const float cfgBloodDamageHuge = 200f;
    // Shape of the blend; 1 is linear, lower makes small and medium hits bloodier. 0.5 puts 25 damage at about 30% and 50 at about 46%
    public const float cfgBloodDamageCurvePower = 0.5f;

    // Constants Public: Spray particles
    public const int cfgBloodParticleCountTiny = 4;
    public const int cfgBloodParticleCountHuge = 180;
    // Particle diameter in world units
    public const float cfgBloodParticleSizeTiny = 0.05f;
    public const float cfgBloodParticleSizeHuge = 0.14f;
    // Fastest launch speed in world units per second
    public const float cfgBloodParticleSpeedTiny = 4.5f;
    public const float cfgBloodParticleSpeedHuge = 16f;
    // Degrees either side of the hit direction that particles spray in
    public const float cfgBloodParticleSpreadTiny = 14f;
    public const float cfgBloodParticleSpreadHuge = 32f;
    // Seconds each particle lasts
    public const float cfgBloodParticleLifetimeMin = 0.25f;
    public const float cfgBloodParticleLifetimeMax = 0.6f;
    // Random multipliers per particle, so a spray mixes fast fine droplets with slow heavy ones
    public const float cfgBloodParticleSizeRandomMin = 0.4f;
    public const float cfgBloodParticleSizeRandomMax = 1.3f;
    public const float cfgBloodParticleSpeedRandomMin = 0.15f;
    // Speed multiplier for damage without a direction (such as bleeding), which sprays all around
    public const float cfgBloodParticleUndirectedSpeedMultiplier = 0.4f;
    // How much particles stretch along their movement
    public const float cfgBloodParticleStretch = 0.04f;
    // Fraction of the size left at the end of the lifetime
    public const float cfgBloodParticleEndSizeFraction = 0.4f;
    // Fraction of the lifetime after which particles start fading out
    public const float cfgBloodParticleFadeStartFraction = 0.6f;
    // Most particles alive at once across every spray
    public const int cfgBloodParticleCountMax = 2000;
    public const int cfgBloodParticleSortingOrder = 0;

    // Constants Public: Hit decals
    public const int cfgBloodDecalCountTiny = 1;
    public const int cfgBloodDecalCountHuge = 14;
    // Decal diameter in world units
    public const float cfgBloodDecalSizeTiny = 0.2f;
    public const float cfgBloodDecalSizeHuge = 1f;
    // How far decals scatter, as a multiple of the ent's radius
    public const float cfgBloodDecalScatterTiny = 0.6f;
    public const float cfgBloodDecalScatterHuge = 2f;

    // Constants Public: Death decals (the same whatever the final hit dealt)
    // Main splat diameter as a multiple of the ent's largest side, and its smallest size in world units
    public const float cfgBloodDeathDecalSizeMultiplier = 2f;
    public const float cfgBloodDeathDecalSizeMin = 1f;
    // Smaller splats scattered around the main one; their size is a fraction of the main splat
    public const int cfgBloodDeathDecalSatelliteCount = 6;
    public const float cfgBloodDeathDecalSatelliteSizeFraction = 0.3f;
    public const float cfgBloodDeathDecalSatelliteScatter = 1.8f;

    // Constants Public: All decals
    // Random size multipliers per scattered decal
    public const float cfgBloodDecalSizeRandomMin = 0.5f;
    public const float cfgBloodDecalSizeRandomMax = 1.25f;
    // Random brightness multiplier per decal, so overlapping decals stay distinct
    public const float cfgBloodDecalBrightnessMin = 0.75f;
    public const float cfgBloodDecalAlpha = 0.98f;
    // Most decals on the floor at once; the oldest is reused beyond this
    public const int cfgBloodDecalCountMax = 600;
    // Newer decals draw above older ones, counting up to this sorting order before starting again (Unity allows up to 32767)
    public const int cfgBloodDecalSortingOrderMax = 32000;

    // Constants Public: Generated splat shapes (distances are fractions of the splat's radius)
    public const int cfgBloodSplatVariantCount = 6;
    public const int cfgBloodSplatTextureSize = 96;
    public const float cfgBloodSplatCoreRadius = 0.42f;
    // Streaks thrown out from the core, each a line of shrinking drops
    public const int cfgBloodSplatStreakCount = 14;
    public const int cfgBloodSplatStreakDropCount = 3;
    public const float cfgBloodSplatStreakLengthMin = 0.45f;
    public const float cfgBloodSplatStreakLengthMax = 0.9f;
    public const float cfgBloodSplatStreakRadiusStart = 0.14f;
    public const float cfgBloodSplatStreakRadiusEnd = 0.045f;
    // How sharply drops keep their own round shape; lower values web neighbouring drops together
    public const float cfgBloodSplatDropSharpness = 4f;
    // Edge softness; 0 is a hard edge
    public const float cfgBloodSplatEdgeSoftness = 0.4f;
    // Brightness at the middle of a splat, where the blood is thickest; edges are always full brightness
    public const float cfgBloodSplatCentreBrightness = 0.75f;
    // Pixel size of the round droplet used by particles
    public const int cfgBloodDropletTextureSize = 32;
    public const float cfgBloodDropletRadius = 0.85f;
}
