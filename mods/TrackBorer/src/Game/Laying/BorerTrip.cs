using System;

using TrackBorer.Core.Jobs;
using TrackBorer.Game.World;

using UnityEngine;

namespace TrackBorer.Game.Laying;

/// <summary>Drives one engine back to a station. Kept after it stopped, to show the result.</summary>
internal sealed class BorerTrip(Locomotive engine, StationStop stop, StationTrip trip)
{
    private const double SlotsPerTick = 10000 / 60.0;

    private readonly SpeedOrder _order = new();

    public StationTrip Trip => trip;

    /// <summary>Call this <see cref="LayingJob.StepsPerSecond"/> times per second while the trip runs.</summary>
    public void MakeStep()
    {
        if (!engine.TryGetState(out TrainVehiclePollingUpdateData state) || !engine.TryGetCenter(out Vector3 center, out _))
        {
            Stop(TripState.Failed);
            return;
        }

        if (_order.IsOverruled(state.desiredSpeedInSlotsPerTick))
        {
            trip.Stop(TripState.Overruled); // Keeps the new speed.
            return;
        }

        double speed = Math.Abs(state.speedInSlotsPerTick) / SlotsPerTick;
        long wanted = -(long)(trip.Next(stop.GetMeters(center), speed) * SlotsPerTick);
        if (!trip.IsRunning)
        {
            engine.SendSpeed(0);
            Dock();
            return;
        }

        if (_order.Order(wanted, state.desiredSpeedInSlotsPerTick))
        {
            engine.SendSpeed(wanted);
        }
    }

    public void Stop(TripState reason)
    {
        trip.Stop(reason);
        engine.SendSpeed(0);
    }

    /// <summary>The same as the button of the game that appears near a station.</summary>
    private void Dock()
    {
        bool canDock = TrainSystem.trainVehicle_canAutoDock(engine.VehicleId) == IOBool.iotrue;
        ModLog.Info($"Engine {engine.VehicleId} stopped {trip.Meters:0.00} m from station {stop.StationId}, can dock: {canDock}");
        if (trip.State == TripState.Arrived && canDock)
        {
            GameRoot.addLockstepEvent(new TrainSystem.RequestAutoDock(engine.VehicleId));
        }
    }
}
