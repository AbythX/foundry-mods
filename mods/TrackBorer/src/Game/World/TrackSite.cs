using System.Collections.Generic;

using TrackBorer.Core.Shared;

namespace TrackBorer.Game.World;

/// <summary>Runs in the simulation, so it only uses the synced game state.</summary>
internal sealed class TrackSite(TrackPiece piece) : ISite
{
    /// <summary>The game simulates liquids up to two blocks around a change, and crashes if that terrain does not exist.</summary>
    private const int LiquidReach = 2;

    public ulong TrackItem => piece.Template.parentItemTemplate.id;

    public bool IsLoaded => TerrainLoader.FindMissing(GetSurroundings()).Count == 0;

    public bool HasLiquidNearby
    {
        get
        {
            AABB3D area = GetSurroundings();
            LiquidSystem liquids = GameRoot.World.Systems.Get<LiquidSystem>();
            foreach (ulong chunkId in TerrainLoader.GetChunks(area))
            {
                if (liquids.tryGetLiquidChunk(chunkId, out LiquidChunk chunk) && HasLiquid(chunk, chunkId, area))
                {
                    return true;
                }
            }

            return false;
        }
    }

    public bool IsFree => Validate() is TrainSystem.CheckTrainTracksErrorCode.Success
        or TrainSystem.CheckTrainTracksErrorCode.BlockedByTerrain
        or TrainSystem.CheckTrainTracksErrorCode.BlockedByWorldDecor
        or TrainSystem.CheckTrainTracksErrorCode.BlockedByTerrainAndWorldDecor;

    public IReadOnlyList<SiteBlock> GetBlocks()
    {
        List<SiteBlock> blocks = [];
        foreach ((ulong chunkId, uint index) in GetSpace())
        {
            byte type = ChunkManager.chunks_getTerrainData(chunkId, index);
            if (type != 0)
            {
                blocks.Add(ToSiteBlock(type));
            }
        }

        return blocks;
    }

    public void Dig()
    {
        foreach ((ulong chunkId, uint index) in GetSpace())
        {
            if (ChunkManager.chunks_getTerrainData(chunkId, index) != 0)
            {
                byte removed = 0;
                ChunkManager.chunks_removeTerrainBlock(chunkId, index, ref removed);
            }
        }
    }

    public bool PlaceTrack()
    {
        // Not the event of the game: it takes the tracks from a player, and marks terrain for drones.
        bool isPlaced = TrainSystem.trainSystemManager_constructTracks(piece.Template.id, piece.Anchor, piece.Orientation, 0,
            clearTerrain: IOBool.iofalse, clearDecor: IOBool.iotrue) == IOBool.iotrue;
        if (!isPlaced)
        {
            ModLog.Warning($"The game refused the track at {piece.Anchor.x}, {piece.Anchor.y}, {piece.Anchor.z}: {Validate()}");
        }

        return isPlaced;
    }

    private static SiteBlock ToSiteBlock(byte type)
    {
        if (type >= GameRoot.BUILDING_PART_ARRAY_IDX_START)
        {
            return new SiteBlock(0, canDig: false);
        }

        // Same rules as the game: no ore, and no blocks above the mining level.
        bool canDig = DigTaggingSystem.ValidateBlockForMarkAsDig(
            type, DigTaggingSystem.DigToolMode.InternalValidation, suppressErrorMessages: true);
        ItemTemplate rubble = ItemTemplateManager.getTerrainBlockTemplateByByteIdx(type).yieldItemOnDig_template;
        return new SiteBlock(rubble == null ? 0 : rubble.id, canDig);
    }

    private static bool HasLiquid(LiquidChunk chunk, ulong chunkId, AABB3D area)
    {
        ChunkManager.getChunkCoordsFromChunkIdx(chunkId, out int chunkX, out int chunkZ);
        chunk.getDecompressedArrays(out _, out byte[] amounts);
        for (int y = System.Math.Max(0, area.y0); y < System.Math.Min(Chunk.CHUNKSIZE_Y, area.y1); y++)
        {
            for (int z = area.z0; z < area.z1; z++)
            {
                for (int x = area.x0; x < area.x1; x++)
                {
                    int localX = x - (chunkX * Chunk.CHUNKSIZE_XZ);
                    int localZ = z - (chunkZ * Chunk.CHUNKSIZE_XZ);
                    if (localX >= 0 && localX < Chunk.CHUNKSIZE_XZ && localZ >= 0 && localZ < Chunk.CHUNKSIZE_XZ
                        && amounts[Chunk.getTerrainArrayIdx((uint)localX, (uint)y, (uint)localZ)] > 0)
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    private TrainSystem.CheckTrainTracksErrorCode Validate()
    {
        byte error = 0;
        uint terrain = 0;
        uint decor = 0;
        TrainSystem.trainSystemManager_validateConstructTracks(
            piece.Template.id, piece.Anchor, piece.Orientation, IOBool.iotrue, ref error, ref terrain, ref decor);
        return (TrainSystem.CheckTrainTracksErrorCode)error;
    }

    private AABB3D GetSurroundings()
    {
        AABB3D area = piece.Box;
        area.enlargeInAllDirections(LiquidReach);
        return area;
    }

    /// <summary>The blocks that the track and the train above it need, from top to bottom.</summary>
    private IEnumerable<(ulong ChunkId, uint Index)> GetSpace()
    {
        TrainTrackVoxelDataContainer.VoxelDataOrientationVariant voxels = piece.Voxels;
        AABB3D box = piece.Box;
        for (int y = voxels.size.y - 1; y >= 0; y--)
        {
            for (int z = 0; z < voxels.size.z; z++)
            {
                for (int x = 0; x < voxels.size.x; x++)
                {
                    int worldY = box.y0 + y;
                    if (voxels.voxelData[y + (voxels.size.y * (x + (voxels.size.x * z)))] == 0
                        || worldY < 0 || worldY >= Chunk.CHUNKSIZE_Y)
                    {
                        continue;
                    }

                    ChunkManager.getChunkCoordsFromWorldCoords(box.x0 + x, box.z0 + z, out int chunkX, out int chunkZ);
                    yield return (ChunkManager.calculateChunkIdx(chunkX, chunkZ), Chunk.getTerrainArrayIdx(
                        (uint)(box.x0 + x - (chunkX * Chunk.CHUNKSIZE_XZ)), (uint)worldY,
                        (uint)(box.z0 + z - (chunkZ * Chunk.CHUNKSIZE_XZ))));
                }
            }
        }
    }
}
