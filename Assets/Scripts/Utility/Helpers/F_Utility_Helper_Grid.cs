using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Grid cell shape helpers: lines, hollow or filled boxes and ellipses, flood fills and enclosed structure detection.
/// They know nothing about levels; callers pass predicates describing which cells are open or walls.
/// </summary>
public static class F_Utility_Helper_Grid
{
    [Header("Constants Private")]
    private const float gridHalf = 0.5f;
    private static readonly Vector2Int[] gridOrthogonalDirections = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
    private static readonly Vector2Int[] gridAllDirections =
    {
        Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left,
        new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, -1), new Vector2Int(-1, 1)
    };

    /// <summary>Adds every cell on a straight line between two cells (inclusive), with no gaps.</summary>
    public static void AddLineCells(Vector2Int fromCell, Vector2Int toCell, List<Vector2Int> cells)
    {
        Vector2Int cellDelta = toCell - fromCell;
        int stepCount = Mathf.Max(Mathf.Abs(cellDelta.x), Mathf.Abs(cellDelta.y));
        cells.Add(fromCell);
        for (int stepIndex = 1; stepIndex <= stepCount; stepIndex++)
        {
            float stepFraction = (float)stepIndex / stepCount;
            cells.Add(fromCell + new Vector2Int(Mathf.RoundToInt(cellDelta.x * stepFraction), Mathf.RoundToInt(cellDelta.y * stepFraction)));
        }
    }

    /// <summary>Adds the cells of the rectangle with two opposite corners.</summary>
    /// <param name="isFilled">True to add every cell inside the rectangle, false for only its outline.</param>
    public static void AddBoxCells(Vector2Int cornerA, Vector2Int cornerB, bool isFilled, List<Vector2Int> cells)
    {
        Vector2Int minCell = Vector2Int.Min(cornerA, cornerB);
        Vector2Int maxCell = Vector2Int.Max(cornerA, cornerB);
        for (int x = minCell.x; x <= maxCell.x; x++)
        {
            for (int y = minCell.y; y <= maxCell.y; y++)
            {
                if (isFilled || x == minCell.x || x == maxCell.x || y == minCell.y || y == maxCell.y)
                {
                    cells.Add(new Vector2Int(x, y));
                }
            }
        }
    }

    /// <summary>
    /// Adds the cells of the ellipse fitted inside the rectangle with two opposite corners. The outline is
    /// edge-connected, so it fully encloses its inside (a wall ring has no diagonal leaks).
    /// </summary>
    /// <param name="isFilled">True to add every cell inside the ellipse, false for only its outline.</param>
    public static void AddEllipseCells(Vector2Int cornerA, Vector2Int cornerB, bool isFilled, List<Vector2Int> cells)
    {
        Vector2Int minCell = Vector2Int.Min(cornerA, cornerB);
        Vector2Int maxCell = Vector2Int.Max(cornerA, cornerB);
        Vector2 centre = new Vector2((minCell.x + maxCell.x) * gridHalf, (minCell.y + maxCell.y) * gridHalf);
        Vector2 radius = new Vector2((maxCell.x - minCell.x) * gridHalf + gridHalf, (maxCell.y - minCell.y) * gridHalf + gridHalf);

        bool IsInside(int x, int y)
        {
            float normalisedX = (x - centre.x) / radius.x;
            float normalisedY = (y - centre.y) / radius.y;
            return normalisedX * normalisedX + normalisedY * normalisedY <= 1f;
        }

        for (int x = minCell.x; x <= maxCell.x; x++)
        {
            for (int y = minCell.y; y <= maxCell.y; y++)
            {
                if (IsInside(x, y) && (isFilled || !IsInside(x + 1, y) || !IsInside(x - 1, y) || !IsInside(x, y + 1) || !IsInside(x, y - 1)))
                {
                    cells.Add(new Vector2Int(x, y));
                }
            }
        }
    }

    /// <summary>Flood fills from start cells through every connected cell the predicate allows.</summary>
    /// <param name="includeDiagonals">True to also spread to diagonal neighbours.</param>
    /// <param name="cellMax">Most cells to visit; filling stops when exceeded.</param>
    /// <param name="filledCells">Receives the filled cells.</param>
    /// <returns>False when the fill exceeded cellMax, meaning the area is not enclosed.</returns>
    public static bool FloodFill(IEnumerable<Vector2Int> startCells, Func<Vector2Int, bool> canEnterCell, bool includeDiagonals, int cellMax, HashSet<Vector2Int> filledCells)
    {
        Vector2Int[] directions = includeDiagonals ? gridAllDirections : gridOrthogonalDirections;
        Queue<Vector2Int> openCells = new Queue<Vector2Int>();
        foreach (Vector2Int startCell in startCells)
        {
            if (canEnterCell(startCell) && filledCells.Add(startCell))
            {
                openCells.Enqueue(startCell);
            }
        }

        while (openCells.Count > 0)
        {
            if (filledCells.Count > cellMax)
            {
                return false;
            }

            Vector2Int cell = openCells.Dequeue();
            foreach (Vector2Int direction in directions)
            {
                Vector2Int neighbourCell = cell + direction;
                if (!filledCells.Contains(neighbourCell) && canEnterCell(neighbourCell))
                {
                    filledCells.Add(neighbourCell);
                    openCells.Enqueue(neighbourCell);
                }
            }
        }
        return true;
    }

    /// <summary>
    /// Finds the structure at a cell and adds its footprint: its wall cells, everything they enclose and narrow
    /// doorway gaps, never anything outside it. The cell may be a wall or any cell inside the structure.
    /// </summary>
    /// <param name="isWallCell">Whether a cell holds a wall that bounds structures.</param>
    /// <param name="searchDistance">How far to look in each direction for the structure's walls from a non-wall cell.</param>
    /// <param name="doorwayWidthMax">Openings in the walls up to this many cells wide are treated as closed doorways.</param>
    /// <param name="cellMax">Largest structure footprint searched.</param>
    /// <param name="footprintCells">Receives the footprint; left empty when the cell is not inside an enclosed structure.</param>
    public static void AddStructureFootprintCells(Vector2Int cell, Func<Vector2Int, bool> isWallCell, int searchDistance, int doorwayWidthMax, int cellMax,
        List<Vector2Int> footprintCells)
    {
        // A structure surrounds the cell, so its walls are found by looking out in every direction
        List<Vector2Int> seedWallCells = new List<Vector2Int>();
        if (isWallCell(cell))
        {
            seedWallCells.Add(cell);
        }
        else
        {
            foreach (Vector2Int direction in gridOrthogonalDirections)
            {
                if (!TryFindWall(cell, direction, isWallCell, searchDistance, out Vector2Int wallCell))
                {
                    return;
                }
                seedWallCells.Add(wallCell);
            }
        }

        // Every wall touching the found walls (diagonals included) belongs to the same structure
        HashSet<Vector2Int> structureWalls = new HashSet<Vector2Int>();
        if (!FloodFill(seedWallCells, isWallCell, true, cellMax, structureWalls))
        {
            return;
        }

        Vector2Int minCell = new Vector2Int(int.MaxValue, int.MaxValue);
        Vector2Int maxCell = new Vector2Int(int.MinValue, int.MinValue);
        foreach (Vector2Int wallCell in structureWalls)
        {
            minCell = Vector2Int.Min(minCell, wallCell);
            maxCell = Vector2Int.Max(maxCell, wallCell);
        }

        Vector2Int structureSize = maxCell - minCell + Vector2Int.one;
        if ((long)structureSize.x * structureSize.y > cellMax)
        {
            return;
        }

        // The outside is everything reachable from just beyond the structure's bounds without crossing a wall or doorway
        Vector2Int outerMin = minCell - Vector2Int.one;
        Vector2Int outerMax = maxCell + Vector2Int.one;
        bool CanEnterOutside(Vector2Int outsideCell) =>
            outsideCell.x >= outerMin.x && outsideCell.y >= outerMin.y && outsideCell.x <= outerMax.x && outsideCell.y <= outerMax.y &&
            !structureWalls.Contains(outsideCell) && !IsDoorwayCell(outsideCell, structureWalls, doorwayWidthMax);

        HashSet<Vector2Int> outsideCells = new HashSet<Vector2Int>();
        FloodFill(new[] { outerMin }, CanEnterOutside, false, int.MaxValue, outsideCells);

        int startIndex = footprintCells.Count;
        bool hasOpenInside = false;
        for (int x = minCell.x; x <= maxCell.x; x++)
        {
            for (int y = minCell.y; y <= maxCell.y; y++)
            {
                Vector2Int footprintCell = new Vector2Int(x, y);
                if (!outsideCells.Contains(footprintCell))
                {
                    footprintCells.Add(footprintCell);
                    hasOpenInside |= !structureWalls.Contains(footprintCell);
                }
            }
        }

        // A lone wall run encloses nothing, and a cell outside the structure is not part of it
        if (!hasOpenInside || !footprintCells.Contains(cell))
        {
            footprintCells.RemoveRange(startIndex, footprintCells.Count - startIndex);
        }
    }

    private static bool TryFindWall(Vector2Int fromCell, Vector2Int direction, Func<Vector2Int, bool> isWallCell, int searchDistance, out Vector2Int wallCell)
    {
        for (int stepIndex = 1; stepIndex <= searchDistance; stepIndex++)
        {
            wallCell = fromCell + direction * stepIndex;
            if (isWallCell(wallCell))
            {
                return true;
            }
        }

        wallCell = fromCell;
        return false;
    }

    // A doorway cell lies in a short horizontal or vertical run of open cells with structure walls at both ends
    private static bool IsDoorwayCell(Vector2Int cell, HashSet<Vector2Int> structureWalls, int doorwayWidthMax)
    {
        return IsInShortWallGap(cell, Vector2Int.right, structureWalls, doorwayWidthMax) || IsInShortWallGap(cell, Vector2Int.up, structureWalls, doorwayWidthMax);
    }

    private static bool IsInShortWallGap(Vector2Int cell, Vector2Int axis, HashSet<Vector2Int> structureWalls, int doorwayWidthMax)
    {
        int backwardDistance = GetWallDistance(cell, -axis, structureWalls, doorwayWidthMax);
        int forwardDistance = GetWallDistance(cell, axis, structureWalls, doorwayWidthMax);
        return backwardDistance > 0 && forwardDistance > 0 && backwardDistance + forwardDistance - 1 <= doorwayWidthMax;
    }

    // Steps to the nearest structure wall along a direction, or 0 when none is within the limit
    private static int GetWallDistance(Vector2Int cell, Vector2Int direction, HashSet<Vector2Int> structureWalls, int distanceMax)
    {
        for (int stepIndex = 1; stepIndex <= distanceMax; stepIndex++)
        {
            if (structureWalls.Contains(cell + direction * stepIndex))
            {
                return stepIndex;
            }
        }
        return 0;
    }
}
