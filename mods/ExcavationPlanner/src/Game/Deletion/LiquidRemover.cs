using System;
using System.Collections.Generic;

using ExcavationPlanner.Core.Liquids;
using ExcavationPlanner.Core.Terrain;
using ExcavationPlanner.Game.World;

namespace ExcavationPlanner.Game.Deletion;

/// <summary>Changes liquids and builds walls. Only call it from RPCs, so that it happens for every player.</summary>
internal static class LiquidRemover
{
    public static void BuildWalls(List<LiquidWalls.WallBlock> walls)
    {
        var changedChunks = new HashSet<ChunkPos>();
        foreach (LiquidWalls.WallBlock wall in walls)
        {
            BlockPos pos = wall.Pos;
            if (!TryMakeRoom(pos))
            {
                continue;
            }

            Empty(pos.X, pos.Y, pos.Z);
            ChunkManager.getChunkIdxAndTerrainArrayIdxFromWorldCoords(pos.X, pos.Y, pos.Z, out ulong chunkId, out uint index);
            ChunkManager.chunks_addTerrainBlock(chunkId, index, wall.Ground);
            changedChunks.UnionWith(ChunkGrid.GetChunksAround(pos, Chunk.CHUNKSIZE_XZ));
        }

        // Unlike removing blocks, adding them does not refresh what the player sees. Without this, the walls stay
        // invisible until something else changes in the chunk.
        foreach (ChunkPos chunk in changedChunks)
        {
            ChunkManager.flagChunkVisualsAsDirty(
                ChunkManager.calculateChunkIdx(chunk.X, chunk.Z), refreshMesh: true, refreshLighting: true);
        }
    }

    /// <summary>Deletes the part of the box inside the chunk. Liquid can flow in from the open sides, and from above.</summary>
    public static void Delete(TerrainAdapter terrain, ChunkPos chunkPos, BlockBox box, LiquidWalls.Sides openSides)
    {
        ReadOnlySpan<byte> blocks = terrain.GetChunk(chunkPos.X, chunkPos.Z);
        ReadOnlySpan<byte> liquids = blocks.IsEmpty ? default : terrain.GetLiquids(chunkPos.X, chunkPos.Z);
        if (liquids.IsEmpty)
        {
            return;
        }

        LiquidChunk chunk = TerrainAdapter.GetLiquidChunk(chunkPos.X, chunkPos.Z);
        int size = terrain.ChunkSize;
        int layerSize = size * size;
        int originX = chunkPos.X * size;
        int originZ = chunkPos.Z * size;
        BlockBox part = ChunkGrid.Clip(box, chunkPos, terrain);
        bool isFirst = true;

        for (int y = part.Min.Y; y <= part.Max.Y; y++)
        {
            if (BlockSpans.IsEmpty(liquids.Slice(y * layerSize, layerSize)))
            {
                continue; // Most layers are dry.
            }

            for (int z = part.Min.Z; z <= part.Max.Z; z++)
            {
                for (int x = part.Min.X; x <= part.Max.X; x++)
                {
                    int index = ChunkGrid.GetIndex(x, y, z, chunkPos, size);
                    if (blocks[index] != 0 || liquids[index] == 0)
                    {
                        continue;
                    }

                    // The event also refreshes the chunk and wakes up the liquid around the block. That is slow, so
                    // it is only used once per chunk, and where liquid from outside can flow in.
                    if (isFirst || LiquidWalls.IsAtOpenBorder(box, openSides, x, y, z))
                    {
                        Empty(x, y, z);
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

    private static void Empty(int x, int y, int z) =>
        new SetLiquidCellEvent(x, y, z, LiquidChunk.CELL_CONTENTS_EMPTY, 0).processEvent();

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

        if (EntityQuery.IsDecor(entityId) != true)
        {
            return false;
        }

        BuildingManager.buildingManager_demolishBuildingEntityForDynamite(entityId);
        return true;
    }
}
