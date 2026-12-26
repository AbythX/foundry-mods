using System;

namespace TrackBorer.Core.Jobs;

internal enum TripState
{
    Driving,
    Arrived,
    Cancelled,

    /// <summary>Somebody changed the speed of the train.</summary>
    Overruled,

    /// <summary>The train does not move.</summary>
    Stuck,

    /// <summary>The train stopped too far behind the station.</summary>
    Missed,
    Failed,
}

/// <summary>
/// Drives a train back until its engine stands beside a station. Call <see cref="Next"/>
/// <see cref="LayingJob.StepsPerSecond"/> times per second.
/// </summary>
internal sealed class StationTrip(double meters)
{
    /// <summary>
    /// How exact the train has to stop. The arm of a loading station reaches 4.5 m to both sides, from the data of the building.
    /// </summary>
    public const double Tolerance = 3;

    private const double FullSpeed = 48;
    private const double SlowestSpeed = 1;

    /// <summary>At the slowest speed, the train needs about this much until it stands.</summary>
    private const double MetersToStop = 0.4;

    /// <summary>Less than the engine can do, so that late orders do not matter.</summary>
    private const double Braking = WorkingSpeed.Braking * 0.7;
    private const double ReactionSeconds = 0.5;

    private const double Standing = 0.01;
    private const int Patience = 15 * LayingJob.StepsPerSecond;

    private bool _isStopping;
    private int _stepsWithoutMoving;

    public TripState State { get; private set; }

    public bool IsRunning => State == TripState.Driving;

    /// <summary>What is left. Negative behind the station.</summary>
    public double Meters { get; private set; } = meters;

    /// <summary>Returns how fast the train should drive back, in meters per second.</summary>
    /// <param name="metersLeft">Negative behind the station.</param>
    /// <param name="currentSpeed">In meters per second, in any direction.</param>
    public double Next(double metersLeft, double currentSpeed)
    {
        Meters = metersLeft;
        if (!IsRunning)
        {
            return 0;
        }

        _isStopping |= metersLeft <= MetersToStop;
        if (_isStopping)
        {
            if (currentSpeed < Standing)
            {
                State = Math.Abs(metersLeft) <= Tolerance ? TripState.Arrived : TripState.Missed;
            }

            return 0;
        }

        _stepsWithoutMoving = currentSpeed < Standing ? _stepsWithoutMoving + 1 : 0;
        if (_stepsWithoutMoving > Patience)
        {
            State = TripState.Stuck;
            return 0;
        }

        // The speed from which it can still stop, in steps of 0.5 to save orders.
        double reaction = Braking * ReactionSeconds;
        double speed = Math.Sqrt((reaction * reaction) + (2 * Braking * metersLeft)) - reaction;
        return Math.Clamp(Math.Floor(speed * 2) / 2, SlowestSpeed, FullSpeed);
    }

    /// <summary>Keeps the first reason.</summary>
    public void Stop(TripState reason)
    {
        if (IsRunning)
        {
            State = reason;
        }
    }
}
