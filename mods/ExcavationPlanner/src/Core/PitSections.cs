using System;
using System.Collections.Generic;

namespace ExcavationPlanner.Core
{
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
            int size = terrain.ChunkSize;
            for (int chunkZ = TerrainScan.FloorDivide(box.Min.Z, size); chunkZ <= TerrainScan.FloorDivide(box.Max.Z, size); chunkZ++)
            {
                for (int chunkX = TerrainScan.FloorDivide(box.Min.X, size); chunkX <= TerrainScan.FloorDivide(box.Max.X, size); chunkX++)
                {
                    for (int topY = box.Max.Y; topY >= box.Min.Y; topY -= Height)
                    {
                        var section = new BlockBox(
                            new BlockPos(
                                Math.Max(box.Min.X, chunkX * size),
                                Math.Max(box.Min.Y, topY - Height + 1),
                                Math.Max(box.Min.Z, chunkZ * size)),
                            new BlockPos(
                                Math.Min(box.Max.X, chunkX * size + size - 1),
                                topY,
                                Math.Min(box.Max.Z, chunkZ * size + size - 1)));
                        if (TerrainScan.Scan(terrain, section).DiggableBlocks > 0)
                        {
                            yield return section;
                        }
                    }
                }
            }
        }
    }
}
