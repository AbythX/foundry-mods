using System;
using System.Collections.Generic;

namespace ExcavationPlanner.Core.Terrain;

/// <summary>Splits a pit into sections that are small enough to be deleted one at a time.</summary>
internal static class PitSections
{
    public const int Height = 8;

    /// <summary>
    /// Chunk by chunk, from top to bottom. Sections without anything to dig are left out.
    /// The terrain is only read when the next section is requested.
    /// </summary>
    public static IEnumerable<BlockBox> Split(ITerrain terrain, BlockBox box)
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
            }
        }
    }
}
