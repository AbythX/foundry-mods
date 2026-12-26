using System;

namespace TrackBorer.Core.Jobs;

/// <summary>
/// How fast the train drives while it lays track, and how much track it needs in front of it for that. The need depends on its
/// speed at that moment: a train at full speed needs more than 300 m to stop, but one that starts only needs a few.
/// </summary>
internal readonly struct WorkingSpeed(int kilometersPerHour)
{
    public const int Slowest = 5;

    /// <summary>The limit of the engine and the cargo wagon is 8,000 slots per tick: 48 m/s, or 172.8 km/h.</summary>
    public const int Fastest = 173;

    public const int Default = 15;

    /// <summary>From the data of the engine: 40 and 50 slots per tick every 5 ticks, with 10,000 slots per meter and 60 ticks per second.</summary>
    public const double Acceleration = 2.88;
    public const double Braking = 3.6;

    private const double LimitOfTheEngine = 48;

    /// <summary>Stays free when the train stops.</summary>
    private const double Reserve = 2;

    /// <summary>Until the train reacts. An estimate: the order to brake takes some ticks to arrive.</summary>
    private const double ReactionSeconds = 0.5;

    /// <summary>
    /// How much earlier the track is ordered than it is needed. Short while the train is slow, so that the tunnel ends close to
    /// the drill: one second, and two at the limit of the engine.
    /// </summary>
    private const double ShortestLead = 2;

    /// <summary>Limited, because the stored setting can have any value.</summary>
    public double MetersPerSecond { get; } =
        Math.Min(LimitOfTheEngine, Math.Clamp(kilometersPerHour, Slowest, Fastest) / 3.6);

    /// <summary>Do not drive closer to the end of the track than this.</summary>
    public double GetMinimumMeters(double currentSpeed)
    {
        // It may still get faster until it reacts.
        double speed = Math.Max(currentSpeed, Math.Min(MetersPerSecond, currentSpeed + (Acceleration * ReactionSeconds)));
        return Reserve + (speed * ReactionSeconds) + (speed * speed / (2 * Braking));
    }

    /// <summary>Lay more track if there is less than this in front of the train.</summary>
    public double GetWantedMeters(double currentSpeed) =>
        GetMinimumMeters(currentSpeed) + Math.Max(ShortestLead, currentSpeed * (1 + (currentSpeed / LimitOfTheEngine)));
}
