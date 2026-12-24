using UnityEngine;

/// <summary>
/// Small health bar drawn over an ent while it is damaged, using the shared F_GUI_Bar on a world-space canvas.
/// Added automatically by F_Ent; size, thresholds and fill colours come from F_Utility_Config_Damage and the rest of the look from F_Utility_Config_Gui.
/// </summary>
[RequireComponent(typeof(F_Ent))]
public class F_Ent_HealthBar : MonoBehaviour
{
    [Header("Constants Private")]
    private const string healthBarCanvasName = "HealthBar_Canvas";
    private const string healthBarObjectName = "HealthBar_Bar";
    private const float healthBarFullFraction = 1f;
    private const enumGuiFrameStyle healthBarStyle = enumGuiFrameStyle.BarSmall;

    [Header("Privates")]
    private F_Ent healthBarEnt;
    private Canvas healthBarCanvas;
    private F_GUI_Bar healthBar;

    private void Awake()
    {
        healthBarEnt = GetComponent<F_Ent>();
    }

    private void LateUpdate()
    {
        float fraction = healthBarEnt.entStatHealthMax > 0f
            ? Mathf.Clamp01(healthBarEnt.entStatHealth / healthBarEnt.entStatHealthMax)
            : 0f;

        if (healthBarEnt.IsDead || fraction >= healthBarFullFraction)
        {
            if (healthBarCanvas != null)
            {
                healthBarCanvas.enabled = false;
            }
            return;
        }

        // Built when first needed, and again if a scene unload destroyed it while a persistent ent lives on
        if (healthBarCanvas == null)
        {
            CreateBar();
        }

        healthBar.SetFill(fraction);
        healthBar.SetFillColour(GetBarColour(fraction));

        // Centred on the ent's sprite; the bar never rotates with it
        Vector3 centre = F_Utility_Helper_Damage.GetEntBounds(healthBarEnt).center;
        healthBarCanvas.transform.position = new Vector3(centre.x, centre.y, healthBarEnt.transform.position.z);

        F_Utility_Helper_Damage.GetEntSorting(healthBarEnt, out int sortingLayerId, out int sortingOrder);
        healthBarCanvas.sortingLayerID = sortingLayerId;
        healthBarCanvas.sortingOrder = sortingOrder + F_Utility_Config_Damage.cfgHealthBarSortingOrderOffset;
        healthBarCanvas.enabled = true;
    }

    // Builds the bar unparented so the ent's rotation and scale never distort it
    private void CreateBar()
    {
        healthBarCanvas = new GameObject($"{healthBarCanvasName}_{name}").AddComponent<Canvas>();
        healthBarCanvas.renderMode = RenderMode.WorldSpace;

        // Scaled so the style's outline is exactly the configured world thickness
        float outlineThickness = F_Utility_Helper_Gui.GetFrameBorderThickness(healthBarStyle);
        float worldUnitsPerGuiUnit = F_Utility_Config_Damage.cfgHealthBarOutlineThickness / outlineThickness;
        Vector2 barSize = new Vector2(F_Utility_Config_Damage.cfgHealthBarWidth, F_Utility_Config_Damage.cfgHealthBarHeight);
        RectTransform canvasRect = (RectTransform)healthBarCanvas.transform;
        canvasRect.localScale = Vector3.one * worldUnitsPerGuiUnit;
        canvasRect.sizeDelta = barSize / worldUnitsPerGuiUnit + Vector2.one * (outlineThickness * 2f);

        healthBar = F_Utility_Helper_Gui.CreateBar(healthBarObjectName, canvasRect, healthBarStyle);
        F_Utility_Helper_Gui.StretchRect((RectTransform)healthBar.transform);
    }

    private void OnDestroy()
    {
        if (healthBarCanvas != null)
        {
            Destroy(healthBarCanvas.gameObject);
        }
    }

    // Picks the colour of the highest threshold the fraction reaches: green, yellow, orange then red
    private static Color GetBarColour(float fraction)
    {
        if (fraction >= F_Utility_Config_Damage.cfgHealthBarThresholdHigh)
        {
            return F_Utility_Config_Damage.cfgHealthBarColourHigh;
        }
        if (fraction >= F_Utility_Config_Damage.cfgHealthBarThresholdMedium)
        {
            return F_Utility_Config_Damage.cfgHealthBarColourMedium;
        }
        if (fraction >= F_Utility_Config_Damage.cfgHealthBarThresholdLow)
        {
            return F_Utility_Config_Damage.cfgHealthBarColourLow;
        }

        return F_Utility_Config_Damage.cfgHealthBarColourCritical;
    }
}
