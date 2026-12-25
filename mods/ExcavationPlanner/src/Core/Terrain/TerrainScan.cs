using System;

namespace ExcavationPlanner.Core.Terrain;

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
        var types = new BlockTypes(terrain);
        var counts = new int[256];
        var result = new Result { HighestBlock = -1 };

        foreach (ChunkPos chunk in ChunkGrid.GetChunks(box, terrain.ChunkSize))
        {
            result.TotalChunks++;
            ReadOnlySpan<byte> blocks = terrain.GetChunk(chunk.X, chunk.Z);
            if (blocks.IsEmpty)
            {
                continue;
            }

            result.LoadedChunks++;
            ReadOnlySpan<byte> liquids = countLiquids ? terrain.GetLiquids(chunk.X, chunk.Z) : default;
            BlockBox part = ChunkGrid.Clip(box, chunk, terrain);

            for (int y = part.Min.Y; y <= part.Max.Y; y++)
            {
                for (int z = part.Min.Z; z <= part.Max.Z; z++)
                {
                    int start = ChunkGrid.GetIndex(part.Min.X, y, z, chunk, terrain.ChunkSize);
                    ReadOnlySpan<byte> row = blocks.Slice(start, part.SizeX);
                    BlockSpans.Count(row, counts);

                    if (!liquids.IsEmpty)
                    {
                        result.LiquidBlocks += BlockSpans.CountLiquids(row, liquids.Slice(start, part.SizeX));
                    }
                }
            }

            result.HighestBlock = FindHighestBlock(blocks, part, chunk, terrain.ChunkSize, types, result.HighestBlock);
        }

        for (int block = 1; block < counts.Length; block++)
        {
            if (counts[block] == 0)
            {
                continue;
            }

            result.DiggableBlocks += types.IsDiggable((byte)block) ? counts[block] : 0;
            result.TooHardBlocks += types.IsTooHard((byte)block) ? counts[block] : 0;
        }

        return result;
    }

    /// <summary>Stops at the first block. The box must be inside a single chunk.</summary>
    public static bool HasDiggable(ITerrain terrain, BlockTypes types, BlockBox box)
    {
        int size = terrain.ChunkSize;
        var chunk = new ChunkPos(ChunkGrid.FloorDivide(box.Min.X, size), ChunkGrid.FloorDivide(box.Min.Z, size));
        ReadOnlySpan<byte> blocks = terrain.GetChunk(chunk.X, chunk.Z);
        if (blocks.IsEmpty)
        {
            return false;
        }

        BlockBox part = ChunkGrid.Clip(box, chunk, terrain);
        for (int y = part.Min.Y; y <= part.Max.Y; y++)
        {
            for (int z = part.Min.Z; z <= part.Max.Z; z++)
            {
                foreach (byte block in blocks.Slice(ChunkGrid.GetIndex(part.Min.X, y, z, chunk, size), part.SizeX))
                {
                    if (types.IsDiggable(block))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    /// <summary>Searches from the top, and only above the highest block that is already known.</summary>
    private static int FindHighestBlock(
        ReadOnlySpan<byte> blocks, BlockBox part, ChunkPos chunk, int chunkSize, BlockTypes types, int known)
    {
        for (int y = part.Max.Y; y >= part.Min.Y && y > known; y--)
        {
            for (int z = part.Min.Z; z <= part.Max.Z; z++)
            {
                ReadOnlySpan<byte> row = blocks.Slice(ChunkGrid.GetIndex(part.Min.X, y, z, chunk, chunkSize), part.SizeX);
                if (BlockSpans.IsEmpty(row))
                {
                    continue;
                }

                foreach (byte block in row)
                {
                    if (block != 0 && !types.IsBuilding(block))
                    {
                        return y;
                    }
                }
            }
        }

        return known;
    }
}
