using UnityEngine;
using UnityEngine.UI;

/// <summary>A filled box with an outline, drawn entirely in code. The base of every panel, button, slot and bar.</summary>
/// <remarks>Colours and thickness come from the chosen style, so changing F_Utility_Config_Gui restyles every frame.
/// Also draws in edit mode, so frames placed by hand in prefabs and scenes look the same as in game.</remarks>
[RequireComponent(typeof(CanvasRenderer))]
public class F_GUI_Frame : MaskableGraphic
{
    [Header("Frame Settings")]
    public enumGuiFrameStyle frameStyle;

    [Header("Privates")]
    private Color? frameFillOverride;
    private Color? frameBorderOverride;
    private bool frameBorderHidden;

    /// <summary>Thickness of the outline; content should be inset by at least this much.</summary>
    public float BorderThickness => F_Utility_Helper_Gui.GetFrameBorderThickness(frameStyle);

    /// <summary>Replaces the style's fill colour.</summary>
    public void SetFillColour(Color fillColour)
    {
        if (frameFillOverride != fillColour)
        {
            frameFillOverride = fillColour;
            SetVerticesDirty();
        }
    }

    /// <summary>Replaces the style's outline colour, e.g. to show hover or selection.</summary>
    public void SetBorderColour(Color borderColour)
    {
        if (frameBorderOverride != borderColour)
        {
            frameBorderOverride = borderColour;
            SetVerticesDirty();
        }
    }

    /// <summary>Shows or hides the outline; the fill covers the whole frame while it is hidden.</summary>
    public void SetBorderVisible(bool isVisible)
    {
        if (frameBorderHidden == isVisible)
        {
            frameBorderHidden = !isVisible;
            SetVerticesDirty();
        }
    }

    protected override void OnPopulateMesh(VertexHelper vertexHelper)
    {
        vertexHelper.Clear();
        Rect outer = GetPixelAdjustedRect();
        float thickness = frameBorderHidden ? 0f : Mathf.Min(BorderThickness, outer.width * 0.5f, outer.height * 0.5f);
        Rect inner = Rect.MinMaxRect(outer.xMin + thickness, outer.yMin + thickness, outer.xMax - thickness, outer.yMax - thickness);

        AddQuad(vertexHelper, inner, color * (frameFillOverride ?? F_Utility_Helper_Gui.GetFrameFillColour(frameStyle)));
        if (thickness <= 0f)
        {
            return;
        }

        Color borderColour = color * (frameBorderOverride ?? F_Utility_Helper_Gui.GetFrameBorderColour(frameStyle));
        AddQuad(vertexHelper, Rect.MinMaxRect(outer.xMin, inner.yMax, outer.xMax, outer.yMax), borderColour);
        AddQuad(vertexHelper, Rect.MinMaxRect(outer.xMin, outer.yMin, outer.xMax, inner.yMin), borderColour);
        AddQuad(vertexHelper, Rect.MinMaxRect(outer.xMin, inner.yMin, inner.xMin, inner.yMax), borderColour);
        AddQuad(vertexHelper, Rect.MinMaxRect(inner.xMax, inner.yMin, outer.xMax, inner.yMax), borderColour);
    }

    private static void AddQuad(VertexHelper vertexHelper, Rect quad, Color32 quadColour)
    {
        int firstVertex = vertexHelper.currentVertCount;
        vertexHelper.AddVert(new Vector3(quad.xMin, quad.yMin), quadColour, Vector2.zero);
        vertexHelper.AddVert(new Vector3(quad.xMin, quad.yMax), quadColour, Vector2.up);
        vertexHelper.AddVert(new Vector3(quad.xMax, quad.yMax), quadColour, Vector2.one);
        vertexHelper.AddVert(new Vector3(quad.xMax, quad.yMin), quadColour, Vector2.right);
        vertexHelper.AddTriangle(firstVertex, firstVertex + 1, firstVertex + 2);
        vertexHelper.AddTriangle(firstVertex + 2, firstVertex + 3, firstVertex);
    }
}
