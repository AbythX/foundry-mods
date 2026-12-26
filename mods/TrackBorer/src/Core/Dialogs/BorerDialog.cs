using System;
using System.Collections.Generic;
using System.Linq;

using TrackBorer.Core.Cargo;
using TrackBorer.Core.Jobs;
using TrackBorer.Core.Shared;

namespace TrackBorer.Core.Dialogs;

/// <summary>State and texts of the page on the screen in the cabin.</summary>
internal sealed class BorerDialog
{
    public const string Name = "Track Borer";
    public const string ScreenTitle = "TRACK BORER";
    public const string DriveLabel = "Drive";
    public const string LayTrackLabel = "Lay track";
    public const string StationLabel = "GO TO STATION";

    public const int ShortestDistance = LayingJob.MetersPerPiece;
    public const int LongestDistance = 9996;
    public const int DefaultDistance = 100;

    /// <summary>The space that the game needs for a track and the train on it is 4 m wide and 6 m high.</summary>
    private const int BlocksPerMeter = 4 * 6;

    public BorerDialog(int distance) => SetDistance(distance);

    /// <summary>In meters.</summary>
    public int Distance { get; private set; }

    public int Pieces => Distance / LayingJob.MetersPerPiece;

    public void SetDistance(int meters)
    {
        int limited = Math.Clamp(meters, ShortestDistance, LongestDistance);
        Distance = (limited + LayingJob.MetersPerPiece - 1) / LayingJob.MetersPerPiece * LayingJob.MetersPerPiece;
    }

    public void ChangeDistance(int meters) => SetDistance(Distance + meters);

    /// <param name="job">The current or last job of the train, or null.</param>
    public static bool CanResume(LayingJob job) => job is { IsRunning: false, Remaining: > 0 };

    /// <param name="job">The current or last job of the train, or null.</param>
    /// <param name="trip">The current or last way to a station since then, or null.</param>
    public static bool IsBusy(LayingJob job, StationTrip trip) => job is { IsRunning: true } || trip is { IsRunning: true };

    /// <inheritdoc cref="IsBusy"/>
    public static string GetStartLabel(LayingJob job, StationTrip trip) => IsBusy(job, trip) ? "STOP" : "START";

    public static string GetResumeLabel(LayingJob job) => CanResume(job) ? $"RESUME ({GetMeters(job)} m left)" : "RESUME";

    public string GetDistance() => $"Distance\n{Distance} m";

    /// <param name="job"><inheritdoc cref="IsBusy" path="/param[@name='job']"/></param>
    /// <param name="trip"><inheritdoc cref="IsBusy" path="/param[@name='trip']"/></param>
    /// <param name="problem">Why the last click on a button did nothing, or null.</param>
    public static string GetStatus(LayingJob job, StationTrip trip, string problem)
    {
        if (problem != null)
        {
            return problem;
        }

        if (trip != null)
        {
            return TripText.Get(trip) + (!trip.IsRunning && CanResume(job) ? $" {GetMeters(job)} m of track are left." : "");
        }

        return job switch
        {
            null => "Ready.",
            { IsRunning: true } => $"Laying track, {GetMeters(job)} m left.",
            _ => StopText.Get(job.StopReason, job.Remaining),
        };
    }

    /// <param name="wagons">In their order behind the engine.</param>
    /// <param name="track">The item for one piece of track.</param>
    /// <param name="rubble">A common kind of rubble. Different kinds need more slots, so the result is only a guide.</param>
    public static string GetSupplies(IReadOnlyList<IWagon> wagons, ulong track, ulong rubble)
    {
        if (wagons.Count == 0)
        {
            return "The train has no cargo wagon.";
        }

        var roles = new WagonRoles(wagons);
        long tracks = roles.ForTracks.Sum(wagon => (long)wagon.Count(track));
        long space = roles.ForRubble.Sum(wagon => (long)wagon.GetSpace(rubble));
        return (roles.AreSeparate ? "Train tracks in the first wagon" : "Train tracks") + $": {tracks}, enough for {tracks * LayingJob.MetersPerPiece} m\n"
            + (roles.AreSeparate ? "Space for rubble in the others" : "Space for rubble") + $": about {space / BlocksPerMeter} m of tunnel";
    }

    public static string GetSpeed(int kilometersPerHour) =>
        $"Speed: {new WorkingSpeed(kilometersPerHour).MetersPerSecond * 3.6:0} km/h, see the mod settings";

    private static int GetMeters(LayingJob job) => job.Remaining * LayingJob.MetersPerPiece;
}
