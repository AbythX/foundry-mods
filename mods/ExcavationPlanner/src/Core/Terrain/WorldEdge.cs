using System.Collections.Generic;
using System.Linq;

namespace ExcavationPlanner.Core.Terrain;

/// <summary>
/// Finds chunks next to unexplored terrain. Changing blocks or liquids there crashes the game: it simulates the liquids
/// around every change, also in the chunks next to it, without checking that they exist (game version 0.6.0.29665).
/// </summary>
internal static class WorldEdge
{
    /// <summary>True if the chunk or one of the eight around it does not exist yet.</summary>
    public static bool IsAtEdge(ITerrain terrain, ChunkPos chunk)
    {
        for (int z = chunk.Z - 1; z <= chunk.Z + 1; z++)
        {
            for (int x = chunk.X - 1; x <= chunk.X + 1; x++)
            {
                if (!terrain.Exists(x, z))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// The chunks that the box touches, without those at the edge. Blocks right next to these chunks are safe to change
    /// too, because the game only looks two blocks further.
    /// </summary>
    public static List<ChunkPos> GetInnerChunks(ITerrain terrain, BlockBox box) =>
        ChunkGrid.GetChunks(box, terrain.ChunkSize).Where(chunk => !IsAtEdge(terrain, chunk)).ToList();
}
