using TrackBorer.Core.Dialogs;
using TrackBorer.Core.Jobs;
using TrackBorer.Core.UseCases;

using Xunit;

namespace TrackBorer.Core.Tests;

public class BorerDialogTests
{
    private const ulong Track = 1;
    private const ulong Rubble = 2;

    [Theory]
    [InlineData(100, 100, 25)]
    [InlineData(101, 104, 26)]
    [InlineData(0, 4, 1)]
    [InlineData(-5, 4, 1)]
    [InlineData(9999, 9996, 2499)]
    public void RoundsTheDistanceUpToWholePieces(int entered, int distance, int pieces)
    {
        var dialog = new BorerDialog(entered);

        Assert.Equal((distance, pieces), (dialog.Distance, dialog.Pieces));
    }

    [Fact]
    public void StepsChangeTheDistance()
    {
        var dialog = new BorerDialog(100);
        dialog.ChangeDistance(20);
        dialog.ChangeDistance(-100);

        Assert.Equal(20, dialog.Distance);
    }

    [Fact]
    public void ShowsWhatTheTrainDoes()
    {
        var job = new LayingJob(10, new WorkingSpeed(WorkingSpeed.Default));

        Assert.Equal(("START", "Ready.", false), Describe(null));
        Assert.Equal(("STOP", "Laying track, 40 m left.", false), Describe(job));
        job.OnResult(4, LayResult.WagonsFull);
        Assert.Equal(("START", "No space left for the rubble. Unload it and resume. 24 m are left.", true), Describe(job));
        Assert.Equal("RESUME (24 m left)", BorerDialog.GetResumeLabel(job));
        Assert.Equal("Problem", BorerDialog.GetStatus(job, null, "Problem"));
    }

    [Fact]
    public void AFinishedJobCannotBeResumed()
    {
        var job = new LayingJob(1, new WorkingSpeed(WorkingSpeed.Default));
        job.OnResult(1, LayResult.Laid);
        job.Stop(StopReason.Finished);

        Assert.Equal(("START", "Finished: the distance is reached.", false), Describe(job));
    }

    [Fact]
    public void ShowsWhatTheWagonsAreFor()
    {
        FakeWagon first = new(1000);
        FakeWagon second = new(500);
        FakeWagon third = new(200);
        Assert.True(first.TryAdd(Track, 30));
        Assert.True(second.TryAdd(Track, 12));

        string supplies = BorerDialog.GetSupplies([first, second, third], Track, Rubble);
        string single = BorerDialog.GetSupplies([first], Track, Rubble);

        Assert.Contains("in the first wagon: 30, enough for 120 m", supplies);
        Assert.Contains($"in the others: about {(second.GetSpace(Rubble) + third.GetSpace(Rubble)) / 24} m", supplies);
        Assert.Contains("Train tracks: 30, enough for 120 m", single);
        Assert.Contains($"Space for rubble: about {first.GetSpace(Rubble) / 24} m", single);
    }

    [Fact]
    public void TellsIfThereIsNoWagon() => Assert.Contains("no cargo wagon", BorerDialog.GetSupplies([], Track, Rubble));

    [Fact]
    public void TheHelpNamesTheButtonOnTheScreen() =>
        Assert.All([BorerDialog.DriveLabel, BorerDialog.StationLabel],
            label => Assert.Contains(HelpPageText.Sections, section => section.Text.Contains(label)));

    [Fact]
    public void TheWayToTheStationCanBeStopped()
    {
        var job = new LayingJob(10, new WorkingSpeed(WorkingSpeed.Default));
        job.Stop(StopReason.NoTracks);
        var trip = new StationTrip(120);

        Assert.True(BorerDialog.IsBusy(job, trip));
        Assert.Equal("STOP", BorerDialog.GetStartLabel(job, trip));
        Assert.Equal("Driving back to the station, 120 m left.", BorerDialog.GetStatus(job, trip, null));

        trip.Next(0, 0);

        Assert.False(BorerDialog.IsBusy(job, trip));
        Assert.Equal("The train is at the station. 40 m of track are left.", BorerDialog.GetStatus(job, trip, null));
    }

    private static (string Start, string Status, bool CanResume) Describe(LayingJob job) =>
        (BorerDialog.GetStartLabel(job, null), BorerDialog.GetStatus(job, null, null), BorerDialog.CanResume(job));
}
