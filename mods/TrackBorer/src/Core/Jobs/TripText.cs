using System;

namespace TrackBorer.Core.Jobs;

/// <summary>What the player reads about the way to a station.</summary>
internal static class TripText
{
    public static string Get(StationTrip trip) => trip.State switch
    {
        TripState.Driving => $"Driving back to the station, {Math.Max(0, trip.Meters):0} m left.",
        TripState.Arrived => "The train is at the station.",
        TripState.Cancelled => "Stopped on the way to the station.",
        TripState.Overruled => "The way to the station was stopped, because the speed of the train was changed.",
        TripState.Stuck => "The train cannot drive to the station. Something may be in the way.",
        TripState.Missed => "The train could not stop at the station.",
        _ => "The way to the station failed. The log of the game has details.",
    };
}
