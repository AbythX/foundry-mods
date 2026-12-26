using System.Collections.Generic;
using System.Linq;

using TrackBorer.Core.Dialogs;
using TrackBorer.Core.Jobs;
using TrackBorer.Core.UseCases;
using TrackBorer.Game.World;

using UnityEngine;

namespace TrackBorer.Game.Laying;

/// <summary>
/// All engines that lay track, or stopped before the end. Lives as long as the loaded world, and runs outside of the simulation.
/// </summary>
internal sealed class BorerJobs : MonoBehaviour
{
    /// <summary>After loading a savegame, the game needs a moment until all trains exist.</summary>
    private const float SecondsToRestore = 15;

    /// <summary>The last job of every engine.</summary>
    private readonly Dictionary<ulong, BorerRun> _runs = [];

    /// <summary>The last way to a station of every engine, until it lays track again.</summary>
    private readonly Dictionary<ulong, BorerTrip> _trips = [];

    /// <summary>From the savegame, and not continued yet.</summary>
    private readonly Dictionary<ulong, SavedJob> _waiting = [];

    private float _nextStep;
    private float _giveUp;

    /// <summary>Null while no world is open.</summary>
    public static BorerJobs Current { get; private set; }

    /// <summary>Called in every tick, so it has to be fast.</summary>
    public static void Attach()
    {
        if (Current == null)
        {
            GameRoot.getSingleton().gameObject.AddComponent<BorerJobs>();
        }
    }

    public static bool IsWorking(ulong vehicleId) =>
        Current != null && Current._runs.TryGetValue(vehicleId, out BorerRun run) && run.Job.IsRunning;

    /// <summary>The current or last job of the engine, or null.</summary>
    public LayingJob Find(ulong vehicleId) => _runs.TryGetValue(vehicleId, out BorerRun run) ? run.Job : null;

    /// <summary>The current or last way to a station since the last job, or null.</summary>
    public StationTrip FindTrip(ulong vehicleId) => _trips.TryGetValue(vehicleId, out BorerTrip trip) ? trip.Trip : null;

    /// <summary>Returns why it is not possible, or null. Not called Start, because Unity uses that name.</summary>
    public string StartJob(ulong vehicleId, int pieces) => StartJob(vehicleId, pieces, "started");

    /// <inheritdoc cref="StartJob(ulong, int)"/>
    public string ResumeJob(ulong vehicleId) =>
        BorerDialog.CanResume(Find(vehicleId)) ? StartJob(vehicleId, Find(vehicleId).Remaining, "resumed") : null;

    public string GoToStation(ulong vehicleId)
    {
        if (BorerDialog.IsBusy(Find(vehicleId), FindTrip(vehicleId)))
        {
            return null;
        }

        string problem = TryGoToStation(vehicleId);
        ModLog.Info($"Engine {vehicleId} to a station: " + (problem ?? $"{FindTrip(vehicleId).Meters:0} m"));
        return problem;
    }

    /// <summary>Stops everything that the engine does.</summary>
    public void StopJob(ulong vehicleId)
    {
        if (FindTrip(vehicleId) is { IsRunning: true })
        {
            _trips[vehicleId].Stop(TripState.Cancelled);
            ModLog.Info($"Engine {vehicleId} stopped by the player on the way to a station");
            Save();
        }

        if (IsWorking(vehicleId))
        {
            _runs[vehicleId].Stop(StopReason.Cancelled);
            ModLog.Info($"Engine {vehicleId} stopped by the player: {Find(vehicleId).Remaining} pieces left");
            Save();
        }
    }

    private void Awake()
    {
        Current = this;
        _giveUp = Time.time + SecondsToRestore;
        foreach (SavedJob job in SavedJob.Read(BorerSettings.Jobs.value))
        {
            _waiting[job.VehicleId] = job;
        }

        if (_waiting.Count > 0)
        {
            ModLog.Info($"The savegame has {_waiting.Count} jobs.");
        }
    }

    private void OnEnable() => AbythXTrackBorerRpcs.Finished += OnTrackTried;

    private void OnDisable() => AbythXTrackBorerRpcs.Finished -= OnTrackTried;

    private void OnDestroy()
    {
        if (Current == this)
        {
            Current = null;
        }
    }

    private void Update()
    {
        if (Time.time < _nextStep)
        {
            return;
        }

        _nextStep = Time.time + (1f / LayingJob.StepsPerSecond);
        if (_waiting.Count > 0 && !Safely.Run("Continuing the jobs of the savegame", RestoreJobs))
        {
            _waiting.Clear();
        }

        foreach ((ulong vehicleId, BorerRun run) in _runs.Where(entry => entry.Value.Job.IsRunning).ToArray())
        {
            if (!Safely.Run("Driving the train", run.MakeStep))
            {
                Safely.Run("Stopping the train", () => run.Stop(StopReason.Failed));
            }

            if (!run.Job.IsRunning)
            {
                Safely.Run("Finishing a job", () => OnStopped(vehicleId, StopText.Get(run.Job.StopReason, run.Job.Remaining)));
            }
        }

        foreach ((ulong vehicleId, BorerTrip trip) in _trips.Where(entry => entry.Value.Trip.IsRunning).ToArray())
        {
            if (!Safely.Run("Driving to the station", trip.MakeStep))
            {
                Safely.Run("Stopping the train", () => trip.Stop(TripState.Failed));
            }

            if (!trip.Trip.IsRunning)
            {
                Safely.Run("Finishing the way to the station", () => OnStopped(vehicleId, TripText.Get(trip.Trip)));
            }
        }
    }

    private void RestoreJobs()
    {
        foreach (SavedJob saved in _waiting.Values.ToArray())
        {
            var engine = new Locomotive(saved.VehicleId);
            string problem = "Only possible in single player.";
            if (!GameRoot.IsMultiplayerEnabled && engine.FindEndOfTrack(out problem) is TrackPiece end)
            {
                _waiting.Remove(saved.VehicleId);
                int remaining = saved.GetRemaining(end.End.x, end.End.y, end.End.z, end.Heading.x, end.Heading.z);
                ModLog.Info($"Engine {saved.VehicleId} from the savegame: {remaining} pieces left, running: {saved.IsRunning}");
                if (remaining > 0)
                {
                    BorerRun run = Add(engine, end, remaining);
                    if (!saved.IsRunning)
                    {
                        run.Job.Stop(StopReason.Cancelled);
                    }
                }
                else if (saved.IsRunning)
                {
                    engine.SendSpeed(0);
                }

                if (saved.IsGoingToStation && GoToStation(saved.VehicleId) != null)
                {
                    engine.SendSpeed(0);
                }

                Save();
            }
            else if (Time.time > _giveUp)
            {
                _waiting.Remove(saved.VehicleId);
                ModLog.Warning($"The job of engine {saved.VehicleId} cannot continue: {problem}");
                if ((saved.IsRunning || saved.IsGoingToStation) && engine.IsBorer)
                {
                    engine.SendSpeed(0); // It still has its last speed.
                }

                Save();
            }
        }
    }

    private string StartJob(ulong vehicleId, int pieces, string action)
    {
        string problem = TryStart(vehicleId, pieces);
        ModLog.Info($"Engine {vehicleId} {action}: " + (problem ?? $"{pieces} pieces at {BorerSettings.Speed.value} km/h"));
        return problem;
    }

    private string TryStart(ulong vehicleId, int pieces)
    {
        if (GameRoot.IsMultiplayerEnabled)
        {
            return "The Track Borer only works in single player for now.";
        }

        var engine = new Locomotive(vehicleId);
        if (engine.FindEndOfTrack(out string problem) is not TrackPiece end)
        {
            return problem;
        }

        _waiting.Remove(vehicleId);
        _trips.Remove(vehicleId);
        Add(engine, end, pieces);
        GameRoot.addLockstepEvent(new TrainSystem.SetTrainAutoDrive(engine.TrainId, enableAutoDrive: false));
        Save();
        return null;
    }

    private string TryGoToStation(ulong vehicleId)
    {
        if (GameRoot.IsMultiplayerEnabled)
        {
            return "The Track Borer only works in single player for now.";
        }

        var engine = new Locomotive(vehicleId);
        if (StationFinder.Find(engine, out string problem) is not StationStop stop || !engine.TryGetCenter(out Vector3 center, out _))
        {
            return problem ?? "The train was not found.";
        }

        _trips[vehicleId] = new BorerTrip(engine, stop, new StationTrip(stop.GetMeters(center)));
        GameRoot.addLockstepEvent(new TrainSystem.SetTrainAutoDrive(engine.TrainId, enableAutoDrive: false));
        GameRoot.addLockstepEvent(new TrainSystem.SetTrainDesiredSteering(vehicleId, 0, true)); // Straight over switches.
        Save();
        return null;
    }

    private BorerRun Add(Locomotive engine, TrackPiece end, int pieces)
    {
        var speed = new WorkingSpeed(BorerSettings.Speed.value);
        var run = new BorerRun(engine, end, new LayingJob(pieces, speed), speed);
        _runs[engine.VehicleId] = run;
        return run;
    }

    /// <summary>Runs during the tick, so it must not send anything.</summary>
    private void OnTrackTried(ulong vehicleId, int laid, LayResult result)
    {
        if (_runs.TryGetValue(vehicleId, out BorerRun run))
        {
            run.OnTrackTried(laid, result);
        }
    }

    private void OnStopped(ulong vehicleId, string message)
    {
        Save();
        ModLog.Info($"Engine {vehicleId}: {message}");
        NotificationManager_ResearchComplete.queueGenericNotification(
            0, 6, BorerDialog.Name, message, ItemTemplateManager.getItemTemplate(BorerEngine.Identifier).icon);
    }

    /// <summary>The planned end does not move while the train works, so this is only needed when a job starts or stops.</summary>
    private void Save()
    {
        List<SavedJob> jobs = [.. _waiting.Values];
        foreach (ulong vehicleId in _runs.Keys.Union(_trips.Keys))
        {
            bool isGoingToStation = FindTrip(vehicleId) is { IsRunning: true };
            if (_runs.TryGetValue(vehicleId, out BorerRun run) && run.Job.Remaining > 0)
            {
                jobs.Add(run.Save(isGoingToStation));
            }
            else if (isGoingToStation && new Locomotive(vehicleId).TryGetCenter(out Vector3 center, out _))
            {
                jobs.Add(new SavedJob(vehicleId, center.x, center.y, center.z, isRunning: false, isGoingToStation)); // No track is left.
            }
        }

        BorerSettings.SetJobs(SavedJob.Write(jobs));
    }
}
