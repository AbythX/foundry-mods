using System;
using DepositDigger.Core;
using UnityEngine;

namespace DepositDigger.Game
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
            Debug.Log($"[DepositDigger] {(mark ? "Mark" : "Unmark")} {box}");
            GameRoot.addLockstepEvent(new GameRoot.SetMiningAreaEvent(area, mark));
        }

        public void DeleteTerrain(BlockBox box)
        {
            Debug.Log($"[DepositDigger] Delete {box}");
            TerrainDeleter.Delete(box);
        }

        public void DeleteLiquids(BlockBox box, bool buildWalls)
        {
            Debug.Log($"[DepositDigger] Delete liquids {box}{(buildWalls ? " with walls" : "")}");
            TerrainDeleter.DeleteLiquids(box, buildWalls);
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
