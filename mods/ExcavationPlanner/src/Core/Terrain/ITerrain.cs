using System;

namespace ExcavationPlanner.Core.Terrain;

/// <summary>Read access to the terrain. Block 0 is air.</summary>
internal interface ITerrain
{
    /// <summary>Width and length of a chunk in blocks.</summary>
    int ChunkSize { get; }

    /// <summary>Height of the world in blocks.</summary>
    int Height { get; }

    /// <summary>False if the chunk is still unexplored.</summary>
    bool Exists(int chunkX, int chunkZ);

    /// <summary>
    /// Blocks of a chunk, ordered by x, then z, then y (x + z * ChunkSize + y * ChunkSize²).
    /// Empty if the chunk is not loaded.
    /// </summary>
    ReadOnlySpan<byte> GetChunk(int chunkX, int chunkZ);

    /// <summary>
    /// Amount of liquid in every block of a chunk, in the same order as <see cref="GetChunk"/>. 0 is none.
    /// Empty if there is no liquid data for the chunk.
    /// </summary>
    ReadOnlySpan<byte> GetLiquids(int chunkX, int chunkZ);

    /// <summary>True if the game accepts this block type for marking.</summary>
    bool IsDiggable(byte block);

    /// <summary>True if the block could be dug with a higher mining level.</summary>
    bool IsTooHard(byte block);

    /// <summary>True if the block belongs to a building, not to the ground.</summary>
    bool IsBuilding(byte block);
}
