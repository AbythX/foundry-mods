using System;

namespace ExcavationPlanner.Core
{
    /// <summary>
    /// Block counts of a chunk per layer. Another baseline height then does not need another scan of the terrain.
    /// </summary>
    internal sealed class ChunkLayers
    {
        private readonly int[] diggable;
        private readonly int[] tooHard;

        private ChunkLayers(int height)
        {
            diggable = new int[height];
            tooHard = new int[height];
        }

        /// <summary>Highest layer with something to dig, or -1 if there is none.</summary>
        public int HighestDiggableY { get; private set; } = -1;

        public int CountDiggableAbove(int y) => CountAbove(diggable, y);

        public int CountTooHardAbove(int y) => CountAbove(tooHard, y);

        /// <summary>Returns null if the chunk is not loaded.</summary>
        public static ChunkLayers Scan(ITerrain terrain, ChunkPos chunk)
        {
            ReadOnlySpan<byte> blocks = terrain.GetChunk(chunk.X, chunk.Z);
            if (blocks.IsEmpty)
            {
                return null;
            }
            var layers = new ChunkLayers(terrain.Height);
            int layerSize = terrain.ChunkSize * terrain.ChunkSize;
            var blockCounts = new int[256];
            for (int y = 0; y < terrain.Height; y++)
            {
                Array.Clear(blockCounts, 0, blockCounts.Length);
                foreach (byte block in blocks.Slice(y * layerSize, layerSize))
                {
                    blockCounts[block]++;
                }
                // Block 0 is air. Only asks for types that exist, because the game fails for unused ones.
                for (int block = 1; block < blockCounts.Length; block++)
                {
                    if (blockCounts[block] == 0)
                    {
                        continue;
                    }
                    if (terrain.IsDiggable((byte)block))
                    {
                        layers.diggable[y] += blockCounts[block];
                        layers.HighestDiggableY = y;
                    }
                    else if (terrain.IsTooHard((byte)block))
                    {
                        layers.tooHard[y] += blockCounts[block];
                    }
                }
            }
            return layers;
        }

        private static int CountAbove(int[] counts, int y)
        {
            int sum = 0;
            for (int layer = Math.Max(y + 1, 0); layer < counts.Length; layer++)
            {
                sum += counts[layer];
            }
            return sum;
        }
    }
}
