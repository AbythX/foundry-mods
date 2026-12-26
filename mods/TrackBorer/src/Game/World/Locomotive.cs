using System.Collections.Generic;

using TrackBorer.Core.Shared;

using UnityEngine;

using Object = UnityEngine.Object;

namespace TrackBorer.Game.World;

/// <summary>The engine at the front of a train.</summary>
internal sealed class Locomotive(ulong vehicleId)
{
    private const double SlotsPerMeter = 10000;
    private const int MaxPiecesToTheEnd = 2000;

    public ulong VehicleId { get; } = vehicleId;

    public ulong TrainId => TrainVehicleGO.trainVehicle_getParentTrainId(VehicleId);

    public bool HasPower =>
        TrainSystem.train_getPowerState(TrainId, out IOBool isPowered, out _) == IOBool.iotrue && isPowered == IOBool.iotrue;

    /// <summary>Only finds engines that are displayed. Returns null if there is none within the distance.</summary>
    public static Locomotive FindNearest(Vector3 position, float maxDistance)
    {
        Locomotive nearest = null;
        foreach (TrainTopGO top in Object.FindObjectsOfType<TrainTopGO>())
        {
            TrainVehicleGO vehicle = top.parentTrainVehicle;
            float distance = Vector3.Distance(top.transform.position, position);
            if (distance < maxDistance && vehicle != null && vehicle.id != 0
                && vehicle.vehicleTemplate.vehicleType == TrainVehicleTemplate.TrainVehicleType.Engine)
            {
                nearest = new Locomotive(vehicle.id);
                maxDistance = distance;
            }
        }

        return nearest;
    }

    /// <summary>The cargo wagons of the train, in the same order for every player.</summary>
    public static List<IWagon> GetWagons(ulong vehicleId)
    {
        List<IWagon> wagons = [];
        ulong trainId = TrainVehicleGO.trainVehicle_getParentTrainId(vehicleId);
        TrainSystem.TrainQueryData train = default;
        if (TrainSystem.trainSystem_queryTrainData(trainId, ref train) == IOBool.iofalse)
        {
            return wagons;
        }

        for (uint i = 0; i < train.vehicleCount; i++)
        {
            TrainSystem.TrainVehicleInteropData vehicle = default;
            ulong inventoryId = 0;
            if (TrainSystem.trainSystem_queryTrainVehicleData(trainId, i, ref vehicle) == IOBool.iotrue
                && ItemTemplateManager.getTrainVehicleTemplate(vehicle.templateId).vehicleType
                    == TrainVehicleTemplate.TrainVehicleType.CargoWagon
                && TrainSystem.trainVehicle_getVehicleInventoryAccessors(vehicle.id, 0, ref inventoryId) == IOBool.iotrue)
            {
                wagons.Add(new WagonAdapter(inventoryId));
            }
        }

        return wagons;
    }

    public bool TryGetState(out TrainVehiclePollingUpdateData state)
    {
        state = default;
        return TrainVehicleGO.trainVehicle_queryPollingData(VehicleId, ref state, IOBool.iotrue) == IOBool.iotrue;
    }

    /// <summary>
    /// Follows the track in front of the engine to its end. Returns null and the reason if the train cannot start there.
    /// </summary>
    public unsafe TrackPiece? FindEndOfTrack(out string problem)
    {
        TrainVehiclePositionData position = default;
        if (!TrainRenderSystem.tryGetTrainVehicleById(VehicleId, out TrainVehicleGO vehicle)
            || TrainVehicleGO.trainVehicle_queryPositionData(VehicleId, ref position) == IOBool.iofalse)
        {
            problem = "The train was not found.";
            return null;
        }

        if (vehicle.frontVehicle != null)
        {
            problem = "The engine must be at the front of the train.";
            return null;
        }

        // The first bogie is the one at the front.
        Vector3 heading = (vehicle.bogiesGO[0].transform.position - vehicle.bogiesGO[1].transform.position).normalized;
        // The compiler does not index the fixed buffers of this type, so read them through their first element.
        int* anchors = &position.bogieTrackAnchoredPos.FixedElementField;
        TrainTrackTemplate template = ItemTemplateManager.getTrainTrackTemplate(position.bogieTrackTemplateId.FixedElementField);
        var anchor = new v3i(anchors[0], anchors[1], anchors[2]);
        var piece = new TrackPiece(template, anchor, position.bogieTrackOrientationY.FixedElementField, leavesAtFront: true);
        if (Vector3.Dot(piece.Heading, heading) < 0)
        {
            piece = new TrackPiece(template, anchor, piece.Orientation, leavesAtFront: false);
        }

        ulong id = piece.FindEntity();
        if (id == 0)
        {
            problem = "The track below the train was not found.";
            return null;
        }

        for (int i = 0; i < MaxPiecesToTheEnd; i++)
        {
            if (TrainSystem.trainSystemManager_getAnyConnectedTrackInfo(
                id, piece.LeavesAtFront ? IOBool.iotrue : IOBool.iofalse, out ulong nextId, out IOBool entersAtFront) == IOBool.iofalse)
            {
                return CheckEnd(piece, heading, out problem);
            }

            if (!TrackPiece.TryRead(nextId, entersAtFront == IOBool.iofalse, out piece))
            {
                break;
            }

            id = nextId;
        }

        problem = "The track in front of the train has no end.";
        return null;
    }

    /// <summary>Free track between the front of the engine and the end of a straight track.</summary>
    public bool TryGetMetersTo(TrackPiece end, out double meters)
    {
        meters = 0;
        TrainVehiclePositionData position = default;
        TrainSystem.TrainVehicleInteropData vehicle = default;
        if (TrainSystem.trainSystem_queryVehicleData(VehicleId, ref vehicle) == IOBool.iofalse
            || TrainVehicleGO.trainVehicle_queryPositionData(VehicleId, ref position) == IOBool.iofalse)
        {
            return false;
        }

        TrainVehicleTemplate template = ItemTemplateManager.getTrainVehicleTemplate(vehicle.templateId);
        if (!TrainVehicleGO.tryGetCenterFromPositionData(template, ref position, out Vector3 center))
        {
            return false;
        }

        Vector3 toEnd = end.End - WorldOriginRebasingSystem.UnityToNative(in center);
        meters = Vector3.Dot(toEnd, end.Heading) - (template.slotLength / SlotsPerMeter / 2);
        return true;
    }

    private TrackPiece? CheckEnd(TrackPiece end, Vector3 heading, out string problem)
    {
        problem = null;
        if (Vector3.Dot(end.Heading, heading) < 0.99f)
        {
            problem = "The track in front of the train must be straight and level.";
        }
        else if (!end.TryGetNext(out TrackPiece next) || next.Anchor.y != end.Anchor.y)
        {
            problem = "No straight track fits to the end of this one.";
        }

        return problem == null ? end : (TrackPiece?)null;
    }
}
