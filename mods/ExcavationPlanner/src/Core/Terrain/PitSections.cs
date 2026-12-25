using System;
using System.Collections.Generic;

using ExcavationPlanner.Core.Shared;

namespace ExcavationPlanner.Core.Terrain;

/// <summary>Splits a pit into sections that are small enough to be deleted one at a time.</summary>
internal static class PitSections
{
    public const int Height = 8;

    /// <summary>
    /// Chunk by chunk, from top to bottom. Sections without anything to dig are left out.
    /// The terrain is only read when the next section is requested.
    /// </summary>
    /// <param name="progress">Advances after every section, also after those that are left out, see <see cref="Count"/>.</param>
    public static IEnumerable<BlockBox> Split(ITerrain terrain, BlockBox box, WorkProgress progress = null)
    {
        foreach (ChunkPos chunk in ChunkGrid.GetChunks(box, terrain.ChunkSize))
        {
            // Not for the whole box, because deleting a large one takes minutes.
            var types = new BlockTypes(terrain);
            BlockBox part = ChunkGrid.Clip(box, chunk, terrain);
            for (int topY = part.Max.Y; topY >= part.Min.Y; topY -= Height)
            {
                var section = new BlockBox(
                    new BlockPos(part.Min.X, Math.Max(part.Min.Y, topY - Height + 1), part.Min.Z),
                    new BlockPos(part.Max.X, topY, part.Max.Z));
                if (TerrainScan.HasDiggable(terrain, types, section))
                {
                    yield return section;
                }

                progress?.Advance();
            }
        }
    }

    /// <summary>The number of sections, also those without anything to dig. Does not read the terrain.</summary>
    public static int Count(ITerrain terrain, BlockBox box)
    {
        int sections = 0;
        foreach (ChunkPos chunk in ChunkGrid.GetChunks(box, terrain.ChunkSize))
        {
            int layers = ChunkGrid.Clip(box, chunk, terrain).SizeY;
            sections += Math.Max(0, (layers + Height - 1) / Height);
        }

        return sections;
    }
}
