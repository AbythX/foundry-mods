using System;
using System.Collections.Generic;
using System.Linq;

using ExcavationPlanner.Core.Terrain;

namespace ExcavationPlanner.Core.Areas;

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

    private readonly HashSet<ChunkPos> _chunks = new HashSet<ChunkPos>();

    /// <summary>Null after a change, until somebody asks for it.</summary>
    private List<ChunkPos> _sorted;

    public int Count => _chunks.Count;

    /// <summary>Row by row, so that neighbors are marked one after another.</summary>
    public IReadOnlyList<ChunkPos> Chunks =>
        _sorted ??= _chunks.OrderBy(chunk => chunk.Z).ThenBy(chunk => chunk.X).ToList();

    public bool Contains(ChunkPos chunk) => _chunks.Contains(chunk);

    /// <summary>
    /// Adds the rectangle between two corners. Changes nothing and returns false if there would be more chunks than
    /// the limit.
    /// </summary>
    public bool TryAdd(ChunkPos from, ChunkPos to, int limit)
    {
        // Limits the work for huge rectangles.
        var added = Rectangle(from, to).Where(chunk => !_chunks.Contains(chunk)).Take(limit + 1).ToList();
        if (added.Count > 0 && _chunks.Count + added.Count > limit)
        {
            return false;
        }

        _chunks.UnionWith(added);
        _sorted = null;
        return true;
    }

    public void Remove(ChunkPos from, ChunkPos to)
    {
        int minX = Math.Min(from.X, to.X), maxX = Math.Max(from.X, to.X);
        int minZ = Math.Min(from.Z, to.Z), maxZ = Math.Max(from.Z, to.Z);
        _chunks.RemoveWhere(chunk => chunk.X >= minX && chunk.X <= maxX && chunk.Z >= minZ && chunk.Z <= maxZ);
        _sorted = null;
    }

    public void Clear()
    {
        _chunks.Clear();
        _sorted = null;
    }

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
