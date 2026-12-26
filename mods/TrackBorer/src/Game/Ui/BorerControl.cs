using System;
using System.Collections.Generic;

using TrackBorer.Core.Jobs;
using TrackBorer.Core.UseCases;
using TrackBorer.Game.Laying;
using TrackBorer.Game.World;

using UnityEngine;

namespace TrackBorer.Game.Ui;

/// <summary>
/// Starts and stops the nearest train with a key, and drives it. Lives as long as the loaded world.
/// The key and the fixed distance are only for the prototype.
/// </summary>
internal sealed class BorerControl : MonoBehaviour
{
    /// <summary>Not a letter: the game reacts to those even if Ctrl or Shift is pressed too. F8 and F9 are taken.</summary>
    private const KeyCode Key = KeyCode.F11;

    private const string Title = "Track Borer";
    private const float MaxDistanceToTrain = 30;
    private const int PiecesPerJob = 25;
    private const int PiecesPerLongJob = 250;

    /// <summary>An estimate of how long the game needs to create terrain.</summary>
    private const double SecondsToLoadAhead = 3;

    /// <summary>10,000 slots per meter, and 60 ticks per second.</summary>
    private const double SlotsPerTick = 10000 / 60.0;

    private LayingJob _job;
    private Locomotive _engine;
    private TrackPiece _end;
    private long _speed;
    private float _nextStep;

    public static void Attach()
    {
        GameObject owner = GameRoot.getSingleton().gameObject;
        if (!owner.TryGetComponent(out BorerControl _))
        {
            owner.AddComponent<BorerControl>();
            ModLog.Info($"Ready. Press {Key} next to an engine.");
        }
    }

    private void OnEnable() => AbythXTrackBorerRpcs.Finished += OnTrackTried;

    private void OnDisable() => AbythXTrackBorerRpcs.Finished -= OnTrackTried;

    private void Update()
    {
        if (!Safely.Run("Driving the train", UpdateJob))
        {
            Safely.Run("Stopping the train", () => End(StopReason.Failed));
        }
    }

    private void UpdateJob()
    {
        if (Input.GetKeyDown(Key))
        {
            bool isWindowOpen = GlobalStateManager.checkIfCursorIsRequired();
            ModLog.Info($"{Key} pressed, window open: {isWindowOpen}");
            if (_job != null)
            {
                End(StopReason.Cancelled);
                return;
            }

            if (!isWindowOpen)
            {
                StartJob(Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? PiecesPerLongJob : PiecesPerJob);
            }
        }

        if (_job != null && Time.time >= _nextStep)
        {
            _nextStep = Time.time + (1f / LayingJob.StepsPerSecond);
            MakeStep();
        }
    }

    private void StartJob(int pieces)
    {
        if (GameRoot.IsMultiplayerEnabled)
        {
            Show("The prototype only works in single player.");
            return;
        }

        Vector3 player = GameRoot.getClientRenderCharacter().transform.position;
        var engine = Locomotive.FindNearest(player, MaxDistanceToTrain);
        if (engine == null)
        {
            Show("There is no train engine nearby.");
            return;
        }

        if (engine.FindEndOfTrack(out string problem) is not TrackPiece end)
        {
            Show(problem);
            return;
        }

        var speed = new WorkingSpeed(BorerSettings.Speed.value);
        _speed = (long)(speed.MetersPerSecond * SlotsPerTick);
        (_engine, _end, _job) = (engine, end, new LayingJob(pieces, speed));
        GameRoot.addLockstepEvent(new TrainSystem.SetTrainAutoDrive(engine.TrainId, enableAutoDrive: false));
        Show($"Laying {pieces} pieces of track at {speed.MetersPerSecond * 3.6:0} km/h.");
    }

    private void MakeStep()
    {
        if (!_engine.TryGetState(out TrainVehiclePollingUpdateData state)
            || !_engine.TryGetMetersTo(_end, out double meters) || !_end.TryGetNext(out TrackPiece next))
        {
            End(StopReason.TrainLost);
            return;
        }

        double speed = Math.Abs(state.speedInSlotsPerTick) / SlotsPerTick;
        if (_job.Remaining > 0)
        {
            LoadAhead(next, speed);
        }

        JobStep step = _job.Next(meters, speed, _engine.HasPower);
        if (!_job.IsRunning)
        {
            End(_job.StopReason);
            return;
        }

        if (step.PiecesToLay > 0)
        {
            LogProgress(meters, state, step.PiecesToLay);
            AbythXTrackBorerRpcs.SendLayTrack(_engine.VehicleId, _end, step.PiecesToLay);
        }

        SetSpeed(state, step.ShouldDrive ? _speed : 0);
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

    /// <summary>Runs during the tick, so it must not send anything.</summary>
    private void OnTrackTried(int laid, LayResult result)
    {
        if (_job == null)
        {
            return;
        }

        for (int i = 0; i < laid && _end.TryGetNext(out TrackPiece next); i++)
        {
            _end = next;
        }

        _job.OnResult(laid, result);
    }

    private void End(StopReason reason)
    {
        if (_job == null)
        {
            return;
        }

        int remaining = _job.Remaining;
        Locomotive engine = _engine;
        (_job, _engine) = (null, null);
        Show(StopText.Get(reason) + (remaining > 0 ? $" {remaining} pieces are left." : ""));

        // Always sent: an order to drive may still be on its way, and the current state does not show it.
        SendSpeed(engine, 0);
    }

    private void SetSpeed(TrainVehiclePollingUpdateData state, long speed)
    {
        if (state.desiredSpeedInSlotsPerTick != speed)
        {
            SendSpeed(_engine, speed);
        }
    }

    private static void SendSpeed(Locomotive engine, long speed) =>
        GameRoot.addLockstepEvent(new TrainSystem.SetTrainDesiredSpeed(engine.VehicleId, speed, true));

    /// <summary>Answers the open questions of the prototype: does new track get power, and how close does the train get?</summary>
    private void LogProgress(double meters, TrainVehiclePollingUpdateData state, int pieces)
    {
        byte power = 0;
        long satisfaction = 0;
        ulong track = _end.FindEntity();
        bool isKnown = track != 0 && TrainTracksGO.trainTracks_getPowerState(track, out power, out satisfaction) == IOBool.iotrue;
        ModLog.Info($"{_job.Remaining} pieces left, laying {pieces}, {meters:0.0} m of track ahead, speed {state.speedInSlotsPerTick}, train has power: "
            + $"{_engine.HasPower}, last track at {_end.Anchor.x}, {_end.Anchor.y}, {_end.Anchor.z}: "
            + (isKnown ? $"power state {power}, satisfaction {satisfaction}" : "not found"));
    }

    private static void Show(string message)
    {
        ModLog.Info(message);
        NotificationManager_ResearchComplete.queueGenericNotification(0, 6, Title, message, FindIcon());
    }

    private static Sprite FindIcon()
    {
        foreach (TrainTrackTemplate template in ItemTemplateManager.getAllTrainTrackTemplates().Values)
        {
            return template.parentItemTemplate.icon;
        }

        return null;
    }
}
