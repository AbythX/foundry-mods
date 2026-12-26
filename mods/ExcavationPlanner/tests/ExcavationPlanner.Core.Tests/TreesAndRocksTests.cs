using ExcavationPlanner.Core.Dialogs;
using ExcavationPlanner.Core.Shared;
using ExcavationPlanner.Core.Terrain;

using Xunit;

namespace ExcavationPlanner.Core.Tests;

/// <summary>A forest whose floor is below the baseline, so there is nothing to dig.</summary>
public class TreesAndRocksTests
{
    private const string Count = "Trees and rocks above the baseline: ";

    private readonly FakeGame _game = new() { PlayerGroundY = 50 };
    private readonly FakeSettings _settings = new();

    public TreesAndRocksTests() => _game.Terrain.LoadAll(surfaceY: 45);

    private AreaDialog OpenWithChunk(int x, int z)
    {
        var dialog = new AreaDialog(_game, _settings);
        dialog.Toggle(new ChunkPos(x, z));
        return dialog;
    }

    [Theory]
    [InlineData(46, 50, false)]
    [InlineData(46, 51, true)]
    [InlineData(51, 51, true)]
    public void OnlyWhatReachesAboveTheBaselineIsInTheWay(int minY, int maxY, bool isInTheWay)
    {
        _game.TreesAndRocks[7] = Make.Box(3, minY, 3, 4, maxY, 4);

        Assert.Equal(isInTheWay, OpenWithChunk(0, 0).Content.Summary.Contains(Count + "1"));
    }

    [Fact]
    public void HarvestNeedsASecondClickAndWorksWithoutAnythingToDig()
    {
        _settings.AllowDelete = false;
        _game.TreesAndRocks[7] = Make.Box(3, 46, 3, 4, 60, 4);
        AreaDialog dialog = OpenWithChunk(0, 0);

        dialog.Harvest();
        Assert.Empty(_game.Harvested);
        Assert.Equal("Really harvest?", dialog.Content.HarvestLabel);
        Assert.Contains("This harvests 1 tree or rock", dialog.Content.Summary);

        dialog.Harvest();
        dialog.Harvest();
        Assert.Equal(new ulong[] { 7 }, _game.Harvested);
        Assert.Equal(("Harvested", false), (dialog.Content.HarvestLabel, dialog.Content.CanHarvest));
        Assert.Empty(_game.DeletedTreesAndRocks);
        Assert.Empty(_game.SentAreas);
    }

    [Fact]
    public void MarkNeverRemovesTreesAndRocks()
    {
        _game.TreesAndRocks[7] = Make.Box(3, 46, 3, 4, 60, 4);
        AreaDialog dialog = OpenWithChunk(0, 0);
        dialog.ChangeBaseline(-10);

        dialog.Mark();

        Assert.Single(_game.SentAreas);
        Assert.Empty(_game.Harvested);
        Assert.Empty(_game.DeletedTreesAndRocks);
    }

    [Fact]
    public void ConfirmationsDoNotMixUpHarvestAndDelete()
    {
        _game.TreesAndRocks[7] = Make.Box(3, 46, 3, 4, 60, 4);
        AreaDialog dialog = OpenWithChunk(0, 0);

        dialog.Harvest();
        dialog.Delete();
        dialog.Harvest();

        Assert.Empty(_game.Harvested);
        Assert.Empty(_game.DeletedTreesAndRocks);
    }

    [Fact]
    public void NothingToHarvest()
    {
        AreaDialog dialog = OpenWithChunk(0, 0);

        dialog.Harvest();
        dialog.Harvest();

        Assert.Contains("No trees or rocks", dialog.Content.Summary);
        Assert.Empty(_game.Harvested);
    }

    [Fact]
    public void ATreeInTwoChunksCountsOnce()
    {
        _game.TreesAndRocks[7] = Make.Box(31, 46, 3, 33, 60, 4);
        AreaDialog dialog = OpenWithChunk(0, 0);
        dialog.Toggle(new ChunkPos(1, 0));

        Assert.Contains(Count + "1", dialog.Content.Summary);
        dialog.Harvest();
        dialog.Harvest();

        Assert.Equal(new ulong[] { 7 }, _game.Harvested);
    }

    [Fact]
    public void TheCountFollowsTheBaseline()
    {
        _game.TreesAndRocks[7] = Make.Box(3, 46, 3, 4, 52, 4);
        _game.TreesAndRocks[8] = Make.Box(8, 46, 8, 9, 48, 9);
        AreaDialog dialog = OpenWithChunk(0, 0);
        Assert.Contains(Count + "1", dialog.Content.Summary);

        dialog.ChangeBaseline(5);
        Assert.DoesNotContain(Count, dialog.Content.Summary);

        dialog.ChangeBaseline(-5);
        Assert.Contains(Count + "1", dialog.Content.Summary);

        dialog.ChangeBaseline(-3);
        Assert.Contains(Count + "2", dialog.Content.Summary);
    }

    [Fact]
    public void AFullInventoryStopsAndCanBeContinued()
    {
        _game.TreesAndRocks[7] = Make.Box(3, 46, 3, 4, 60, 4);
        AreaDialog dialog = OpenWithChunk(0, 0);
        _game.Progress = new WorkProgress(1);
        dialog.Harvest();
        dialog.Harvest();
        Assert.Equal("Harvesting 0%", dialog.Content.HarvestLabel);

        _game.Progress.StopWithFullInventory();
        Assert.True(dialog.UpdateProgress());

        Assert.Contains("inventory is full", dialog.Content.Summary);
        Assert.True(dialog.Content.CanHarvest);
        Assert.False(dialog.Content.ShowCancel);
    }

    [Fact]
    public void DeleteRemovesThemAlsoWithoutAnythingToDig()
    {
        _game.TreesAndRocks[7] = Make.Box(3, 46, 3, 4, 60, 4);
        AreaDialog dialog = OpenWithChunk(0, 0);

        dialog.Delete();
        Assert.Contains("This deletes 1 tree or rock for good.", dialog.Content.Summary);
        Assert.Empty(_game.DeletedTreesAndRocks);
        dialog.Delete();

        Assert.Equal(new ulong[] { 7 }, _game.DeletedTreesAndRocks);
        Assert.Empty(_game.Deleted);
        Assert.Empty(_game.Harvested);
    }

    [Fact]
    public void ChunksNextToUnexploredTerrainAreSkipped()
    {
        _game.TreesAndRocks[7] = Make.Box(130, 46, 3, 131, 60, 4);
        AreaDialog dialog = OpenWithChunk(4, 0); // Chunk 5 does not exist

        dialog.Harvest();
        dialog.Harvest();
        dialog.Delete();
        dialog.Delete();

        Assert.Empty(_game.Harvested);
        Assert.Empty(_game.DeletedTreesAndRocks);
    }
}
