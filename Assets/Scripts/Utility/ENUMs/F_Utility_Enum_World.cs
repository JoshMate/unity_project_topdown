public enum enumMaterialType
{
    Dirt,
    Sand,
    Snow,
    Grass,
    Wood,
    Plastic,
    Stone,
    Metal,
    Composite,
    Glass,
    Perspex,
    Meat,
    Water,
    Air
}

// Environment type of a scene; each value maps to a ground sprite in F_Scene_Settings
public enum enumBiome
{
    Grass,
    Snow,
    Desert
}

// Outline and collision shape of a world object; each value maps to a sprite in OB_Config_WorldShapes
public enum enumWorldShape
{
    WallSquare,
    WallHalf,
    WallStrip,
    WallRamp,
    WallBollard,
    WallThinSquare,
    WallThinWall,
    WallThinCorner,
    WallThinWindowFrame,
    WallThinWindowPane,
    FloorSquare,
    FloorHalf
}

// Layer a world shape occupies in a cell; a cell holds at most one world object per layer, and Wall shapes bound structures
public enum enumWorldShapeLayer
{
    Wall,
    Floor
}


