using System.Collections.Generic;
using UnityEngine;

/// <summary>Scales blood by damage and generates the white blood shapes that are tinted per ent.</summary>
public static class F_Utility_Helper_Blood
{
    [Header("Constants Private")]
    private const float bloodPixelCentre = 0.5f;
    private const float bloodDistanceSqrMin = 0.00001f;
    // Combined drop strength at which a pixel is inside the shape
    private const float bloodShapeThreshold = 1f;
    // Combined drop strength at which a pixel reaches the centre brightness
    private const float bloodShapeThickStrength = 20f;

    /// <summary>Converts damage into how bloody it is, easing smoothly from tiny to huge.</summary>
    /// <param name="damage">Final damage dealt.</param>
    /// <returns>0 for tiny damage up to 1 for huge damage.</returns>
    public static float GetIntensity(float damage)
    {
        return Mathf.InverseLerp(
            Mathf.Pow(F_Utility_Config_Blood.cfgBloodDamageTiny, F_Utility_Config_Blood.cfgBloodDamageCurvePower),
            Mathf.Pow(F_Utility_Config_Blood.cfgBloodDamageHuge, F_Utility_Config_Blood.cfgBloodDamageCurvePower),
            Mathf.Pow(Mathf.Max(0f, damage), F_Utility_Config_Blood.cfgBloodDamageCurvePower));
    }

    /// <summary>Generates every splat variant into one shared texture, so all decals can batch. Each sprite is one world unit wide.</summary>
    public static Sprite[] CreateSplatSprites()
    {
        int size = F_Utility_Config_Blood.cfgBloodSplatTextureSize;
        int variantCount = F_Utility_Config_Blood.cfgBloodSplatVariantCount;
        Texture2D texture = CreateTexture(size * variantCount, size);
        Sprite[] sprites = new Sprite[variantCount];
        for (int variantIndex = 0; variantIndex < variantCount; variantIndex++)
        {
            int pixelX = variantIndex * size;
            DrawDrops(texture, pixelX, size, CreateSplatDrops());
            sprites[variantIndex] = Sprite.Create(texture, new Rect(pixelX, 0f, size, size), Vector2.one * bloodPixelCentre, size, 0, SpriteMeshType.FullRect);
        }

        texture.Apply();
        return sprites;
    }

    /// <summary>Generates the round droplet texture used by spray particles.</summary>
    public static Texture2D CreateDropletTexture()
    {
        int size = F_Utility_Config_Blood.cfgBloodDropletTextureSize;
        Texture2D texture = CreateTexture(size, size);
        DrawDrops(texture, 0, size, new List<Vector3> { new Vector3(0f, 0f, F_Utility_Config_Blood.cfgBloodDropletRadius) });
        texture.Apply();
        return texture;
    }

    private static Texture2D CreateTexture(int width, int height)
    {
        return new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
    }

    // Lays out a random splat as drops (xy: position, z: radius): a core with streaks of shrinking drops thrown outwards.
    private static List<Vector3> CreateSplatDrops()
    {
        List<Vector3> drops = new List<Vector3> { new Vector3(0f, 0f, F_Utility_Config_Blood.cfgBloodSplatCoreRadius) };
        for (int streakIndex = 0; streakIndex < F_Utility_Config_Blood.cfgBloodSplatStreakCount; streakIndex++)
        {
            Vector2 streakDirection = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)) * Vector2.right;
            float streakLength = Random.Range(F_Utility_Config_Blood.cfgBloodSplatStreakLengthMin, F_Utility_Config_Blood.cfgBloodSplatStreakLengthMax);
            for (int dropIndex = 1; dropIndex <= F_Utility_Config_Blood.cfgBloodSplatStreakDropCount; dropIndex++)
            {
                float streakProgress = (float)dropIndex / F_Utility_Config_Blood.cfgBloodSplatStreakDropCount;
                Vector2 position = streakDirection * Mathf.Lerp(F_Utility_Config_Blood.cfgBloodSplatCoreRadius * bloodPixelCentre, streakLength, streakProgress);
                float radius = Mathf.Lerp(F_Utility_Config_Blood.cfgBloodSplatStreakRadiusStart, F_Utility_Config_Blood.cfgBloodSplatStreakRadiusEnd, streakProgress);
                drops.Add(new Vector3(position.x, position.y, radius));
            }
        }

        return drops;
    }

    // Draws drops into a square of the texture as one liquid shape; nearby drops merge together.
    private static void DrawDrops(Texture2D texture, int pixelX, int size, List<Vector3> drops)
    {
        Color[] pixels = new Color[size * size];
        float halfSize = size * bloodPixelCentre;
        float softness = F_Utility_Config_Blood.cfgBloodSplatEdgeSoftness;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float positionX = (x + bloodPixelCentre) / halfSize - 1f;
                float positionY = (y + bloodPixelCentre) / halfSize - 1f;
                float strength = 0f;
                foreach (Vector3 drop in drops)
                {
                    float offsetX = positionX - drop.x;
                    float offsetY = positionY - drop.y;
                    float falloff = drop.z * drop.z / Mathf.Max(bloodDistanceSqrMin, offsetX * offsetX + offsetY * offsetY);
                    strength += Mathf.Pow(falloff, F_Utility_Config_Blood.cfgBloodSplatDropSharpness);
                }

                float thickness = Mathf.InverseLerp(bloodShapeThreshold, bloodShapeThickStrength, strength);
                float brightness = Mathf.Lerp(1f, F_Utility_Config_Blood.cfgBloodSplatCentreBrightness, thickness);
                float alpha = softness > 0f
                    ? Mathf.InverseLerp(bloodShapeThreshold - softness, bloodShapeThreshold + softness, strength)
                    : strength >= bloodShapeThreshold ? 1f : 0f;
                pixels[y * size + x] = new Color(brightness, brightness, brightness, alpha);
            }
        }

        texture.SetPixels(pixelX, 0, size, size, pixels);
    }
}
