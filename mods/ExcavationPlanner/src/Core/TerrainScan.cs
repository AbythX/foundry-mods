using System;

namespace ExcavationPlanner.Core
{
    /// <summary>Counts blocks in loaded terrain.</summary>
    internal static class TerrainScan
    {
        public struct Result
        {
            /// <summary>Blocks the game would accept for marking.</summary>
            public int DiggableBlocks;

            /// <summary>Blocks that need a higher mining level.</summary>
            public int TooHardBlocks;

            /// <summary>Highest block that is not part of a building, or -1 if there is none.</summary>
            public int HighestBlock;

            /// <summary>Blocks with any amount of liquid. Only counted on request.</summary>
            public int LiquidBlocks;

            public int LoadedChunks;
            public int TotalChunks;
        }

        public static Result Scan(ITerrain terrain, BlockBox box, bool countLiquids = false)
        {
            // Asks for each block type once, on first sight, because the lookup is slow for a whole pit.
            var isChecked = new bool[256];
            var isDiggable = new bool[256];
            var isTooHard = new bool[256];
            var isBuilding = new bool[256];

            var result = new Result { HighestBlock = -1 };
            int size = terrain.ChunkSize;
            int minY = Math.Max(box.Min.Y, 0);
            int maxY = Math.Min(box.Max.Y, terrain.Height - 1);
            int toChunkX = FloorDivide(box.Max.X, size);
            int toChunkZ = FloorDivide(box.Max.Z, size);

            for (int chunkZ = FloorDivide(box.Min.Z, size); chunkZ <= toChunkZ; chunkZ++)
            {
                for (int chunkX = FloorDivide(box.Min.X, size); chunkX <= toChunkX; chunkX++)
                {
                    result.TotalChunks++;
                    ReadOnlySpan<byte> blocks = terrain.GetChunk(chunkX, chunkZ);
                    if (blocks.IsEmpty)
                    {
                        continue;
                    }
                    result.LoadedChunks++;
                    ReadOnlySpan<byte> liquids = countLiquids ? terrain.GetLiquids(chunkX, chunkZ) : default;

                    // Relative to the chunk.
                    int fromX = Math.Max(box.Min.X - chunkX * size, 0);
                    int toX = Math.Min(box.Max.X - chunkX * size, size - 1);
                    int fromZ = Math.Max(box.Min.Z - chunkZ * size, 0);
                    int toZ = Math.Min(box.Max.Z - chunkZ * size, size - 1);

                    for (int y = minY; y <= maxY; y++)
                    {
                        for (int z = fromZ; z <= toZ; z++)
                        {
                            int row = z * size + y * size * size;
                            for (int x = fromX; x <= toX; x++)
                            {
                                byte block = blocks[row + x];
                                if (block == 0)
                                {
                                    if (!liquids.IsEmpty && liquids[row + x] > 0)
                                    {
                                        result.LiquidBlocks++;
                                    }
                                    continue;
                                }
                                if (!isChecked[block])
                                {
                                    isChecked[block] = true;
                                    isDiggable[block] = terrain.IsDiggable(block);
                                    isTooHard[block] = terrain.IsTooHard(block);
                                    isBuilding[block] = terrain.IsBuilding(block);
                                }
                                if (isDiggable[block])
                                {
                                    result.DiggableBlocks++;
                                }
                                if (isTooHard[block])
                                {
                                    result.TooHardBlocks++;
                                }
                                if (y > result.HighestBlock && !isBuilding[block])
                                {
                                    result.HighestBlock = y;
                                }
                            }
                        }
                    }
                }
            }
            return result;
        }

        /// <summary>Rounds down, also for negative coordinates.</summary>
        internal static int FloorDivide(int value, int divisor) =>
            value >= 0 ? value / divisor : (value + 1) / divisor - 1;
    }
}
