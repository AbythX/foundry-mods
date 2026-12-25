using System;
using System.Collections.Generic;
using System.Linq;

namespace ExcavationPlanner.Core
{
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
        public override int GetHashCode() => HashCode.Combine(X, Z);
        public override string ToString() => $"({X}, {Z})";
    }

    /// <summary>The selected chunks. They do not have to be connected.</summary>
    internal sealed class ChunkSelection
    {
        /// <summary>
        /// Range of the limit the player can set. The game stores 256 KB per marked chunk, in memory and, before any
        /// compression, in the savegame. That is 1 GB for the highest limit.
        /// </summary>
        public const int LowestLimit = 16;
        public const int DefaultLimit = 256;
        public const int HighestLimit = 4096;

        private readonly HashSet<ChunkPos> chunks = new HashSet<ChunkPos>();

        public int Count => chunks.Count;

        /// <summary>Row by row, so that neighbors are marked one after another.</summary>
        public IEnumerable<ChunkPos> Chunks => chunks.OrderBy(chunk => chunk.Z).ThenBy(chunk => chunk.X);

        public bool Contains(ChunkPos chunk) => chunks.Contains(chunk);

        /// <summary>
        /// Adds the rectangle between two corners. Changes nothing and returns false if there would be more chunks than
        /// the limit.
        /// </summary>
        public bool TryAdd(ChunkPos from, ChunkPos to, int limit)
        {
            // Limits the work for huge rectangles.
            var added = Rectangle(from, to).Where(chunk => !chunks.Contains(chunk)).Take(limit + 1).ToList();
            if (added.Count > 0 && chunks.Count + added.Count > limit)
            {
                return false;
            }
            chunks.UnionWith(added);
            return true;
        }

        public void Remove(ChunkPos from, ChunkPos to)
        {
            int minX = Math.Min(from.X, to.X), maxX = Math.Max(from.X, to.X);
            int minZ = Math.Min(from.Z, to.Z), maxZ = Math.Max(from.Z, to.Z);
            chunks.RemoveWhere(chunk => chunk.X >= minX && chunk.X <= maxX && chunk.Z >= minZ && chunk.Z <= maxZ);
        }

        public void Clear() => chunks.Clear();

        private static IEnumerable<ChunkPos> Rectangle(ChunkPos from, ChunkPos to)
        {
            for (int z = Math.Min(from.Z, to.Z); z <= Math.Max(from.Z, to.Z); z++)
            {
                for (int x = Math.Min(from.X, to.X); x <= Math.Max(from.X, to.X); x++)
                {
                    yield return new ChunkPos(x, z);
                }
            }
        }
    }
}
