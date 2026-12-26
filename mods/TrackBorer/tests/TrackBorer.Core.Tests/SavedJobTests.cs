using System.Globalization;

using TrackBorer.Core.Jobs;

using Xunit;

namespace TrackBorer.Core.Tests;

public class SavedJobTests
{
    [Fact]
    public void ReadsWhatItWrote()
    {
        CultureInfo.CurrentCulture = new CultureInfo("de-DE");
        var jobs = SavedJob.Read(SavedJob.Write(
            [new SavedJob(ulong.MaxValue, -1000.5, 64, 7.25, isRunning: true), new SavedJob(7, 1, 2, 3, isRunning: false)]));

        Assert.Equal(2, jobs.Count);
        Assert.Equal((ulong.MaxValue, -1000.5, 64, 7.25, true),
            (jobs[0].VehicleId, jobs[0].X, jobs[0].Y, jobs[0].Z, jobs[0].IsRunning));
        Assert.Equal((7UL, false), (jobs[1].VehicleId, jobs[1].IsRunning));
    }

    /// <summary>The train drives backwards then, and nobody else would stop it.</summary>
    [Fact]
    public void RemembersTheWayToTheStation()
    {
        SavedJob job = Assert.Single(SavedJob.Read(SavedJob.Write([new SavedJob(7, 1, 2, 3, isRunning: false, isGoingToStation: true)])));

        Assert.Equal((false, true), (job.IsRunning, job.IsGoingToStation));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1")]
    [InlineData("2|1;2;3;4;1")]
    [InlineData("1|broken|1;2;3|a;2;3;4;1")]
    public void IgnoresWhatItDoesNotUnderstand(string text) => Assert.Empty(SavedJob.Read(text));

    [Fact]
    public void WritesNothingWithoutJobs() => Assert.Equal("", SavedJob.Write([]));

    [Theory]
    [InlineData(100, 64, 50, 25)]
    [InlineData(180, 64, 50, 5)]
    [InlineData(200, 64, 50, 0)]
    [InlineData(240, 64, 50, 0)]
    [InlineData(100, 64, 52, 0)]
    [InlineData(100, 60, 50, 0)]
    public void CountsWhatIsMissingStraightAhead(double endX, double endY, double endZ, int expected) =>
        Assert.Equal(expected, new SavedJob(1, 200, 64, 50, isRunning: true).GetRemaining(endX, endY, endZ, 1, 0));

    [Fact]
    public void WorksInEveryDirection() =>
        Assert.Equal(25, new SavedJob(1, 50, 64, -200, isRunning: true).GetRemaining(50, 64, -100, 0, -1));
}
