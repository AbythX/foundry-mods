using TrackBorer.Core.UseCases;

using Xunit;

namespace TrackBorer.Core.Tests;

public class LayTrackTests
{
    [Fact]
    public void StoresTheRubbleAndUsesOneTrack()
    {
        FakeWagon wagon = WagonWithTracks(slots: 3);
        FakeSite site = new FakeSite().With(FakeSite.Stone, 90).With(FakeSite.Dirt, 5).With(0, 1);

        Assert.Equal(LayResult.Laid, LayTrack.Execute(site, [wagon]));

        Assert.True(site.IsDug && site.IsPlaced);
        Assert.Equal((9, 90, 5), (wagon.Count(FakeSite.Track), wagon.Count(FakeSite.Stone), wagon.Count(FakeSite.Dirt)));
    }

    [Fact]
    public void SplitsTheRubbleBetweenWagons()
    {
        FakeWagon tracks = WagonWithTracks(slots: 5), first = new(slots: 1, stackSize: 50), second = new(slots: 1, stackSize: 50);

        Assert.Equal(LayResult.Laid, LayTrack.Execute(new FakeSite().With(FakeSite.Stone, 96), [tracks, first, second]));

        Assert.Equal((9, 0), (tracks.Count(FakeSite.Track), tracks.Count(FakeSite.Stone)));
        Assert.Equal((50, 46), (first.Count(FakeSite.Stone), second.Count(FakeSite.Stone)));
    }

    [Fact]
    public void KeepsRubbleOutOfTheWagonForTracks()
    {
        FakeWagon tracks = WagonWithTracks(slots: 5);
        FakeSite site = new FakeSite().With(FakeSite.Stone, 96);

        Assert.Equal(LayResult.WagonsFull, LayTrack.Execute(site, [tracks, new FakeWagon(slots: 0)]));

        AssertUntouched(site, tracks);
    }

    [Fact]
    public void TakesTracksOnlyFromTheFirstWagon() =>
        Assert.Equal(LayResult.NoTracks, LayTrack.Execute(new FakeSite(), [new FakeWagon(5), WagonWithTracks(slots: 5)]));

    /// <summary>Both kinds fit alone, but there is only one free slot.</summary>
    [Fact]
    public void ChangesNothingIfTheRubbleDoesNotFit()
    {
        FakeWagon wagon = WagonWithTracks(slots: 2);
        FakeSite site = new FakeSite().With(FakeSite.Stone, 90).With(FakeSite.Dirt, 6);

        Assert.Equal(LayResult.WagonsFull, LayTrack.Execute(site, [wagon]));

        AssertUntouched(site, wagon);
    }

    [Fact]
    public void NeedsNoSpaceOnOpenLand() =>
        Assert.Equal(LayResult.Laid, LayTrack.Execute(new FakeSite(), [WagonWithTracks(slots: 1)]));

    [Fact]
    public void NeedsTracks()
    {
        Assert.Equal(LayResult.NoTracks, LayTrack.Execute(new FakeSite(), []));
        Assert.Equal(LayResult.NoTracks, LayTrack.Execute(new FakeSite(), [new FakeWagon(5)]));
    }

    [Fact]
    public void ChangesNothingIfThePlaceIsNotSuitable()
    {
        (FakeSite, LayResult)[] cases =
        [
            (new FakeSite { IsLoaded = false }, LayResult.NotLoaded),
            (new FakeSite { HasLiquidNearby = true }, LayResult.LiquidNearby),
            (new FakeSite { IsFree = false }, LayResult.Blocked),
            (new FakeSite().With(FakeSite.Stone, 50).With(0, 1, canDig: false), LayResult.Blocked),
        ];
        foreach ((FakeSite site, LayResult expected) in cases)
        {
            FakeWagon wagon = WagonWithTracks(slots: 5);

            Assert.Equal(expected, LayTrack.Execute(site, [wagon]));

            AssertUntouched(site, wagon);
        }
    }

    [Fact]
    public void KeepsTheTrackIfTheGameRefuses()
    {
        FakeWagon wagon = WagonWithTracks(slots: 2);

        Assert.Equal(LayResult.Failed, LayTrack.Execute(new FakeSite { AcceptsTrack = false }, [wagon]));

        Assert.Equal(10, wagon.Count(FakeSite.Track));
    }

    private static FakeWagon WagonWithTracks(int slots, int stackSize = 1000)
    {
        var wagon = new FakeWagon(slots, stackSize);
        Assert.True(wagon.TryAdd(FakeSite.Track, 10));
        return wagon;
    }

    private static void AssertUntouched(FakeSite site, FakeWagon wagon)
    {
        Assert.False(site.IsDug || site.IsPlaced);
        Assert.Equal((10, 0, 0), (wagon.Count(FakeSite.Track), wagon.Count(FakeSite.Stone), wagon.Count(FakeSite.Dirt)));
    }
}
