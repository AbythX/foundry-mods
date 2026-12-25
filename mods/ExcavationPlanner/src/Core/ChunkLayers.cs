using System;
using System.Runtime.InteropServices;

namespace ExcavationPlanner.Core
{
    /// <summary>
    /// Block counts of a chunk per layer. Another baseline height then does not need another scan of the terrain.
    /// </summary>
    internal sealed class ChunkLayers
    {
        private readonly int[] diggable;
        private readonly int[] tooHard;
        private readonly int[] liquid;

        private ChunkLayers(int height)
        {
            diggable = new int[height];
            tooHard = new int[height];
            liquid = new int[height];
        }

        /// <summary>Highest layer with something to dig, or -1 if there is none.</summary>
        public int HighestDiggableY { get; private set; } = -1;

        public int CountDiggableAbove(int y) => CountAbove(diggable, y);

        public int CountTooHardAbove(int y) => CountAbove(tooHard, y);

        /// <summary>Blocks with any amount of liquid. 0 if they were not counted.</summary>
        public int CountLiquidAbove(int y) => CountAbove(liquid, y);

        /// <summary>Returns null if the chunk is not loaded.</summary>
        public static ChunkLayers Scan(ITerrain terrain, ChunkPos chunk, bool countLiquids = false)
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
                ReadOnlySpan<byte> layer = blocks.Slice(y * layerSize, layerSize);
                if (IsEmpty(layer))
                {
                    continue; // Most layers are above the ground. This is much faster than counting them.
                }
                Array.Clear(blockCounts, 0, blockCounts.Length);
                foreach (byte block in layer)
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
            ReadOnlySpan<byte> liquids = countLiquids ? terrain.GetLiquids(chunk.X, chunk.Z) : default;
            for (int i = 0; i < liquids.Length; i++)
            {
                if (liquids[i] > 0 && blocks[i] == 0)
                {
                    layers.liquid[i / layerSize]++;
                }
            }
            return layers;
        }

        private static bool IsEmpty(ReadOnlySpan<byte> layer)
        {
            foreach (ulong eightBlocks in MemoryMarshal.Cast<byte, ulong>(layer))
            {
                if (eightBlocks != 0)
                {
                    return false;
                }
            }
            return true;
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
