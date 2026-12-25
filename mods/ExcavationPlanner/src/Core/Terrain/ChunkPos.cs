using System;

namespace ExcavationPlanner.Core.Terrain;

/// <summary>Chunk coordinates. One chunk covers the full height of the world.</summary>
internal readonly struct ChunkPos : IEquatable<ChunkPos>
{
    public readonly int X;
    public readonly int Z;

    public ChunkPos(int x, int z)
    {
        X = x;
        Z = z;
    }

    /// <summary>The part of the chunk between two heights, both inclusive.</summary>
    public BlockBox GetBox(ITerrain terrain, int minY, int maxY)
    {
        int size = terrain.ChunkSize;
        return BlockBox.FromSize(new BlockPos(X * size, minY, Z * size), size, maxY - minY + 1, size);
    }

    public bool Equals(ChunkPos other) => X == other.X && Z == other.Z;
    public override bool Equals(object obj) => obj is ChunkPos other && Equals(other);
    public override int GetHashCode() => (X * 73856093) ^ (Z * 19349663);
    public override string ToString() => $"({X}, {Z})";
}
