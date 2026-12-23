using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Draws all blood in the scene: one shared particle system for sprays and a capped pool of floor decals.
/// Creates itself in the active scene when first needed, so no scene or prefab setup is required, and is cleared with the scene.
/// </summary>
public class F_Effects_Blood : MonoBehaviour
{
    [Header("Constants Private")]
    private const string bloodRootName = "Effects_Blood";
    private const string bloodDecalName = "Decal_Blood";
    private const string bloodParticleShaderName = "Sprites/Default";
    private const float bloodDirectionSqrMin = 0.0001f;
    private const float bloodSpreadAllAround = 180f;

    [Header("Privates")]
    private static F_Effects_Blood bloodInstance;
    private static Sprite[] bloodSplatSprites;
    private static Material bloodParticleMaterial;
    private ParticleSystem bloodParticles;
    // Oldest decal first
    private readonly Queue<SpriteRenderer> bloodDecals = new Queue<SpriteRenderer>();
    private int bloodDecalSortingOrder;

    /// <summary>Sprays blood droplets from a point; the amount, size, speed and spread grow with damage.</summary>
    /// <param name="origin">World position the blood sprays from.</param>
    /// <param name="direction">Direction the hit was travelling in; zero sprays all around.</param>
    /// <param name="damage">Final damage dealt.</param>
    /// <param name="colour">Main blood colour.</param>
    /// <param name="colourDark">Colour droplets randomly vary towards.</param>
    public static void SpawnSpray(Vector3 origin, Vector2 direction, float damage, Color colour, Color colourDark)
    {
        ParticleSystem particles = GetInstance().bloodParticles;
        float intensity = F_Utility_Helper_Blood.GetIntensity(damage);
        int count = Mathf.RoundToInt(Mathf.Lerp(F_Utility_Config_Blood.cfgBloodParticleCountTiny, F_Utility_Config_Blood.cfgBloodParticleCountHuge, intensity));
        float size = Mathf.Lerp(F_Utility_Config_Blood.cfgBloodParticleSizeTiny, F_Utility_Config_Blood.cfgBloodParticleSizeHuge, intensity);
        float speed = Mathf.Lerp(F_Utility_Config_Blood.cfgBloodParticleSpeedTiny, F_Utility_Config_Blood.cfgBloodParticleSpeedHuge, intensity);
        float spread = Mathf.Lerp(F_Utility_Config_Blood.cfgBloodParticleSpreadTiny, F_Utility_Config_Blood.cfgBloodParticleSpreadHuge, intensity);

        if (direction.sqrMagnitude <= bloodDirectionSqrMin)
        {
            direction = Vector2.right;
            spread = bloodSpreadAllAround;
            speed *= F_Utility_Config_Blood.cfgBloodParticleUndirectedSpeedMultiplier;
        }

        direction.Normalize();
        for (int particleIndex = 0; particleIndex < count; particleIndex++)
        {
            float speedRandom = Random.Range(F_Utility_Config_Blood.cfgBloodParticleSpeedRandomMin, 1f);
            particles.Emit(new ParticleSystem.EmitParams
            {
                position = origin,
                velocity = Quaternion.Euler(0f, 0f, Random.Range(-spread, spread)) * direction * (speed * speedRandom),
                startSize = size * Random.Range(F_Utility_Config_Blood.cfgBloodParticleSizeRandomMin, F_Utility_Config_Blood.cfgBloodParticleSizeRandomMax),
                startLifetime = Random.Range(F_Utility_Config_Blood.cfgBloodParticleLifetimeMin, F_Utility_Config_Blood.cfgBloodParticleLifetimeMax),
                startColor = Color.Lerp(colour, colourDark, Random.value)
            }, 1);
        }
    }

    /// <summary>Scatters blood decals on the floor beneath an ent that was hit; the amount, size and scatter grow with damage.</summary>
    /// <param name="entBounds">World bounds of the ent.</param>
    /// <param name="damage">Final damage dealt.</param>
    /// <param name="colour">Decal colour.</param>
    public static void SpawnHitDecals(Bounds entBounds, float damage, Color colour)
    {
        float intensity = F_Utility_Helper_Blood.GetIntensity(damage);
        int count = Mathf.RoundToInt(Mathf.Lerp(F_Utility_Config_Blood.cfgBloodDecalCountTiny, F_Utility_Config_Blood.cfgBloodDecalCountHuge, intensity));
        float diameter = Mathf.Lerp(F_Utility_Config_Blood.cfgBloodDecalSizeTiny, F_Utility_Config_Blood.cfgBloodDecalSizeHuge, intensity);
        float scatter = Mathf.Lerp(F_Utility_Config_Blood.cfgBloodDecalScatterTiny, F_Utility_Config_Blood.cfgBloodDecalScatterHuge, intensity);
        GetInstance().ScatterDecals(entBounds, count, diameter, scatter, colour);
    }

    /// <summary>Leaves a large splat with smaller ones around it beneath an ent that died, sized by the ent rather than the damage.</summary>
    /// <param name="entBounds">World bounds of the ent.</param>
    /// <param name="colour">Decal colour.</param>
    public static void SpawnDeathDecals(Bounds entBounds, Color colour)
    {
        F_Effects_Blood blood = GetInstance();
        float diameter = Mathf.Max(
            F_Utility_Config_Blood.cfgBloodDeathDecalSizeMin,
            Mathf.Max(entBounds.size.x, entBounds.size.y) * F_Utility_Config_Blood.cfgBloodDeathDecalSizeMultiplier);
        blood.PlaceDecal(entBounds.center, diameter, colour);
        blood.ScatterDecals(
            entBounds,
            F_Utility_Config_Blood.cfgBloodDeathDecalSatelliteCount,
            diameter * F_Utility_Config_Blood.cfgBloodDeathDecalSatelliteSizeFraction,
            F_Utility_Config_Blood.cfgBloodDeathDecalSatelliteScatter,
            colour);
    }

    // Generates the shared shapes while the game starts, so the first hit doesn't hitch.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureSharedAssets()
    {
        if (bloodSplatSprites == null || bloodSplatSprites[0] == null)
        {
            bloodSplatSprites = F_Utility_Helper_Blood.CreateSplatSprites();
        }

        if (bloodParticleMaterial == null)
        {
            bloodParticleMaterial = new Material(Shader.Find(bloodParticleShaderName))
            {
                mainTexture = F_Utility_Helper_Blood.CreateDropletTexture()
            };
        }
    }

    private static F_Effects_Blood GetInstance()
    {
        if (bloodInstance == null)
        {
            EnsureSharedAssets();
            bloodInstance = new GameObject(bloodRootName).AddComponent<F_Effects_Blood>();
            bloodInstance.BuildParticles();
        }

        return bloodInstance;
    }

    // Sets up the shared particle system; particles are only ever emitted by SpawnSpray.
    private void BuildParticles()
    {
        bloodParticles = gameObject.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = bloodParticles.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = F_Utility_Config_Blood.cfgBloodParticleCountMax;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

        ParticleSystem.EmissionModule emission = bloodParticles.emission;
        emission.enabled = false;
        ParticleSystem.ShapeModule shape = bloodParticles.shape;
        shape.enabled = false;

        // Droplets burst out, then slow to a stop as they land
        ParticleSystem.VelocityOverLifetimeModule velocity = bloodParticles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.speedModifier = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        ParticleSystem.SizeOverLifetimeModule size = bloodParticles.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, F_Utility_Config_Blood.cfgBloodParticleEndSizeFraction));

        Gradient fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f) },
            new[] { new GradientAlphaKey(1f, F_Utility_Config_Blood.cfgBloodParticleFadeStartFraction), new GradientAlphaKey(0f, 1f) });
        ParticleSystem.ColorOverLifetimeModule colour = bloodParticles.colorOverLifetime;
        colour.enabled = true;
        colour.color = fade;

        ParticleSystemRenderer particleRenderer = GetComponent<ParticleSystemRenderer>();
        particleRenderer.sharedMaterial = bloodParticleMaterial;
        particleRenderer.renderMode = ParticleSystemRenderMode.Stretch;
        particleRenderer.velocityScale = F_Utility_Config_Blood.cfgBloodParticleStretch;
        particleRenderer.lengthScale = 1f;
        particleRenderer.sortingLayerName = F_Logic_Globals.layerParticle;
        particleRenderer.sortingOrder = F_Utility_Config_Blood.cfgBloodParticleSortingOrder;

        // Emitting into a stopped system does nothing, so make sure it runs before the first spray
        bloodParticles.Play();
    }

    // Places decals at random points within a multiple of the ent's radius.
    private void ScatterDecals(Bounds entBounds, int count, float diameter, float scatter, Color colour)
    {
        float scatterRadius = Mathf.Max(entBounds.extents.x, entBounds.extents.y) * scatter;
        for (int decalIndex = 0; decalIndex < count; decalIndex++)
        {
            Vector3 position = entBounds.center + (Vector3)(Random.insideUnitCircle * scatterRadius);
            float sizeRandom = Random.Range(F_Utility_Config_Blood.cfgBloodDecalSizeRandomMin, F_Utility_Config_Blood.cfgBloodDecalSizeRandomMax);
            PlaceDecal(position, diameter * sizeRandom, colour);
        }
    }

    // Places one randomly shaped, rotated and shaded decal above every older one.
    private void PlaceDecal(Vector3 position, float diameter, Color colour)
    {
        SpriteRenderer decal = bloodDecals.Count < F_Utility_Config_Blood.cfgBloodDecalCountMax ? CreateDecal() : bloodDecals.Dequeue();
        bloodDecals.Enqueue(decal);

        decal.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)));
        // Splat sprites are one world unit wide, so scale is the diameter
        decal.transform.localScale = Vector3.one * diameter;
        decal.sprite = bloodSplatSprites[Random.Range(0, bloodSplatSprites.Length)];

        Color decalColour = colour * Random.Range(F_Utility_Config_Blood.cfgBloodDecalBrightnessMin, 1f);
        decalColour.a = colour.a * F_Utility_Config_Blood.cfgBloodDecalAlpha;
        decal.color = decalColour;

        decal.sortingOrder = bloodDecalSortingOrder;
        bloodDecalSortingOrder = (bloodDecalSortingOrder + 1) % F_Utility_Config_Blood.cfgBloodDecalSortingOrderMax;
    }

    private SpriteRenderer CreateDecal()
    {
        GameObject decalObject = new GameObject(bloodDecalName);
        decalObject.transform.SetParent(transform, false);
        SpriteRenderer decal = decalObject.AddComponent<SpriteRenderer>();
        decal.sortingLayerName = F_Logic_Globals.layerFloorDecal;
        return decal;
    }
}
