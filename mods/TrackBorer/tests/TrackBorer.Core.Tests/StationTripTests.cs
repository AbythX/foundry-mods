using System;
using System.Collections.Generic;

using TrackBorer.Core.Jobs;

using Xunit;

namespace TrackBorer.Core.Tests;

public class StationTripTests
{
    /// <summary>A simple train with the acceleration and brakes of the engine, which gets every order late.</summary>
    [Theory]
    [InlineData(0, 3)]
    [InlineData(2, 3)]
    [InlineData(50, 0)]
    [InlineData(400, 3)]
    [InlineData(400, 5)]
    [InlineData(5000, 3)]
    public void StopsAtTheStation(double meters, int stepsOfDelay)
    {
        const double seconds = 1.0 / LayingJob.StepsPerSecond;
        var trip = new StationTrip(meters);
        var orders = new Queue<double>(new double[stepsOfDelay]);
        double speed = 0, fastest = 0;
        for (int i = 0; i < 5000 && trip.IsRunning; i++)
        {
            orders.Enqueue(trip.Next(meters, speed));
            double wanted = orders.Dequeue();
            speed = wanted > speed
                ? Math.Min(wanted, speed + (WorkingSpeed.Acceleration * seconds))
                : Math.Max(wanted, speed - (WorkingSpeed.Braking * seconds));
            meters -= speed * seconds;
            fastest = Math.Max(fastest, speed);
        }

        Assert.Equal(TripState.Arrived, trip.State);
        Assert.InRange(trip.Meters, -0.5, 0.5);
        Assert.InRange(fastest, 0, 48);
    }

    [Fact]
    public void GivesUpIfTheTrainDoesNotMove()
    {
        var trip = new StationTrip(100);
        for (int i = 0; i < 20 * LayingJob.StepsPerSecond; i++)
        {
            trip.Next(100, 0);
        }

        Assert.Equal(TripState.Stuck, trip.State);
    }

    [Fact]
    public void TellsIfItStoppedTooLate()
    {
        var trip = new StationTrip(1);
        trip.Next(-10, 5);
        Assert.True(trip.IsRunning);
        trip.Next(-12, 0);

        Assert.Equal(TripState.Missed, trip.State);
    }

    [Fact]
    public void EveryResultHasAText()
    {
        foreach (TripState state in Enum.GetValues<TripState>())
        {
            var trip = new StationTrip(10);
            trip.Stop(state);
            Assert.NotEmpty(TripText.Get(trip));
        }
    }
}
