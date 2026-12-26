using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

using ExcavationPlanner.Core.Liquids;
using ExcavationPlanner.Core.Terrain;
using ExcavationPlanner.Game.World;

using UnityEngine;

namespace ExcavationPlanner.Game.Deletion;

/// <summary>
/// Network messages for deleting. The RPCs run in the simulation of every player at the same tick, so they must only
/// depend on the synced game state.
/// The game finds them by the names of class and method, without the namespace. The name of the author keeps them apart from
/// other mods, because the game logs an error for duplicates.
/// </summary>
[FoundryRPC]
internal static class AbythXDeletionRpcs
{
    private static readonly TerrainAdapter Terrain = new();

    /// <summary>The section must be inside a single chunk.</summary>
    public static void SendDeleteBlocks(BlockBox section) =>
        Rpc.Lockstep.Run(DeleteBlocksRpc, ToVector(section.Min), ToVector(section.Max));

    public static void SendDeleteDecor(ulong entityId) => Rpc.Lockstep.Run(DeleteDecorRpc, entityId);

    /// <summary>
    /// Everything in the same tick, because the game refills an empty block that has liquid on two sides.
    /// Section by section, the rest would flow back.
    /// </summary>
    public static void SendDeleteLiquids(BlockBox box, bool buildWalls) =>
        Rpc.Lockstep.Run(DeleteLiquidsRpc, ToVector(box.Min), ToVector(box.Max), buildWalls);

    /// <summary>
    /// All chunks in a single RPC, for the same reason. Sent as bytes, because the game cuts off spans of larger types.
    /// </summary>
    public static void SendDeleteLiquids(IReadOnlyList<ChunkPos> chunks, int minY, bool buildWalls)
    {
        var coordinates = new int[chunks.Count * 2];
        for (int i = 0; i < chunks.Count; i++)
        {
            coordinates[2 * i] = chunks[i].X;
            coordinates[(2 * i) + 1] = chunks[i].Z;
        }

        var bytes = new RPCSpan<byte>(MemoryMarshal.AsBytes(coordinates.AsSpan()).ToArray());
        Rpc.Lockstep.Run(DeleteAreaLiquidsRpc, bytes, minY, buildWalls);
    }

    /// <summary>Both corners are inclusive and in the same chunk.</summary>
    [FoundryRPC]
    private static void DeleteBlocksRpc(Vector3Int min, Vector3Int max) => Safely.Run("Deleting a section", () =>
    {
        ChunkManager.getChunkCoordsFromWorldCoords(min.x, min.z, out int chunkX, out int chunkZ);
        if (Terrain.GetChunk(chunkX, chunkZ).IsEmpty || WorldEdge.IsAtEdge(Terrain, new ChunkPos(chunkX, chunkZ)))
        {
            return;
        }

        ulong chunkId = ChunkManager.calculateChunkIdx(chunkX, chunkZ);
        int originX = chunkX * Chunk.CHUNKSIZE_XZ;
        int originZ = chunkZ * Chunk.CHUNKSIZE_XZ;
        var types = new BlockTypes(Terrain);

        for (int y = max.y; y >= min.y; y--)
        {
            for (int z = min.z; z <= max.z; z++)
            {
                for (int x = min.x; x <= max.x; x++)
                {
                    uint index = Chunk.getTerrainArrayIdx((uint)(x - originX), (uint)y, (uint)(z - originZ));

                    // Checked again, because the terrain may have changed since the section was sent.
                    if (types.IsDiggable(ChunkManager.chunks_getTerrainData(chunkId, index)))
                    {
                        byte removed = 0;
                        ChunkManager.chunks_removeTerrainBlock(chunkId, index, ref removed);
                    }
                }
            }
        }
    });

    [FoundryRPC]
    private static void DeleteDecorRpc(ulong entityId) => Safely.Run("Deleting a tree or rock", () =>
    {
        // Checked again, because it may be gone since the message was sent. Never demolishes a building.
        if (BuildingManager.buildingManager_getEntityPtr(entityId) != 0 && EntityQuery.IsDecor(entityId) == true)
        {
            BuildingManager.buildingManager_demolishBuildingEntityForDynamite(entityId);
        }
    });

    /// <summary>Both corners are inclusive.</summary>
    [FoundryRPC]
    private static void DeleteLiquidsRpc(Vector3Int min, Vector3Int max, bool buildWalls) =>
        Safely.Run("Deleting liquids", () =>
        {
            var box = new BlockBox(new BlockPos(min.x, min.y, min.z), new BlockPos(max.x, max.y, max.z));

            // In the same tick, so that nothing flows in before the walls are there.
            if (buildWalls)
            {
                LiquidRemover.BuildWalls(LiquidWalls.Find(Terrain, box));
            }

            List<ChunkPos> chunks = WorldEdge.GetInnerChunks(Terrain, box);
            foreach (ChunkPos chunk in chunks)
            {
                BlockBox part = ChunkGrid.Clip(box, chunk, Terrain);
                LiquidRemover.Delete(Terrain, chunk, part, LiquidWalls.GetOuterSides(chunk, chunks));
            }
        });

    /// <summary>The bytes are pairs of chunk coordinates.</summary>
    [FoundryRPC]
    private static void DeleteAreaLiquidsRpc(RPCSpan<byte> bytes, int minY, bool buildWalls) =>
        Safely.Run("Deleting liquids", () =>
        {
            List<ChunkPos> chunks = ReadChunks(bytes);
            chunks.RemoveAll(chunk => WorldEdge.IsAtEdge(Terrain, chunk));
            if (buildWalls)
            {
                LiquidRemover.BuildWalls(LiquidWalls.Find(Terrain, chunks, minY));
            }

            var selected = new HashSet<ChunkPos>(chunks);
            foreach (ChunkPos chunk in chunks)
            {
                BlockBox box = chunk.GetBox(Terrain, minY, Terrain.Height - 1);
                LiquidRemover.Delete(Terrain, chunk, box, LiquidWalls.GetOuterSides(chunk, selected));
            }
        });

    private static List<ChunkPos> ReadChunks(RPCSpan<byte> bytes)
    {
        var copy = new byte[bytes.Length];
        for (int i = 0; i < copy.Length; i++)
        {
            copy[i] = bytes[i];
        }

        ReadOnlySpan<int> coordinates = MemoryMarshal.Cast<byte, int>(copy);
        List<ChunkPos> chunks = [with(capacity: coordinates.Length / 2)];
        for (int i = 0; i + 1 < coordinates.Length; i += 2)
        {
            chunks.Add(new ChunkPos(coordinates[i], coordinates[i + 1]));
        }

        return chunks;
    }

    private static Vector3Int ToVector(BlockPos pos) => new(pos.X, pos.Y, pos.Z);
}
