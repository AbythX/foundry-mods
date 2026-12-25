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

        public bool Equals(ChunkPos other) => X == other.X && Z == other.Z;
        public override bool Equals(object obj) => obj is ChunkPos other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(X, Z);
        public override string ToString() => $"({X}, {Z})";
    }

    /// <summary>The selected chunks. They do not have to be connected.</summary>
    internal sealed class ChunkSelection
    {
        /// <summary>The game stores 256 KB per marked chunk, in memory and in the savegame.</summary>
        public const int MaxChunks = 256;

        private readonly HashSet<ChunkPos> chunks = new HashSet<ChunkPos>();

        public int Count => chunks.Count;

        /// <summary>Row by row, so that neighbors are marked one after another.</summary>
        public IEnumerable<ChunkPos> Chunks => chunks.OrderBy(chunk => chunk.Z).ThenBy(chunk => chunk.X);

        public bool Contains(ChunkPos chunk) => chunks.Contains(chunk);

        /// <summary>Adds the rectangle between two corners. Changes nothing and returns false if that is too much.</summary>
        public bool TryAdd(ChunkPos from, ChunkPos to)
        {
            // Limits the work for huge rectangles.
            var added = Rectangle(from, to).Where(chunk => !chunks.Contains(chunk)).Take(MaxChunks + 1).ToList();
            if (chunks.Count + added.Count > MaxChunks)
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
