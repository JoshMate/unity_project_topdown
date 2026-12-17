using System;
using UnityEngine;

/// <summary>
/// Per-shape world configuration. One entry exists for every enumWorldShape value in OB_Config_WorldShapes,
/// and world objects use the entry matching their worldShape.
/// </summary>
[Serializable]
public class F_World_ShapeSettings
{
    [Header("Shape")]
    public enumWorldShape shapeType;
    // Cell layer: one Wall and one Floor object may share a cell, never two of the same layer
    public enumWorldShapeLayer shapeLayer;

    [Header("Sprites")]
    // Sprite whose alpha defines the visual outline and whose physics shape defines the collider
    public Sprite shapeSprite;
}
