using UnityEngine;

/// <summary>
/// Draws a transparent cone showing what an NPC can see while the player is sneaking. The cone uses the NPC's live view
/// angle and range and is clipped by anything that blocks its sight. Its colour follows the NPC's awareness thought
/// (idle, Suspicious, Alerted) using the thought colours in F_Utility_Config_NpcThoughts. Added automatically by F_NPC;
/// tuning lives in F_Utility_Config_Stealth and F_Utility_Config_Colours.
/// </summary>
[RequireComponent(typeof(F_NPC))]
public class F_NPC_VisionCone : MonoBehaviour
{
    [Header("Constants Private")]
    private const string visionConeObjectName = "NPC_VisionCone";
    private const string visionConeShaderName = "Sprites/Default";
    private const float visionConeFullCircleDegrees = 360f;
    private const float visionConeHalfFraction = 0.5f;
    private const int visionConeMinimumRayCount = 1;
    private const int visionConeCentreVertexIndex = 0;
    private const int visionConeTriangleIndexCount = 3;

    [Header("Privates")]
    private static Material visionConeSharedMaterial;
    private F_NPC visionConeNpc;
    private Transform visionConeTransform;
    private MeshRenderer visionConeRenderer;
    private Mesh visionConeMesh;
    private Vector3[] visionConeVertices;
    private Color[] visionConeColours;
    private float visionConeVisibility;
    private Color visionConeColour;
    private int visionConeRayCount;

    private void Awake()
    {
        visionConeNpc = GetComponent<F_NPC>();
        visionConeColour = F_Utility_Config_Colours.cfgColourStealthVisionConeIdle;
        CreateVisionConeObject();
    }

    private void LateUpdate()
    {
        EnsureVisionConeObjectExists();
        UpdateVisibility();

        bool isVisible = visionConeVisibility > 0f;
        if (visionConeRenderer.enabled != isVisible)
        {
            visionConeRenderer.enabled = isVisible;
        }

        if (isVisible)
        {
            UpdateColour();
            UpdateConeMesh();
        }
    }

    private void OnDisable()
    {
        visionConeVisibility = 0f;
        if (visionConeRenderer != null)
        {
            visionConeRenderer.enabled = false;
        }
    }

    private void OnDestroy()
    {
        DestroyVisionConeObject();
    }

    // Fades the cone in while the player sneaks and the NPC is alive, and out otherwise.
    private void UpdateVisibility()
    {
        float targetVisibility = F_PlayerStealth.IsStealthModeActive && !visionConeNpc.IsDead ? 1f : 0f;
        float fadeStep = F_Utility_Config_Stealth.cfgStealthVisionConeFadeDuration > 0f
            ? Time.deltaTime / F_Utility_Config_Stealth.cfgStealthVisionConeFadeDuration
            : 1f;
        visionConeVisibility = Mathf.MoveTowards(visionConeVisibility, targetVisibility, fadeStep);
    }

    // Blends towards the colour of the NPC's current awareness thought.
    private void UpdateColour()
    {
        Color targetColour = F_Utility_Config_NpcThoughts.GetThoughtColour(visionConeNpc.AwarenessThought,
            F_Utility_Config_Colours.cfgColourStealthVisionConeIdle);
        float blendStep = F_Utility_Config_Stealth.cfgStealthVisionConeColourBlendDuration > 0f
            ? Time.deltaTime / F_Utility_Config_Stealth.cfgStealthVisionConeColourBlendDuration
            : 1f;
        visionConeColour = Color.Lerp(visionConeColour, targetColour, Mathf.Clamp01(blendStep));
    }

    // Casts sight rays across the view angle and builds a fan from the NPC's eye to where each ray stops.
    private void UpdateConeMesh()
    {
        Vector2 visionOrigin = transform.position;
        float visionRange = visionConeNpc.VisionRange;
        float coneSize = Mathf.Min(visionConeNpc.VisionConeSize, visionConeFullCircleDegrees);
        int rayCount = Mathf.Max(visionConeMinimumRayCount,
            Mathf.CeilToInt(coneSize / F_Utility_Config_Stealth.cfgStealthVisionConeDegreesPerRay));
        EnsureMeshCapacity(rayCount);

        float startAngle = visionConeNpc.VisionFacingAngle - coneSize * visionConeHalfFraction;
        float angleStep = coneSize / rayCount;
        Color centreColour = GetFadedColour(F_Utility_Config_Stealth.cfgStealthVisionConeAlphaCentre);
        Color edgeColour = GetFadedColour(F_Utility_Config_Stealth.cfgStealthVisionConeAlphaEdge);

        visionConeVertices[visionConeCentreVertexIndex] = Vector3.zero;
        visionConeColours[visionConeCentreVertexIndex] = centreColour;
        for (int rayIndex = 0; rayIndex <= rayCount; rayIndex++)
        {
            float rayAngle = (startAngle + angleStep * rayIndex) * Mathf.Deg2Rad;
            Vector2 rayDirection = new Vector2(Mathf.Cos(rayAngle), Mathf.Sin(rayAngle));
            float sightDistance = F_Utility_Helper_Npc.GetSightDistance(visionOrigin, rayDirection, visionRange, transform);
            int vertexIndex = rayIndex + 1;
            visionConeVertices[vertexIndex] = rayDirection * sightDistance;
            visionConeColours[vertexIndex] = edgeColour;
        }

        visionConeTransform.SetPositionAndRotation(new Vector3(visionOrigin.x, visionOrigin.y, transform.position.z), Quaternion.identity);
        visionConeMesh.vertices = visionConeVertices;
        visionConeMesh.colors = visionConeColours;
        visionConeMesh.RecalculateBounds();
    }

    // The current awareness colour at a given opacity, scaled by the fade.
    private Color GetFadedColour(float alpha)
    {
        Color fadedColour = visionConeColour;
        fadedColour.a *= alpha * visionConeVisibility;
        return fadedColour;
    }

    // Rebuilds the vertex buffers and fan triangles only when the number of rays changes (e.g. the cone widens on engage).
    private void EnsureMeshCapacity(int rayCount)
    {
        if (rayCount == visionConeRayCount && visionConeVertices != null)
        {
            return;
        }

        visionConeRayCount = rayCount;
        int vertexCount = rayCount + 2;
        visionConeVertices = new Vector3[vertexCount];
        visionConeColours = new Color[vertexCount];
        int[] triangles = new int[rayCount * visionConeTriangleIndexCount];
        for (int segmentIndex = 0; segmentIndex < rayCount; segmentIndex++)
        {
            int triangleStart = segmentIndex * visionConeTriangleIndexCount;
            triangles[triangleStart] = visionConeCentreVertexIndex;
            triangles[triangleStart + 1] = segmentIndex + 2;
            triangles[triangleStart + 2] = segmentIndex + 1;
        }

        visionConeMesh.Clear();
        visionConeMesh.vertices = visionConeVertices;
        visionConeMesh.colors = visionConeColours;
        visionConeMesh.triangles = triangles;
    }

    // Builds the cone as an unparented object so the NPC's rotation and scale never distort it.
    private void CreateVisionConeObject()
    {
        GameObject visionConeObject = new GameObject($"{visionConeObjectName}_{name}");
        visionConeTransform = visionConeObject.transform;

        visionConeMesh = new Mesh { name = visionConeObjectName };
        visionConeMesh.MarkDynamic();
        visionConeObject.AddComponent<MeshFilter>().sharedMesh = visionConeMesh;

        visionConeRenderer = visionConeObject.AddComponent<MeshRenderer>();
        visionConeRenderer.sharedMaterial = GetSharedMaterial();
        visionConeRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        visionConeRenderer.receiveShadows = false;
        visionConeRenderer.sortingLayerName = F_Utility_Config_Stealth.cfgStealthVisionConeSortingLayerName;
        visionConeRenderer.sortingOrder = F_Utility_Config_Stealth.cfgStealthVisionConeSortingOrder;
        visionConeRenderer.enabled = false;
        visionConeRayCount = 0;
        visionConeVertices = null;
    }

    // The cone is unparented, so a scene unload can destroy it while a persistent NPC lives on.
    private void EnsureVisionConeObjectExists()
    {
        if (visionConeRenderer == null)
        {
            DestroyVisionConeObject();
            CreateVisionConeObject();
        }
    }

    private void DestroyVisionConeObject()
    {
        if (visionConeTransform != null)
        {
            Destroy(visionConeTransform.gameObject);
        }

        if (visionConeMesh != null)
        {
            Destroy(visionConeMesh);
        }
    }

    // One material is shared by every cone; per-cone colour and fade come from vertex colours.
    private static Material GetSharedMaterial()
    {
        if (visionConeSharedMaterial == null)
        {
            visionConeSharedMaterial = new Material(Shader.Find(visionConeShaderName));
        }

        return visionConeSharedMaterial;
    }
}
