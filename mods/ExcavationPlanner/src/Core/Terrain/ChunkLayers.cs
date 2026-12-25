using System;

namespace ExcavationPlanner.Core.Terrain;

/// <summary>
/// Block counts of a chunk per layer. Another baseline height then does not need another scan of the terrain.
/// </summary>
internal sealed class ChunkLayers
{
    /// <summary>Each entry is the sum of its layer and all layers above it.</summary>
    private readonly int[] _diggable;
    private readonly int[] _tooHard;
    private readonly int[] _liquid;

    private ChunkLayers(int height)
    {
        _diggable = new int[height];
        _tooHard = new int[height];
        _liquid = new int[height];
    }

    /// <summary>Highest layer with something to dig, or -1 if there is none.</summary>
    public int HighestDiggableY { get; private set; } = -1;

    public int CountDiggableAbove(int y) => GetSum(_diggable, y + 1);

    public int CountTooHardAbove(int y) => GetSum(_tooHard, y + 1);

    /// <summary>Blocks with any amount of liquid. 0 if they were not counted.</summary>
    public int CountLiquidAbove(int y) => GetSum(_liquid, y + 1);

    /// <summary>Returns null if the chunk is not loaded.</summary>
    public static ChunkLayers Scan(ITerrain terrain, BlockTypes types, ChunkPos chunk, bool countLiquids = false)
    {
        ReadOnlySpan<byte> blocks = terrain.GetChunk(chunk.X, chunk.Z);
        if (blocks.IsEmpty)
        {
            return null;
        }

        var layers = new ChunkLayers(terrain.Height);
        layers.CountBlocks(blocks, types, terrain.ChunkSize * terrain.ChunkSize);

        ReadOnlySpan<byte> liquids = countLiquids ? terrain.GetLiquids(chunk.X, chunk.Z) : default;
        if (!liquids.IsEmpty)
        {
            layers.CountLiquids(blocks, liquids, terrain.ChunkSize * terrain.ChunkSize);
        }

        SumFromTheTop(layers._diggable);
        SumFromTheTop(layers._tooHard);
        SumFromTheTop(layers._liquid);
        return layers;
    }

    private void CountBlocks(ReadOnlySpan<byte> blocks, BlockTypes types, int layerSize)
    {
        var counts = new int[256];
        for (int y = 0; y < _diggable.Length; y++)
        {
            ReadOnlySpan<byte> layer = blocks.Slice(y * layerSize, layerSize);
            if (BlockSpans.IsEmpty(layer))
            {
                continue; // Most layers are above the ground. This is much faster than counting them.
            }

            Array.Clear(counts, 0, counts.Length);
            BlockSpans.Count(layer, counts);

            int remaining = layerSize - counts[0];
            for (int block = 1; remaining > 0; block++)
            {
                int count = counts[block];
                if (count == 0)
                {
                    continue;
                }

                remaining -= count;
                if (types.IsDiggable((byte)block))
                {
                    _diggable[y] += count;
                    HighestDiggableY = y;
                }
                else if (types.IsTooHard((byte)block))
                {
                    _tooHard[y] += count;
                }
            }
        }
    }

    private void CountLiquids(ReadOnlySpan<byte> blocks, ReadOnlySpan<byte> liquids, int layerSize)
    {
        for (int y = 0; y < _liquid.Length; y++)
        {
            int start = y * layerSize;
            _liquid[y] = BlockSpans.CountLiquids(blocks.Slice(start, layerSize), liquids.Slice(start, layerSize));
        }
    }

    private static void SumFromTheTop(int[] counts)
    {
        for (int y = counts.Length - 2; y >= 0; y--)
        {
            counts[y] += counts[y + 1];
        }
    }

    private static int GetSum(int[] sums, int fromY) => fromY < sums.Length ? sums[Math.Max(fromY, 0)] : 0;
}
