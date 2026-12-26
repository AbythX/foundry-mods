using System;

using UnityEngine;

namespace TrackBorer.Game.World;

/// <summary>
/// A piece of track in world coordinates, and the end of it where the train leaves. "Front" is the name of the game for the
/// first of the two ends, and has nothing to do with the front of the train.
/// </summary>
internal readonly struct TrackPiece(TrainTrackTemplate template, v3i anchor, uint orientation, bool leavesAtFront)
{
    public readonly TrainTrackTemplate Template = template;
    public readonly v3i Anchor = anchor;
    public readonly uint Orientation = orientation;
    public readonly bool LeavesAtFront = leavesAtFront;

    /// <summary>The space of the piece, including the room that a train needs above it.</summary>
    public AABB3D Box
    {
        get
        {
            TrainTrackVoxelDataContainer.VoxelDataOrientationVariant voxels = Voxels;
            return new AABB3D(
                Anchor.x + voxels.offset.x, Anchor.y + voxels.offset.y, Anchor.z + voxels.offset.z,
                voxels.size.x, voxels.size.y, voxels.size.z);
        }
    }

    public TrainTrackVoxelDataContainer.VoxelDataOrientationVariant Voxels =>
        Template.voxelData.orientationVariants[Orientation];

    /// <summary>The direction in which the train leaves, with length 1.</summary>
    public Vector3 Heading
    {
        get
        {
            TrainTrackTemplate.OrientationVariant.ConnectionPoint exit = Template.getConnectionPoint(Orientation, LeavesAtFront);
            return ((Vector3)(exit.connectorSearchPoint - exit.anchorPoint)).normalized;
        }
    }

    public Vector3 End => (Vector3)Anchor + Template.getConnectionCenter(LeavesAtFront, Orientation);

    /// <summary>
    /// The straight piece that the game would snap to the end. False if there is none, for example on a slope.
    /// Only writes the result at the end, because callers replace a piece with its next one: then both are the same variable.
    /// </summary>
    public bool TryGetNext(out TrackPiece next)
    {
        TrainTrackTemplate.OrientationVariant.ConnectionPoint exit = Template.getConnectionPoint(Orientation, LeavesAtFront);
        if (exit.isSlope || exit.automaticTemplateSetData.trackPathStepData == null
            || !exit.automaticTemplateSetData.trackPathStepData.TryGetValue(
                'S', out TrainTrackTemplate.AutomaticTemplateSetData.ConnectedTrackData step))
        {
            next = default;
            return false;
        }

        var anchor = new v3i(Anchor.x + step.anchoredPos.x, Anchor.y + step.anchoredPos.y, Anchor.z + step.anchoredPos.z);
        next = new TrackPiece(step.trackTemplate, anchor, step.orientationY, !step.isConnectedFront);
        return true;
    }

    public static bool TryRead(ulong id, bool leavesAtFront, out TrackPiece piece)
    {
        piece = default;
        TrainTracksQueryData data = default;
        if (TrainTracksGO.trainTracks_getEntityData(id, ref data) == IOBool.iofalse)
        {
            return false;
        }

        piece = new TrackPiece(
            ItemTemplateManager.getTrainTrackTemplate(data.trackTemplateId), data.anchoredPosition, data.orientationY, leavesAtFront);
        return true;
    }

    /// <summary>Returns 0 if the piece does not exist in the world.</summary>
    public unsafe ulong FindEntity()
    {
        ulong* ids = TrainSystem.trainSystemManager_queryTrainTracksByVoxelAABB(Box, IOBool.iofalse, out int count);

        // Copied first, because the game owns the buffer.
        foreach (ulong id in new ReadOnlySpan<ulong>(ids, count).ToArray())
        {
            TrainTracksQueryData data = default;
            if (TrainTracksGO.trainTracks_getEntityData(id, ref data) == IOBool.iotrue && data.trackTemplateId == Template.id
                && data.orientationY == Orientation && data.anchoredPosition.x == Anchor.x
                && data.anchoredPosition.y == Anchor.y && data.anchoredPosition.z == Anchor.z)
            {
                return id;
            }
        }

        return 0;
    }
}
