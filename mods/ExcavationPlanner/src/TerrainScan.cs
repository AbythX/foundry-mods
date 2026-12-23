using UnityEngine;

namespace DepositDigger
{
    /// <summary>Fast read access to loaded terrain.</summary>
    internal static unsafe class TerrainScan
    {
        public struct Result
        {
            /// <summary>Blocks the game would accept for marking.</summary>
            public int DiggableBlocks;

            /// <summary>Highest solid block, or -1 if there is none.</summary>
            public int HighestBlock;

            public int LoadedChunks;
            public int TotalChunks;
        }

        private delegate void CellVisitor(int x, int y, int z, byte block);

        /// <summary>Scans the box. Both corners are inclusive.</summary>
        public static Result Scan(Vector3Int min, Vector3Int max)
        {
            // Validates each block type once, on first sight. The game's lookup fails for unused type numbers.
            var isChecked = new bool[256];
            var isDiggable = new bool[256];

            var result = new Result { HighestBlock = -1 };
            Visit(min, max, ref result, (x, y, z, block) =>
            {
                if (!isChecked[block])
                {
                    isChecked[block] = true;
                    // Same rules as the game: no ore, buildings, or blocks above the mining level.
                    isDiggable[block] = DigTaggingSystem.ValidateBlockForMarkAsDig(
                        block, DigTaggingSystem.DigToolMode.InternalValidation, suppressErrorMessages: true);
                }
                if (isDiggable[block])
                {
                    result.DiggableBlocks++;
                }
                if (block != 0 && y > result.HighestBlock)
                {
                    result.HighestBlock = y;
                }
            });
            return result;
        }

        private static void Visit(Vector3Int min, Vector3Int max, ref Result chunks, CellVisitor visitor)
        {
            const int size = Chunk.CHUNKSIZE_XZ;
            int minY = Mathf.Max(min.y, 0);
            int maxY = Mathf.Min(max.y, Chunk.CHUNKSIZE_Y - 1);
            ChunkManager.getChunkCoordsFromWorldCoords(min.x, min.z, out int fromChunkX, out int fromChunkZ);
            ChunkManager.getChunkCoordsFromWorldCoords(max.x, max.z, out int toChunkX, out int toChunkZ);

            for (int chunkZ = fromChunkZ; chunkZ <= toChunkZ; chunkZ++)
            {
                for (int chunkX = fromChunkX; chunkX <= toChunkX; chunkX++)
                {
                    chunks.TotalChunks++;
                    byte* terrain = ChunkManager.chunkManager_getTerrainPtr(ChunkManager.calculateChunkIdx(chunkX, chunkZ));
                    if (terrain == null)
                    {
                        continue;
                    }
                    chunks.LoadedChunks++;

                    int originX = chunkX * size;
                    int originZ = chunkZ * size;
                    int fromX = Mathf.Max(min.x, originX);
                    int toX = Mathf.Min(max.x, originX + size - 1);
                    int fromZ = Mathf.Max(min.z, originZ);
                    int toZ = Mathf.Min(max.z, originZ + size - 1);

                    for (int y = minY; y <= maxY; y++)
                    {
                        for (int z = fromZ; z <= toZ; z++)
                        {
                            for (int x = fromX; x <= toX; x++)
                            {
                                visitor(x, y, z, terrain[(x - originX) + (z - originZ) * size + y * size * size]);
                            }
                        }
                    }
                }
            }
        }
    }
}
