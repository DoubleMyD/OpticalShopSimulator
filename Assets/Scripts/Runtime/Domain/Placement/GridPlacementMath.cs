using System;
using System.Collections.Generic;

namespace OpticalShop.Domain.Placement
{
    public readonly struct GridCoord : IEquatable<GridCoord>
    {
        public int X { get; }
        public int Z { get; }

        public GridCoord(int x, int z)
        {
            X = x;
            Z = z;
        }

        public bool Equals(GridCoord other) => X == other.X && Z == other.Z;
        public override bool Equals(object obj) => obj is GridCoord other && Equals(other);
        public override int GetHashCode() => unchecked((X * 397) ^ Z);
        public override string ToString() => $"({X}, {Z})";

        public static bool operator ==(GridCoord left, GridCoord right) => left.Equals(right);
        public static bool operator !=(GridCoord left, GridCoord right) => !left.Equals(right);
    }

    public readonly struct GridFootprint : IEquatable<GridFootprint>
    {
        public static readonly GridFootprint ShelfUnit = new GridFootprint(2, 1);
        public static readonly GridFootprint DecorativeSingleCell = new GridFootprint(1, 1);
        public static readonly GridFootprint DecorativeTwoCell = new GridFootprint(2, 1);

        public int WidthCells { get; }
        public int DepthCells { get; }

        public GridFootprint(int widthCells, int depthCells)
        {
            WidthCells = Math.Max(1, widthCells);
            DepthCells = Math.Max(1, depthCells);
        }

        public GridFootprint GetRotated(int yawDegrees)
        {
            int normalized = GridPlacementMath.NormalizeYaw90(yawDegrees);
            if (normalized == 90 || normalized == 270)
            {
                return new GridFootprint(DepthCells, WidthCells);
            }

            return this;
        }

        public (float sizeX, float sizeZ) GetWorldSize(int yawDegrees, float cellSize = GridPlacementMath.GridCellSize)
        {
            if (cellSize <= 0f)
                throw new ArgumentOutOfRangeException(nameof(cellSize), "Grid cell size must be positive.");

            GridFootprint rotated = GetRotated(yawDegrees);
            return (rotated.WidthCells * cellSize, rotated.DepthCells * cellSize);
        }

        public bool Equals(GridFootprint other) => WidthCells == other.WidthCells && DepthCells == other.DepthCells;
        public override bool Equals(object obj) => obj is GridFootprint other && Equals(other);
        public override int GetHashCode() => unchecked((WidthCells * 397) ^ DepthCells);
    }

    public readonly struct GridAabb2D : IEquatable<GridAabb2D>
    {
        public float MinX { get; }
        public float MaxX { get; }
        public float MinZ { get; }
        public float MaxZ { get; }

        public GridAabb2D(float minX, float maxX, float minZ, float maxZ)
        {
            MinX = Math.Min(minX, maxX);
            MaxX = Math.Max(minX, maxX);
            MinZ = Math.Min(minZ, maxZ);
            MaxZ = Math.Max(minZ, maxZ);
        }

        public static GridAabb2D FromCenterAndSize(float centerX, float centerZ, float sizeX, float sizeZ)
        {
            float halfX = Math.Abs(sizeX) * 0.5f;
            float halfZ = Math.Abs(sizeZ) * 0.5f;
            return new GridAabb2D(centerX - halfX, centerX + halfX, centerZ - halfZ, centerZ + halfZ);
        }

        public static GridAabb2D FromGridPlacement(
            float snappedX,
            float snappedZ,
            GridFootprint footprint,
            int yawDegrees,
            float cellSize = GridPlacementMath.GridCellSize)
        {
            var (sizeX, sizeZ) = footprint.GetWorldSize(yawDegrees, cellSize);
            return FromCenterAndSize(snappedX, snappedZ, sizeX, sizeZ);
        }

        public bool ContainsPoint(float x, float z, float padding = 0f)
        {
            return x >= MinX - padding
                && x <= MaxX + padding
                && z >= MinZ - padding
                && z <= MaxZ + padding;
        }

        public bool Overlaps(GridAabb2D other, float epsilon = 0.001f)
        {
            return MinX < other.MaxX - epsilon
                && MaxX > other.MinX + epsilon
                && MinZ < other.MaxZ - epsilon
                && MaxZ > other.MinZ + epsilon;
        }

        public bool Equals(GridAabb2D other)
        {
            return MinX.Equals(other.MinX)
                && MaxX.Equals(other.MaxX)
                && MinZ.Equals(other.MinZ)
                && MaxZ.Equals(other.MaxZ);
        }

        public override bool Equals(object obj) => obj is GridAabb2D other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = MinX.GetHashCode();
                hash = (hash * 397) ^ MaxX.GetHashCode();
                hash = (hash * 397) ^ MinZ.GetHashCode();
                hash = (hash * 397) ^ MaxZ.GetHashCode();
                return hash;
            }
        }
    }

    /// <summary>
    /// Pure C# grid-snapping, 90-degree yaw normalization, and 2D AABB overlap math
    /// aligned with Master GDD §20.8 (0.5m cells, 90° steps, 1.0m clear corridor).
    /// </summary>
    public static class GridPlacementMath
    {
        public const float GridCellSize = 0.5f;
        public const int RotationStepDegrees = 90;
        public const float CustomerAgentRadiusMeters = 0.3f;
        public const float MinClearCorridorMeters = 1.0f;

        public static int WorldToGridCell(float worldCoord, float gridSize = GridCellSize)
        {
            if (gridSize <= 0f)
                throw new ArgumentOutOfRangeException(nameof(gridSize), "Grid size must be positive.");

            return (int)Math.Round(worldCoord / gridSize, MidpointRounding.AwayFromZero);
        }

        public static float SnapCoordinate(float worldCoord, float gridSize = GridCellSize)
        {
            return WorldToGridCell(worldCoord, gridSize) * gridSize;
        }

        public static (float snappedX, float snappedZ, int gridX, int gridZ) SnapFloorPosition(
            float worldX,
            float worldZ,
            float gridSize = GridCellSize)
        {
            int gridX = WorldToGridCell(worldX, gridSize);
            int gridZ = WorldToGridCell(worldZ, gridSize);
            return (gridX * gridSize, gridZ * gridSize, gridX, gridZ);
        }

        public static float SnapWallHeight(float worldY, float gridSize = GridCellSize)
        {
            return SnapCoordinate(worldY, gridSize);
        }

        public static int NormalizeYaw90(float yawDegrees)
        {
            int steps = (int)Math.Round(yawDegrees / RotationStepDegrees, MidpointRounding.AwayFromZero);
            int normalized = ((steps % 4) + 4) % 4;
            return normalized * RotationStepDegrees;
        }

        public static int RotateYaw90(int currentYawDegrees, int quarterTurns = 1)
        {
            return NormalizeYaw90(currentYawDegrees + (quarterTurns * RotationStepDegrees));
        }

        public static bool OverlapsAny(GridAabb2D candidate, IEnumerable<GridAabb2D> existing, float epsilon = 0.001f)
        {
            if (existing == null)
                return false;

            foreach (var other in existing)
            {
                if (candidate.Overlaps(other, epsilon))
                    return true;
            }

            return false;
        }
    }
}
