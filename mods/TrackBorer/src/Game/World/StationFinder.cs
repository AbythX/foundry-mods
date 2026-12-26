using System;

using TrackBorer.Core.Jobs;

using UnityEngine;

namespace TrackBorer.Game.World;

/// <summary>Where the engine has to stand for a station, and the direction in which it looks.</summary>
internal readonly struct StationStop(ulong stationId, Vector3 center, Vector3 heading)
{
    public readonly ulong StationId = stationId;

    /// <summary>How far the engine has to drive back. Negative behind the station.</summary>
    public double GetMeters(Vector3 engine) => Vector3.Dot(engine - center, heading);
}

/// <summary>Finds the nearest train station behind an engine, on the same straight track.</summary>
internal static class StationFinder
{
    private const int MaxPieces = 2500;

    /// <summary>A station finds its track in the blocks right next to it, so these are at the edge of a track of 4 m width.</summary>
    private const float MostSideways = 2.6f;
    private const float Straight = 0.999f;

    /// <summary>Returns null and the reason if the train cannot drive to a station.</summary>
    public static unsafe StationStop? Find(Locomotive engine, out string problem)
    {
        if (engine.FindTrackBelow(out _, out problem) is not TrackPiece track)
        {
            return null;
        }

        Vector3 heading = track.Heading;
        if (!engine.TryGetCenter(out Vector3 center, out double length)
            || Mathf.Max(Mathf.Abs(heading.x), Mathf.Abs(heading.z)) < Straight)
        {
            problem = "The train must stand on straight, level track that is not diagonal.";
            return null;
        }

        Vector3 end = FindEndBehind(track);
        Vector3 low = Vector3.Min(center, end);
        Vector3 size = Vector3.Max(center, end) - low;
        var box = new AABB3D(
            Mathf.FloorToInt(low.x), track.Anchor.y, Mathf.FloorToInt(low.z), Mathf.CeilToInt(size.x) + 1, 1, Mathf.CeilToInt(size.z) + 1);
        box.enlargeInAllDirections(4);

        StationStop? nearest = null;
        double shortest = double.MaxValue;
        ulong* ids = StreamingSystem.buildingManager_queryAABB3D(box, out int count);

        // Copied first, because the game owns the buffer.
        foreach (ulong id in new ReadOnlySpan<ulong>(ids, count).ToArray())
        {
            if (!TryGetStop(id, track, heading, out StationStop stop, out Vector3 position))
            {
                continue;
            }

            double meters = stop.GetMeters(center);
            if (meters >= -StationTrip.Tolerance && meters < shortest)
            {
                nearest = stop;
                shortest = meters;
                problem = Vector3.Dot(position - end, heading) < engine.TrainLength - (length / 2)
                    ? "The straight track behind the station is too short for the wagons."
                    : null;
            }
        }

        if (nearest == null)
        {
            problem = "There is no train station behind the train on this straight track.";
        }

        return problem == null ? nearest : null;
    }

    private static bool TryGetStop(ulong id, TrackPiece track, Vector3 heading, out StationStop stop, out Vector3 position)
    {
        stop = default;
        position = default;
        BuildableEntity.BuildableEntityGeneralData data = default;
        if (BuildingManager.buildingManager_getBuildableEntityGeneralData(id, ref data) == IOBool.iofalse)
        {
            return false;
        }

        BuildableObjectTemplate template = ItemTemplateManager.getBuildableObjectTemplate(data.buildableObjectTemplateId);
        if (template == null || template.type != BuildableObjectTemplate.BuildableObjectType.TrainStation
            || TrainStationGO.trainStationEntity_queryState(id, out byte state) == IOBool.iofalse
            || state == (byte)TrainStationGO.State.Unlinked)
        {
            return false;
        }

        // The blocks at both ends of the station where it looks for track. They tell which side of it belongs to the track.
        Vector3 first = GetLinkedBlock(template, data, template.trainTrackLinkable_trackSearchOffset01);
        Vector3 second = GetLinkedBlock(template, data, template.trainTrackLinkable_trackSearchOffset02);
        position = (first + second) / 2;
        stop = new StationStop(id, position, heading);
        return IsOnTrack(first, track, heading) && IsOnTrack(second, track, heading);
    }

    private static Vector3 GetLinkedBlock(
        BuildableObjectTemplate template, BuildableEntity.BuildableEntityGeneralData data, Vector3Int offset) =>
        BuildableEntity.getWorldPositionByLocalOffset(
            template, data.aabb, offset, (BuildingManager.BuildOrientation)data.orientationY, data.orientationUnlocked)
        + new Vector3(0.5f, 0, 0.5f);

    private static bool IsOnTrack(Vector3 block, TrackPiece track, Vector3 heading)
    {
        Vector3 offset = block - track.End;
        return Mathf.Abs((offset.x * heading.z) - (offset.z * heading.x)) < MostSideways
            && Mathf.Abs(block.y - track.Anchor.y) <= 1;
    }

    /// <summary>Follows the track backwards as long as it is straight and level.</summary>
    private static Vector3 FindEndBehind(TrackPiece track)
    {
        var piece = new TrackPiece(track.Template, track.Anchor, track.Orientation, !track.LeavesAtFront);
        ulong id = piece.FindEntity();
        for (int i = 0; i < MaxPieces && TryGetStraight(piece, id, out TrackPiece next, out ulong nextId); i++)
        {
            piece = next;
            id = nextId;
        }

        return piece.End;
    }

    private static bool TryGetStraight(TrackPiece piece, ulong id, out TrackPiece next, out ulong nextId)
    {
        if (TrainSystem.trainSystemManager_getAnyConnectedTrackInfo(
                id, piece.LeavesAtFront ? IOBool.iotrue : IOBool.iofalse, out nextId, out IOBool entersAtFront) == IOBool.iotrue
            && TrackPiece.TryRead(nextId, entersAtFront == IOBool.iofalse, out next)
            && Vector3.Dot(next.Heading, piece.Heading) > Straight
            && Vector3.Dot((next.End - piece.End).normalized, piece.Heading) > Straight)
        {
            return true;
        }

        // At a switch, the game may have returned the other branch.
        if (piece.TryGetNext(out next))
        {
            nextId = next.FindEntity();
            return nextId != 0;
        }

        return false;
    }
}
