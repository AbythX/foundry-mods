using System.Collections.Generic;
using System.Linq;

using HarmonyLib;

using UnityEngine;

namespace TrackBorer.Game.World;

/// <summary>Creates unexplored terrain in front of the train. The game itself only does that around players.</summary>
internal static unsafe class TerrainLoader
{
    internal const string SingletonField = "singleton";
    internal const string PushedChunksField = "hs_sessionOnly_chunkIdsPushedForGeneration";

    private const float SecondsBetweenReloads = 1;

    private static float s_nextReload;

    /// <summary>The chunks that the box touches.</summary>
    public static List<ulong> GetChunks(AABB3D box)
    {
        ChunkManager.getChunkCoordsFromWorldCoords(box.x0, box.z0, out int minX, out int minZ);
        ChunkManager.getChunkCoordsFromWorldCoords(box.x1 - 1, box.z1 - 1, out int maxX, out int maxZ);
        List<ulong> chunks = [];
        for (int z = minZ; z <= maxZ; z++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                chunks.Add(ChunkManager.calculateChunkIdx(x, z));
            }
        }

        return chunks;
    }

    /// <summary>Chunks that do not exist yet, or whose terrain the game has unloaded.</summary>
    public static List<ulong> FindMissing(AABB3D box) =>
        GetChunks(box).FindAll(chunkId => !Exists(chunkId) || ChunkManager.chunkManager_getTerrainPtr(chunkId) == null);

    /// <summary>
    /// Only for the host, and not during a tick. The terrain is there some time later.
    /// Does not use generateNewChunksBasedOnPosition: it remembers the chunk as visited, and would then not create
    /// the terrain around it when a player gets there.
    /// </summary>
    public static void Load(List<AABB3D> boxes)
    {
        bool canReload = Time.time >= s_nextReload;
        foreach (ulong chunkId in boxes.SelectMany(FindMissing).Distinct())
        {
            if (Exists(chunkId))
            {
                if (!canReload)
                {
                    continue;
                }

                s_nextReload = Time.time + SecondsBetweenReloads;
                ChunkManager.getChunkCoordsFromChunkIdx(chunkId, out int chunkX, out int chunkZ);
                var center = new Vector3((chunkX + 0.5f) * Chunk.CHUNKSIZE_XZ, 0, (chunkZ + 0.5f) * Chunk.CHUNKSIZE_XZ);
                ChunkManager.regenerateChunksBasedOnPosition(center, 0);
            }
            else if (ChunkManager.getChunkByIdx(chunkId) == null && GetPushedChunks().Add(chunkId))
            {
                // The game keeps this list, so that no chunk is created twice.
                ModLog.Info("Creating the terrain of chunk " + chunkId);
                GameRoot.addLockstepEvent(new CreateChunkAsyncEvent(chunkId));
            }
        }
    }

    /// <summary>The game asks the same before it reads the terrain for its liquids.</summary>
    private static bool Exists(ulong chunkId) => LiquidSystem.LiquidSystem_doesTerrainChunkExist(chunkId) == IOBool.iotrue;

    private static HashSet<ulong> GetPushedChunks()
    {
        object manager = AccessTools.Field(typeof(ChunkManager), SingletonField).GetValue(null);
        return (HashSet<ulong>)AccessTools.Field(typeof(ChunkManager), PushedChunksField).GetValue(manager);
    }
}
