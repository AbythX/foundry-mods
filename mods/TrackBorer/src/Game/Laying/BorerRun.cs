using System;
using System.Collections.Generic;

using TrackBorer.Core.Jobs;
using TrackBorer.Core.UseCases;
using TrackBorer.Game.World;

using UnityEngine;

namespace TrackBorer.Game.Laying;

/// <summary>Drives one engine while it lays track. Kept after it stopped, so that the player can let it continue.</summary>
internal sealed class BorerRun(Locomotive engine, TrackPiece end, LayingJob job, WorkingSpeed speed)
{
    /// <summary>An estimate of how long the game needs to create terrain.</summary>
    private const double SecondsToLoadAhead = 3;

    /// <summary>10,000 slots per meter, and 60 ticks per second.</summary>
    private const double SlotsPerTick = 10000 / 60.0;

    private readonly long _speed = (long)(speed.MetersPerSecond * SlotsPerTick);
    private readonly SpeedOrder _order = new();

    private TrackPiece _end = end;

    public LayingJob Job => job;

    public SavedJob Save(bool isGoingToStation)
    {
        Vector3 target = _end.End + (_end.Heading * (job.Remaining * LayingJob.MetersPerPiece));
        return new SavedJob(engine.VehicleId, target.x, target.y, target.z, job.IsRunning, isGoingToStation);
    }

    /// <summary>Call this <see cref="LayingJob.StepsPerSecond"/> times per second while the job runs.</summary>
    public void MakeStep()
    {
        if (!engine.TryGetState(out TrainVehiclePollingUpdateData state)
            || !engine.TryGetMetersTo(_end, out double meters) || !_end.TryGetNext(out TrackPiece next))
        {
            Stop(StopReason.TrainLost);
            return;
        }

        if (_order.IsOverruled(state.desiredSpeedInSlotsPerTick))
        {
            job.Stop(StopReason.Overruled); // Keeps the new speed.
            return;
        }

        double current = Math.Abs(state.speedInSlotsPerTick) / SlotsPerTick;
        if (job.Remaining > 0)
        {
            LoadAhead(next, current);
        }

        JobStep step = job.Next(meters, current, engine.HasPower);
        if (!job.IsRunning)
        {
            SendSpeed(0);
            return;
        }

        if (step.PiecesToLay > 0)
        {
            AbythXTrackBorerRpcs.SendLayTrack(engine.VehicleId, _end, step.PiecesToLay);
        }

        long wanted = step.ShouldDrive ? _speed : 0;
        if (_order.Order(wanted, state.desiredSpeedInSlotsPerTick))
        {
            SendSpeed(wanted);
        }
    }

    /// <summary>Runs during the tick, so it must not send anything.</summary>
    public void OnTrackTried(int laid, LayResult result)
    {
        for (int i = 0; i < laid && _end.TryGetNext(out TrackPiece next); i++)
        {
            _end = next;
        }

        job.OnResult(laid, result);
    }

    public void Stop(StopReason reason)
    {
        job.Stop(reason);

        // Always sent: an order to drive may still be on its way, and the current state does not show it.
        SendSpeed(0);
    }

    /// <summary>The space of the next piece, and the terrain that the train reaches soon.</summary>
    private static void LoadAhead(TrackPiece next, double speed)
    {
        AABB3D box = next.Box;
        box.enlargeInAllDirections(2);
        List<AABB3D> boxes = [box];
        double distance = Math.Max(Chunk.CHUNKSIZE_XZ, speed * SecondsToLoadAhead);
        for (int blocks = Chunk.CHUNKSIZE_XZ; blocks < distance + Chunk.CHUNKSIZE_XZ; blocks += Chunk.CHUNKSIZE_XZ)
        {
            Vector3 offset = next.Heading * blocks;
            boxes.Add(new AABB3D(
                box.x0 + Mathf.RoundToInt(offset.x), box.y0, box.z0 + Mathf.RoundToInt(offset.z), box.wx, box.wy, box.wz));
        }

        TerrainLoader.Load(boxes);
    }

    private void SendSpeed(long slotsPerTick) => engine.SendSpeed(slotsPerTick);
}
