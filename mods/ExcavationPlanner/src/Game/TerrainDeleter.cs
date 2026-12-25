using System;
using System.Collections;
using System.Collections.Generic;
using ExcavationPlanner.Core;
using UnityEngine;

namespace ExcavationPlanner.Game
{
    /// <summary>
    /// Deletes terrain and liquids without giving items. The RPCs run in the simulation of every player at the same tick,
    /// so they must only depend on the synced game state.
    /// </summary>
    [FoundryRPC]
    internal static class TerrainDeleter
    {
        /// <summary>Spreads large pits over time, because the game has to rebuild the changed terrain.</summary>
        private const float SecondsBetweenSections = 0.1f;

        private static readonly TerrainAdapter Terrain = new TerrainAdapter();

        public static void Delete(BlockBox box)
        {
            DeleteDecor(box);
            GameRoot.getSingleton().StartCoroutine(DeleteSections(PitSections.Split(Terrain, box).GetEnumerator()));
        }

        /// <summary>
        /// Everything in the same tick, because the game refills an empty block that has liquid on two sides.
        /// Section by section, the rest would flow back.
        /// </summary>
        public static void DeleteLiquids(BlockBox box, bool buildWalls) =>
            Rpc.Lockstep.Run(DeleteLiquidsRpc, ToVector(box.Min), ToVector(box.Max), buildWalls);

        private static Vector3Int ToVector(BlockPos pos) => new Vector3Int(pos.X, pos.Y, pos.Z);

        /// <summary>Trees and rocks would float in the air. Only finds those close enough to be displayed.</summary>
        private static void DeleteDecor(BlockBox box)
        {
            // One block higher, because they stand on top of the ground.
            var area = new AABB3D(box.Min.X, box.Min.Y, box.Min.Z, box.SizeX, box.SizeY + 1, box.SizeZ);
            using StreamingSystem.QueryResult found = StreamingSystem.get().queryAABB3D(in area);
            foreach (BuildableObjectGO building in found)
            {
                if (building.template.type == BuildableObjectTemplate.BuildableObjectType.WorldDecorMineAble)
                {
                    Rpc.Lockstep.Run(DeleteDecorRpc, building.relatedEntityId);
                }
            }
        }

        private static IEnumerator DeleteSections(IEnumerator<BlockBox> sections)
        {
            while (TrySendNext(sections))
            {
                yield return new WaitForSeconds(SecondsBetweenSections);
            }
        }

        private static bool TrySendNext(IEnumerator<BlockBox> sections)
        {
            try
            {
                if (!sections.MoveNext())
                {
                    return false;
                }
                BlockBox box = sections.Current;
                Rpc.Lockstep.Run(DeleteBlocksRpc, ToVector(box.Min), ToVector(box.Max));
                return true;
            }
            catch (Exception ex)
            {
                // Not LogError: the game sends logged errors, including the savegame, to its developers.
                Debug.LogWarning("[ExcavationPlanner] Stopped deleting terrain: " + ex);
                return false;
            }
        }

        /// <summary>Both corners are inclusive and in the same chunk.</summary>
        [FoundryRPC]
        private static void DeleteBlocksRpc(Vector3Int min, Vector3Int max)
        {
            try
            {
                ChunkManager.getChunkCoordsFromWorldCoords(min.x, min.z, out int chunkX, out int chunkZ);
                if (Terrain.GetChunk(chunkX, chunkZ).IsEmpty)
                {
                    return;
                }
                ulong chunkId = ChunkManager.calculateChunkIdx(chunkX, chunkZ);
                int originX = chunkX * Chunk.CHUNKSIZE_XZ;
                int originZ = chunkZ * Chunk.CHUNKSIZE_XZ;
                for (int y = max.y; y >= min.y; y--)
                {
                    for (int z = min.z; z <= max.z; z++)
                    {
                        for (int x = min.x; x <= max.x; x++)
                        {
                            uint index = Chunk.getTerrainArrayIdx((uint)(x - originX), (uint)y, (uint)(z - originZ));
                            // Checked again, because the terrain may have changed since the section was sent.
                            if (Terrain.IsDiggable(ChunkManager.chunks_getTerrainData(chunkId, index)))
                            {
                                byte removed = 0;
                                ChunkManager.chunks_removeTerrainBlock(chunkId, index, ref removed);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[ExcavationPlanner] Could not delete terrain: " + ex);
            }
        }

        /// <summary>Both corners are inclusive.</summary>
        [FoundryRPC]
        private static void DeleteLiquidsRpc(Vector3Int min, Vector3Int max, bool buildWalls)
        {
            try
            {
                // In the same tick, so that nothing flows in before the walls are there.
                if (buildWalls)
                {
                    BuildLiquidWalls(new BlockBox(new BlockPos(min.x, min.y, min.z), new BlockPos(max.x, max.y, max.z)));
                }
                ChunkManager.getChunkCoordsFromWorldCoords(min.x, min.z, out int fromChunkX, out int fromChunkZ);
                ChunkManager.getChunkCoordsFromWorldCoords(max.x, max.z, out int toChunkX, out int toChunkZ);
                for (int chunkZ = fromChunkZ; chunkZ <= toChunkZ; chunkZ++)
                {
                    for (int chunkX = fromChunkX; chunkX <= toChunkX; chunkX++)
                    {
                        DeleteLiquidsInChunk(chunkX, chunkZ, min, max);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[ExcavationPlanner] Could not delete liquids: " + ex);
            }
        }

        private static void BuildLiquidWalls(BlockBox box)
        {
            foreach (LiquidWalls.WallBlock wall in LiquidWalls.Find(Terrain, box))
            {
                BlockPos pos = wall.Pos;
                if (!TryMakeRoom(pos))
                {
                    continue;
                }
                new SetLiquidCellEvent(pos.X, pos.Y, pos.Z, LiquidChunk.CELL_CONTENTS_EMPTY, 0).processEvent();
                ChunkManager.getChunkIdxAndTerrainArrayIdxFromWorldCoords(pos.X, pos.Y, pos.Z, out ulong chunkId, out uint index);
                ChunkManager.chunks_addTerrainBlock(chunkId, index, wall.Ground);
            }
        }

        /// <summary>
        /// Removes plants and rocks. Returns false if a building is in the way, because the game would put the block
        /// inside of it.
        /// </summary>
        private static bool TryMakeRoom(BlockPos pos)
        {
            ulong entityId = StreamingSystem.buildingManager_queryPointXYZ(pos.X, pos.Y, pos.Z);
            if (entityId == 0)
            {
                return true;
            }
            BuildableEntity.BuildableEntityGeneralData data = default;
            if (BuildingManager.buildingManager_getBuildableEntityGeneralData(entityId, ref data) == IOBool.iofalse
                || ItemTemplateManager.getBuildableObjectTemplate(data.buildableObjectTemplateId)?.type
                    != BuildableObjectTemplate.BuildableObjectType.WorldDecorMineAble)
            {
                return false;
            }
            BuildingManager.buildingManager_demolishBuildingEntityForDynamite(entityId);
            return true;
        }

        private static void DeleteLiquidsInChunk(int chunkX, int chunkZ, Vector3Int min, Vector3Int max)
        {
            ReadOnlySpan<byte> blocks = Terrain.GetChunk(chunkX, chunkZ);
            ReadOnlySpan<byte> liquids = Terrain.GetLiquids(chunkX, chunkZ);
            if (blocks.IsEmpty || liquids.IsEmpty)
            {
                return;
            }
            LiquidChunk chunk = TerrainAdapter.GetLiquidChunk(chunkX, chunkZ);
            int originX = chunkX * Chunk.CHUNKSIZE_XZ;
            int originZ = chunkZ * Chunk.CHUNKSIZE_XZ;
            int toX = Math.Min(max.x, originX + Chunk.CHUNKSIZE_XZ - 1);
            int toZ = Math.Min(max.z, originZ + Chunk.CHUNKSIZE_XZ - 1);
            bool isFirst = true;
            for (int y = min.y; y <= max.y; y++)
            {
                for (int z = Math.Max(min.z, originZ); z <= toZ; z++)
                {
                    for (int x = Math.Max(min.x, originX); x <= toX; x++)
                    {
                        int index = (int)Chunk.getTerrainArrayIdx((uint)(x - originX), (uint)y, (uint)(z - originZ));
                        if (blocks[index] != 0 || liquids[index] == 0)
                        {
                            continue;
                        }
                        // The event also refreshes the chunk and wakes up the liquid around the block. That is slow, so
                        // it is only used once per chunk, and at the border, where liquid outside can flow in.
                        bool isBorder = x == min.x || x == max.x || z == min.z || z == max.z || y == max.y;
                        if (isFirst || isBorder)
                        {
                            new SetLiquidCellEvent(x, y, z, LiquidChunk.CELL_CONTENTS_EMPTY, 0).processEvent();
                            isFirst = false;
                        }
                        else
                        {
                            chunk.setLiquidCell(x - originX, y, z - originZ, LiquidChunk.CELL_CONTENTS_EMPTY, 0);
                        }
                    }
                }
            }
        }

        [FoundryRPC]
        private static void DeleteDecorRpc(ulong entityId)
        {
            try
            {
                if (BuildingManager.buildingManager_getEntityPtr(entityId) != 0)
                {
                    BuildingManager.buildingManager_demolishBuildingEntityForDynamite(entityId);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[ExcavationPlanner] Could not delete tree or rock: " + ex);
            }
        }
    }
}
