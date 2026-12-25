using System;
using System.Collections.Generic;
using ExcavationPlanner.Core;
using UnityEngine;

namespace ExcavationPlanner.Game
{
    internal sealed class GameAdapter : IGame
    {
        public ITerrain Terrain { get; } = new TerrainAdapter();

        public bool IsResearchUnlocked => ExcavationResearch.IsUnlocked();

        /// <summary>
        /// Uses the same event as the vanilla drone controller, so it is synced and saved by the game.
        /// </summary>
        public void SetMiningArea(BlockBox box, bool mark)
        {
            var area = new AABB3D(box.Min.X, box.Min.Y, box.Min.Z, box.SizeX, box.SizeY, box.SizeZ);
            Debug.Log($"[ExcavationPlanner] {(mark ? "Mark" : "Unmark")} {box}");
            GameRoot.addLockstepEvent(new GameRoot.SetMiningAreaEvent(area, mark));
        }

        public void SetMiningAreas(IReadOnlyList<BlockBox> boxes, bool mark) => MarkQueue.Get().Add(this, boxes, mark);

        public int PlayerGroundY
        {
            get
            {
                RenderCharacter player = GameRoot.getClientRenderCharacter();
                if (player == null)
                {
                    return 0;
                }
                // The position is at the feet. A bit higher, like the game does it, because they can sink in slightly.
                Vector3 feet = WorldOriginRebasingSystem.UnityToNative(player.transform.position);
                return Mathf.FloorToInt(feet.y + 0.25f) - 1;
            }
        }

        public bool HasBuildings(BlockBox box) => EntityQuery.Find(box, isDecor: false).Count > 0;

        public void DeleteTerrain(IReadOnlyList<BlockBox> boxes)
        {
            Debug.Log($"[ExcavationPlanner] Delete {boxes.Count} boxes, starting with {boxes[0]}");
            TerrainDeleter.Delete(boxes);
        }

        public void DeleteLiquids(BlockBox box, bool buildWalls)
        {
            Debug.Log($"[ExcavationPlanner] Delete liquids {box}{(buildWalls ? " with walls" : "")}");
            TerrainDeleter.DeleteLiquids(box, buildWalls);
        }

        public void DeleteLiquids(IReadOnlyList<ChunkPos> chunks, int minY, bool buildWalls)
        {
            Debug.Log($"[ExcavationPlanner] Delete liquids in {chunks.Count} chunks from height {minY}"
                + (buildWalls ? " with walls" : ""));
            TerrainDeleter.DeleteLiquids(chunks, minY, buildWalls);
        }
    }

    internal sealed unsafe class TerrainAdapter : ITerrain
    {
        public int ChunkSize => Chunk.CHUNKSIZE_XZ;

        public int Height => Chunk.CHUNKSIZE_Y;

        public ReadOnlySpan<byte> GetChunk(int chunkX, int chunkZ)
        {
            byte* blocks = ChunkManager.chunkManager_getTerrainPtr(ChunkManager.calculateChunkIdx(chunkX, chunkZ));
            return blocks == null ? default : new ReadOnlySpan<byte>(blocks, Chunk.TERRAIN_ARRAY_SIZE);
        }

        public ReadOnlySpan<byte> GetLiquids(int chunkX, int chunkZ)
        {
            LiquidChunk chunk = GetLiquidChunk(chunkX, chunkZ);
            if (chunk == null)
            {
                return default;
            }
            chunk.getDecompressedArrays(out _, out byte[] amounts);
            return amounts;
        }

        /// <summary>Returns null if there is no liquid data for the chunk.</summary>
        public static LiquidChunk GetLiquidChunk(int chunkX, int chunkZ)
        {
            GameRoot.World.Systems.Get<LiquidSystem>()
                .tryGetLiquidChunk(ChunkManager.calculateChunkIdx(chunkX, chunkZ), out LiquidChunk chunk);
            return chunk;
        }

        /// <summary>Same rules as the game: no ore, buildings, or blocks above the mining level.</summary>
        public bool IsDiggable(byte block) => DigTaggingSystem.ValidateBlockForMarkAsDig(
            block, DigTaggingSystem.DigToolMode.InternalValidation, suppressErrorMessages: true);

        public bool IsTooHard(byte block)
        {
            if (block == 0 || IsBuilding(block))
            {
                return false;
            }
            TerrainBlockType type = ItemTemplateManager.getTerrainBlockTemplateByByteIdx(block);
            return type != null && type.destructible
                && type.requiredMiningHardnessLevel > ResearchSystem.getUnlockedMiningHardnessLevel();
        }

        public bool IsBuilding(byte block) => block >= GameRoot.BUILDING_PART_ARRAY_IDX_START;
    }
}
