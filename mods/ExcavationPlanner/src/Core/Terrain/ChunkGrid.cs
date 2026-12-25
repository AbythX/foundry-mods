using System;
using System.Collections.Generic;

namespace ExcavationPlanner.Core.Terrain;

/// <summary>Converts between blocks and chunks.</summary>
internal static class ChunkGrid
{
    /// <summary>Rounds down, also for negative coordinates.</summary>
    public static int FloorDivide(int value, int divisor) =>
        value >= 0 ? value / divisor : ((value + 1) / divisor) - 1;

    /// <summary>All chunks that the box touches, row by row.</summary>
    public static IEnumerable<ChunkPos> GetChunks(BlockBox box, int chunkSize)
    {
        int toX = FloorDivide(box.Max.X, chunkSize);
        int toZ = FloorDivide(box.Max.Z, chunkSize);
        for (int z = FloorDivide(box.Min.Z, chunkSize); z <= toZ; z++)
        {
            for (int x = FloorDivide(box.Min.X, chunkSize); x <= toX; x++)
            {
                yield return new ChunkPos(x, z);
            }
        }
    }

    /// <summary>The chunk of the block, and the ones next to it if the block is at their border.</summary>
    public static IEnumerable<ChunkPos> GetChunksAround(BlockPos pos, int chunkSize) => GetChunks(
        new BlockBox(new BlockPos(pos.X - 1, pos.Y, pos.Z - 1), new BlockPos(pos.X + 1, pos.Y, pos.Z + 1)), chunkSize);

    /// <summary>The part of the box inside the chunk and the world. Empty if they do not touch.</summary>
    public static BlockBox Clip(BlockBox box, ChunkPos chunk, ITerrain terrain)
    {
        int size = terrain.ChunkSize;
        int originX = chunk.X * size;
        int originZ = chunk.Z * size;
        return new BlockBox(
            new BlockPos(Math.Max(box.Min.X, originX), Math.Max(box.Min.Y, 0), Math.Max(box.Min.Z, originZ)),
            new BlockPos(
                Math.Min(box.Max.X, originX + size - 1),
                Math.Min(box.Max.Y, terrain.Height - 1),
                Math.Min(box.Max.Z, originZ + size - 1)));
    }

    /// <summary>Index of a block of the chunk, see <see cref="ITerrain.GetChunk"/>.</summary>
    public static int GetIndex(int x, int y, int z, ChunkPos chunk, int chunkSize) =>
        x - (chunk.X * chunkSize) + ((z - (chunk.Z * chunkSize)) * chunkSize) + (y * chunkSize * chunkSize);
}
