using System;

using ExcavationPlanner.Core.Terrain;

namespace ExcavationPlanner.Game.World;

internal sealed unsafe class TerrainAdapter : ITerrain
{
    public int ChunkSize => Chunk.CHUNKSIZE_XZ;

    public int Height => Chunk.CHUNKSIZE_Y;

    /// <summary>The game asks the same before it reads the terrain for its liquids.</summary>
    public bool Exists(int chunkX, int chunkZ) =>
        LiquidSystem.LiquidSystem_doesTerrainChunkExist(ChunkManager.calculateChunkIdx(chunkX, chunkZ)) == IOBool.iotrue;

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
