using System.Collections.Generic;

using TrackBorer.Core.Shared;

using UnityEngine;

namespace TrackBorer.Game.World;

/// <summary>The engine with the drill.</summary>
internal sealed class Locomotive(ulong vehicleId)
{
    private const double SlotsPerMeter = 10000;
    private const int MaxPiecesToTheEnd = 2000;

    public ulong VehicleId { get; } = vehicleId;

    public ulong TrainId => TrainVehicleGO.trainVehicle_getParentTrainId(VehicleId);

    public bool HasPower =>
        TrainSystem.train_getPowerState(TrainId, out IOBool isPowered, out _) == IOBool.iotrue && isPowered == IOBool.iotrue;

    /// <summary>False for other vehicles, and if the vehicle does not exist anymore. Only uses the synced game state.</summary>
    public bool IsBorer
    {
        get
        {
            TrainSystem.TrainVehicleInteropData vehicle = default;
            return TrainSystem.trainSystem_queryVehicleData(VehicleId, ref vehicle) == IOBool.iotrue
                && BorerEngine.IsBorer(ItemTemplateManager.getTrainVehicleTemplate(vehicle.templateId));
        }
    }

    /// <summary>In meters, with all wagons.</summary>
    public double TrainLength
    {
        get
        {
            TrainSystem.TrainQueryData train = default;
            ulong trainId = TrainId;
            TrainSystem.trainSystem_queryTrainData(trainId, ref train);
            long slots = 0;
            for (uint i = 0; i < train.vehicleCount; i++)
            {
                TrainSystem.TrainVehicleInteropData vehicle = default;
                if (TrainSystem.trainSystem_queryTrainVehicleData(trainId, i, ref vehicle) == IOBool.iotrue)
                {
                    slots += ItemTemplateManager.getTrainVehicleTemplate(vehicle.templateId).slotLength;
                }
            }

            return slots / SlotsPerMeter;
        }
    }

    /// <summary>The cargo wagons of the train, the one next to the engine first. The same order for every player.</summary>
    public static List<IWagon> GetWagons(ulong vehicleId)
    {
        List<IWagon> wagons = [];
        bool isEngineLast = false;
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
            if (TrainSystem.trainSystem_queryTrainVehicleData(trainId, i, ref vehicle) == IOBool.iofalse)
            {
                continue;
            }

            if (vehicle.id == vehicleId)
            {
                // The game may count from the other end of the train. The engine is at one of the ends while it works.
                isEngineLast = i > 0;
            }
            else if (ItemTemplateManager.getTrainVehicleTemplate(vehicle.templateId).vehicleType
                    == TrainVehicleTemplate.TrainVehicleType.CargoWagon
                && TrainSystem.trainVehicle_getVehicleInventoryAccessors(vehicle.id, 0, ref inventoryId) == IOBool.iotrue)
            {
                wagons.Add(new WagonAdapter(inventoryId));
            }
        }

        if (isEngineLast)
        {
            wagons.Reverse();
        }

        return wagons;
    }

    /// <summary>Not during a tick.</summary>
    public void SendSpeed(long slotsPerTick) =>
        GameRoot.addLockstepEvent(new TrainSystem.SetTrainDesiredSpeed(VehicleId, slotsPerTick, true));

    public bool TryGetState(out TrainVehiclePollingUpdateData state)
    {
        state = default;
        return TrainVehicleGO.trainVehicle_queryPollingData(VehicleId, ref state, IOBool.iotrue) == IOBool.iotrue;
    }

    /// <summary>The track below the front of the engine, and the direction of the engine. Returns null and the reason if there is none.</summary>
    public unsafe TrackPiece? FindTrackBelow(out Vector3 heading, out string problem)
    {
        heading = default;
        problem = null;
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
        heading = (vehicle.bogiesGO[0].transform.position - vehicle.bogiesGO[1].transform.position).normalized;
        // The compiler does not index the fixed buffers of this type, and Rider does not know their first element. Both accept a cast.
        int* anchors = (int*)&position.bogieTrackAnchoredPos;
        TrainTrackTemplate template = ItemTemplateManager.getTrainTrackTemplate(*(ulong*)&position.bogieTrackTemplateId);
        var anchor = new v3i(anchors[0], anchors[1], anchors[2]);
        var piece = new TrackPiece(template, anchor, *(byte*)&position.bogieTrackOrientationY, leavesAtFront: true);
        if (Vector3.Dot(piece.Heading, heading) < 0)
        {
            piece = new TrackPiece(template, anchor, piece.Orientation, leavesAtFront: false);
        }

        if (piece.FindEntity() == 0)
        {
            problem = "The track below the train was not found.";
            return null;
        }

        return piece;
    }

    /// <summary>
    /// Follows the track in front of the engine to its end. Returns null and the reason if the train cannot start there.
    /// </summary>
    public TrackPiece? FindEndOfTrack(out string problem)
    {
        if (FindTrackBelow(out Vector3 heading, out problem) is not TrackPiece piece)
        {
            return null;
        }

        ulong id = piece.FindEntity();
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
        if (!TryGetCenter(out Vector3 center, out double length))
        {
            return false;
        }

        meters = Vector3.Dot(end.End - center, end.Heading) - (length / 2);
        return true;
    }

    /// <param name="center">Of the engine, in the coordinates of the world.</param>
    /// <param name="length">Of the engine, in meters.</param>
    public bool TryGetCenter(out Vector3 center, out double length)
    {
        center = default;
        length = 0;
        TrainVehiclePositionData position = default;
        TrainSystem.TrainVehicleInteropData vehicle = default;
        if (TrainSystem.trainSystem_queryVehicleData(VehicleId, ref vehicle) == IOBool.iofalse
            || TrainVehicleGO.trainVehicle_queryPositionData(VehicleId, ref position) == IOBool.iofalse)
        {
            return false;
        }

        TrainVehicleTemplate template = ItemTemplateManager.getTrainVehicleTemplate(vehicle.templateId);
        if (!TrainVehicleGO.tryGetCenterFromPositionData(template, ref position, out Vector3 displayed))
        {
            return false;
        }

        center = WorldOriginRebasingSystem.UnityToNative(in displayed);
        length = template.slotLength / SlotsPerMeter;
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
