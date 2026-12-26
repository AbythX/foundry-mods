using System;
using System.Collections.Generic;

using TrackBorer.Core.Jobs;
using TrackBorer.Core.UseCases;

using Xunit;

namespace TrackBorer.Core.Tests;

public class LayingJobTests
{
    private const double PieceLength = 4;

    private static readonly WorkingSpeed Slow = new(WorkingSpeed.Slowest);

    /// <summary>
    /// A train that starts right at the end of the track, brakes like the engine of the game, and gets orders and track late.
    /// </summary>
    [Theory]
    [InlineData(WorkingSpeed.Slowest)]
    [InlineData(10)]
    [InlineData(WorkingSpeed.Default)]
    [InlineData(50)]
    [InlineData(100)]
    [InlineData(WorkingSpeed.Fastest)]
    public void LaysTheWholeDistanceWithoutSlowingDownOrReachingTheEnd(int kilometersPerHour)
    {
        const double speedUpPerStep = WorkingSpeed.Acceleration / LayingJob.StepsPerSecond;
        const double brakingPerStep = WorkingSpeed.Braking / LayingJob.StepsPerSecond;
        const int delay = 3;
        var speed = new WorkingSpeed(kilometersPerHour);
        var job = new LayingJob(500, speed);
        var orders = new Queue<JobStep>(new JobStep[delay]);
        double track = 1;
        double current = 0;
        bool wasFast = false;
        while (job.IsRunning || current > 0)
        {
            orders.Enqueue(job.Next(track, current, hasPower: true));
            JobStep order = orders.Dequeue();
            if (order.PiecesToLay > 0)
            {
                job.OnResult(order.PiecesToLay, LayResult.Laid);
                track += order.PiecesToLay * PieceLength;
            }

            current = order.ShouldDrive
                ? Math.Min(speed.MetersPerSecond, current + speedUpPerStep)
                : Math.Max(0, current - brakingPerStep);
            track -= current / LayingJob.StepsPerSecond;
            wasFast |= current == speed.MetersPerSecond;
            Assert.True(track >= 1);
            Assert.True(!wasFast || job.Remaining == 0 || current == speed.MetersPerSecond);
        }

        Assert.Equal((StopReason.Finished, 0, true), (job.StopReason, job.Remaining, wasFast));
    }

    /// <summary>It would look wrong if a slow train had a long finished tunnel in front of its drill.</summary>
    [Theory]
    [InlineData(WorkingSpeed.Slowest, 9)]
    [InlineData(WorkingSpeed.Default, 15.5)]
    public void ASlowTrainDigsCloseToItsFront(int kilometersPerHour, double mostMeters)
    {
        var speed = new WorkingSpeed(kilometersPerHour);

        Assert.InRange(speed.GetWantedMeters(speed.MetersPerSecond) + PieceLength, 0, mostMeters);
    }

    /// <summary>The game loads 0 if it cannot read the stored value.</summary>
    [Theory]
    [InlineData(0, WorkingSpeed.Slowest)]
    [InlineData(500, WorkingSpeed.Fastest)]
    public void LimitsTheSpeed(int stored, int used) =>
        Assert.Equal(new WorkingSpeed(used).MetersPerSecond, new WorkingSpeed(stored).MetersPerSecond);

    [Fact]
    public void WaitsForTheResultBeforeTheNextPiece()
    {
        var job = new LayingJob(5, Slow);

        Assert.NotEqual(0, job.Next(3, 0, hasPower: true).PiecesToLay);
        Assert.Equal(0, job.Next(3, 0, hasPower: true).PiecesToLay);
        job.OnResult(1, LayResult.Laid);
        Assert.NotEqual(0, job.Next(3, 0, hasPower: true).PiecesToLay);
    }

    [Fact]
    public void LaysOnlyWhatIsLeft() => Assert.Equal(2, new LayingJob(2, new WorkingSpeed(100)).Next(5, 20, hasPower: true).PiecesToLay);

    [Fact]
    public void CountsPiecesThatWereLaidBeforeAnObstacle()
    {
        var job = new LayingJob(5, Slow);
        job.Next(1, 0, hasPower: true);

        job.OnResult(2, LayResult.Blocked);

        Assert.Equal((3, StopReason.Blocked), (job.Remaining, job.StopReason));
    }

    /// <summary>100 m are too short for full speed, but the train must still start and arrive.</summary>
    [Fact]
    public void StartsWithLittleTrackEvenIfTheSpeedIsHigh() =>
        Assert.True(new LayingJob(25, new WorkingSpeed(WorkingSpeed.Fastest)).Next(12, 0, hasPower: true).ShouldDrive);

    [Fact]
    public void DoesNotLayFarAhead() => Assert.Equal(0, new LayingJob(5, Slow).Next(20, 0, hasPower: true).PiecesToLay);

    [Theory]
    [InlineData(LayResult.NoTracks, StopReason.NoTracks)]
    [InlineData(LayResult.LiquidNearby, StopReason.LiquidNearby)]
    [InlineData(LayResult.Blocked, StopReason.Blocked)]
    [InlineData(LayResult.WagonsFull, StopReason.WagonsFull)]
    [InlineData(LayResult.Failed, StopReason.Failed)]
    internal void StopsIfAPieceIsNotPossible(LayResult result, StopReason expected)
    {
        var job = new LayingJob(5, Slow);
        job.Next(8, 0, hasPower: true);

        job.OnResult(0, result);

        Assert.Equal(expected, job.StopReason);
        Assert.False(job.Next(8, 0, hasPower: true).ShouldDrive);
    }

    [Fact]
    public void WaitsForTerrainButNotForever()
    {
        var job = new LayingJob(5, Slow);
        int seconds = 0;
        for (; job.IsRunning && seconds < 1000; seconds++)
        {
            for (int i = 0; i < LayingJob.StepsPerSecond; i++)
            {
                job.Next(3, 0, hasPower: true);
                job.OnResult(0, LayResult.NotLoaded);
            }
        }

        Assert.Equal(StopReason.TerrainNotLoaded, job.StopReason);
        Assert.InRange(seconds, 30, 32);
    }

    [Fact]
    public void ToleratesAShortTimeWithoutPower()
    {
        var job = new LayingJob(5, Slow);
        for (int i = 0; i < 2 * LayingJob.StepsPerSecond; i++)
        {
            job.Next(20, 0, hasPower: false);
        }

        Assert.True(job.IsRunning);
        for (int i = 0; i < 2 * LayingJob.StepsPerSecond; i++)
        {
            job.Next(20, 0, hasPower: false);
        }

        Assert.Equal(StopReason.NoPower, job.StopReason);
    }

    [Fact]
    public void CountsPiecesThatArriveAfterTheStop()
    {
        var job = new LayingJob(5, Slow);
        job.Next(1, 0, hasPower: true);
        job.Stop(StopReason.Cancelled);

        job.OnResult(2, LayResult.Laid);

        Assert.Equal((3, StopReason.Cancelled), (job.Remaining, job.StopReason));
    }

    [Fact]
    public void KeepsTheFirstReason()
    {
        var job = new LayingJob(5, Slow);
        job.Stop(StopReason.Cancelled);
        job.OnResult(0, LayResult.Blocked);

        Assert.Equal(StopReason.Cancelled, job.StopReason);
    }
}
