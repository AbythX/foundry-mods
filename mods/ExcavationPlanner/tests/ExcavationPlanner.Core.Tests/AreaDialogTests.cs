using ExcavationPlanner.Core.Dialogs;
using ExcavationPlanner.Core.Shared;
using ExcavationPlanner.Core.Terrain;

using Xunit;

namespace ExcavationPlanner.Core.Tests;

public class AreaDialogTests
{
    private const int Layer = 32 * 32;

    private readonly FakeGame _game = new();

    public AreaDialogTests() => _game.Terrain.LoadAll(surfaceY: 100);

    private readonly FakeSettings _settings = new();

    private AreaDialog Open() => new(_game, _settings);

    private static ChunkPos At(int x, int z) => new(x, z);

    [Fact]
    public void StartsAtTheGroundBelowThePlayer()
    {
        AreaDialog dialog = Open();

        Assert.Equal(50, dialog.Content.BaselineY);
        Assert.Contains("Drag over the map", dialog.Content.Summary);
    }

    [Fact]
    public void DragInAnyDirectionSelectsTheRectangle()
    {
        AreaDialog dialog = Open();

        dialog.Add(At(1, 0), At(-1, -1));

        Assert.Equal(
            new[] { At(-1, -1), At(0, -1), At(1, -1), At(-1, 0), At(0, 0), At(1, 0) }, dialog.Content.SelectedChunks);
        Assert.Contains("6 chunks", dialog.Content.Summary);
        Assert.Contains($"Blocks to dig: {6 * 50 * Layer:N0}", dialog.Content.Summary);
    }

    [Fact]
    public void RemoveAndToggleChangeTheSelection()
    {
        AreaDialog dialog = Open();
        dialog.Add(At(0, 0), At(2, 0));

        dialog.Remove(At(2, 1), At(1, -1));
        dialog.Toggle(At(0, 0));
        dialog.Toggle(At(3, 3));

        Assert.Equal(new[] { At(3, 3) }, dialog.Content.SelectedChunks);
    }

    [Fact]
    public void TooManyChunksAreRejectedAsAWhole()
    {
        AreaDialog dialog = Open();
        dialog.Add(At(0, 0), At(15, 15));
        Assert.Equal(256, dialog.Content.SelectedChunks.Count);

        dialog.Add(At(0, 0), At(16, 0));

        Assert.Equal(256, dialog.Content.SelectedChunks.Count);
        Assert.Contains("up to 256 chunks", dialog.Content.Summary);
    }

    [Fact]
    public void TheLimitCanBeRaised()
    {
        _settings.MaxAreaChunks = 1024;
        AreaDialog dialog = Open();

        dialog.Add(At(0, 0), At(31, 31));
        Assert.Equal(1024, dialog.Content.SelectedChunks.Count);

        dialog.Toggle(At(32, 0));
        Assert.Equal(1024, dialog.Content.SelectedChunks.Count);
        Assert.Contains($"up to {1024:N0} chunks. The mod settings can raise this.", dialog.Content.Summary);
    }

    [Theory]
    [InlineData(1000000, 4096)]
    [InlineData(-5, 16)]
    public void TheLimitHasARange(int setting, int expected)
    {
        _settings.MaxAreaChunks = setting;
        AreaDialog dialog = Open();

        dialog.Add(At(0, 0), At(expected - 1, 0));
        Assert.Equal(expected, dialog.Content.SelectedChunks.Count);

        dialog.Add(At(0, 1), At(0, 1));
        Assert.Equal(expected, dialog.Content.SelectedChunks.Count);
    }

    [Fact]
    public void ALowerLimitKeepsTheSelection()
    {
        AreaDialog dialog = Open();
        dialog.Add(At(0, 0), At(9, 9));
        _settings.MaxAreaChunks = 16;

        dialog.Add(At(0, 0), At(1, 1));

        Assert.Equal(100, dialog.Content.SelectedChunks.Count);
        Assert.DoesNotContain("too much", dialog.Content.Summary);
    }

    [Fact]
    public void BuildingWarningFollowsTheBaseline()
    {
        _game.Building = new BlockPos(5, 54, 5);
        AreaDialog dialog = Open();
        dialog.Add(At(0, 0), At(0, 0));
        Assert.Contains("with buildings", dialog.Content.Summary);

        dialog.ChangeBaseline(5);
        Assert.DoesNotContain("with buildings", dialog.Content.Summary);

        dialog.ChangeBaseline(-5);
        Assert.Contains("with buildings", dialog.Content.Summary);
    }

    [Fact]
    public void HugeRectangleIsRejected()
    {
        AreaDialog dialog = Open();

        dialog.Add(At(-1000000, -1000000), At(1000000, 1000000));

        Assert.Empty(dialog.Content.SelectedChunks);
        Assert.Contains("too much", dialog.Content.Summary);
    }

    [Fact]
    public void MarkKeepsTheBaselineLayerAndSendsOneBoxPerChunk()
    {
        AreaDialog dialog = Open();
        dialog.Add(At(-1, 0), At(0, 0));

        dialog.Mark();

        var (boxes, mark) = Assert.Single(_game.SentAreas);
        Assert.True(mark);
        Assert.Equal(new[] { Make.Box(-32, 51, 0, -1, 100, 31), Make.Box(0, 51, 0, 31, 100, 31) }, boxes);
        Assert.Contains("Marked 2 chunks", dialog.Content.Summary);
    }

    [Fact]
    public void MarkEndsAtTheHighestBlockOfEachChunk()
    {
        _game.Terrain.Set(3, 120, 3, FakeTerrain.Dirt);
        _game.Terrain.Set(3, 130, 3, FakeTerrain.Ore);
        _game.Terrain.Load(1, 0, surfaceY: 50);
        AreaDialog dialog = Open();
        dialog.Add(At(0, 0), At(1, 0));

        dialog.Mark();

        Assert.Equal(new[] { Make.Box(0, 51, 0, 31, 120, 31) }, Assert.Single(_game.SentAreas).Boxes);
    }

    [Fact]
    public void MarkUsesTheCurrentTerrain()
    {
        AreaDialog dialog = Open();
        dialog.Add(At(0, 0), At(0, 0));
        _game.Terrain.Load(0, 0, surfaceY: 80);

        dialog.Mark();

        Assert.Equal(80, Assert.Single(_game.SentAreas).Boxes[0].Max.Y);
    }

    [Fact]
    public void NothingAboveTheBaselineMarksNothing()
    {
        _game.PlayerGroundY = 100;
        AreaDialog dialog = Open();
        dialog.Mark();
        dialog.Add(At(0, 0), At(0, 0));
        dialog.Mark();

        Assert.Empty(_game.SentAreas);
        Assert.Contains("Nothing to mark", dialog.Content.Summary);
    }

    [Fact]
    public void UnmarkCoversTheFullHeightAlsoOfUnloadedChunks()
    {
        _game.Terrain.UnloadAll();
        AreaDialog dialog = Open();
        dialog.Unmark();
        Assert.Empty(_game.SentAreas);
        dialog.Add(At(0, 0), At(0, 0));

        dialog.Unmark();

        var (boxes, mark) = Assert.Single(_game.SentAreas);
        Assert.False(mark);
        Assert.Equal(new[] { Make.Box(0, 0, 0, 31, 255, 31) }, boxes);
    }

    [Fact]
    public void UnloadedChunksAreSkippedWithAWarning()
    {
        AreaDialog dialog = Open();
        dialog.Add(At(4, 0), At(5, 0));
        Assert.Contains("1 chunk is not loaded", dialog.Content.Summary);

        dialog.Mark();

        Assert.Single(Assert.Single(_game.SentAreas).Boxes);
    }

    [Fact]
    public void OpeningAgainKeepsTheSelectionAndReadsTheTerrain()
    {
        AreaDialog dialog = Open();
        dialog.Add(At(5, 0), At(5, 0));
        dialog.ChangeBaseline(5);
        _game.Terrain.Load(5, 0, surfaceY: 60);
        _game.PlayerGroundY = 20;

        dialog.Open();

        Assert.Equal(55, dialog.Content.BaselineY);
        Assert.Contains($"Blocks to dig: {5 * Layer:N0}", dialog.Content.Summary);
        Assert.DoesNotContain("not loaded", dialog.Content.Summary);

        dialog.Clear();
        dialog.Open();
        Assert.Equal(20, dialog.Content.BaselineY);
    }

    [Fact]
    public void BaselineIsLimited()
    {
        AreaDialog dialog = Open();

        dialog.ChangeBaseline(-1000);
        Assert.Equal(0, dialog.Content.BaselineY);

        dialog.ChangeBaseline(1000);
        dialog.Add(At(0, 0), At(0, 0));
        Assert.Equal(254, dialog.Content.BaselineY);
    }

    [Fact]
    public void HardBlocksAreCountedOnlyAboveTheBaseline()
    {
        _game.Terrain.Set(0, 50, 0, FakeTerrain.HardRock);
        _game.Terrain.Set(0, 51, 0, FakeTerrain.HardRock);
        AreaDialog dialog = Open();

        dialog.Add(At(0, 0), At(0, 0));

        Assert.Contains("1 block needs a higher Mining Force", dialog.Content.Summary);
        Assert.Contains($"Blocks to dig: {50 * Layer - 1:N0}", dialog.Content.Summary);
    }

    [Theory]
    [InlineData(51, false)]
    [InlineData(52, true)]
    public void WarnsOnlyAboutBuildingsThatLoseTheirGround(int buildingY, bool isWarning)
    {
        _game.Building = new BlockPos(5, buildingY, 5);
        AreaDialog dialog = Open();

        dialog.Add(At(0, 0), At(1, 0));

        Assert.Equal(isWarning, dialog.Content.Summary.Contains("1 chunk with buildings above the baseline"));
    }

    [Fact]
    public void DeletingIsHiddenAndBlockedUnlessAllowed()
    {
        _game.Terrain.SetLiquid(3, 110, 3, 255);
        _settings.DeleteLiquids = _settings.BuildLiquidWalls = true;
        _settings.AllowDelete = false;
        AreaDialog dialog = Open();
        dialog.Add(At(0, 0), At(0, 0));

        dialog.Delete();
        dialog.Delete();

        Assert.False(dialog.Content.ShowDelete || dialog.Content.DeleteLiquids || dialog.Content.BuildLiquidWalls);
        Assert.DoesNotContain("iquid", dialog.Content.Summary);
        Assert.Empty(_game.Deleted);
        Assert.Empty(_game.DeletedAreaLiquids);
    }

    [Fact]
    public void DeleteNeedsASecondClickAndDeletesWhatMarkWouldMark()
    {
        AreaDialog dialog = Open();
        dialog.Add(At(-1, 0), At(0, 0));

        dialog.Delete();
        Assert.Empty(_game.Deleted);
        Assert.Equal("Really delete?", dialog.Content.DeleteLabel);
        Assert.Contains($"This deletes {2 * 50 * Layer:N0} blocks", dialog.Content.Summary);

        dialog.Delete();
        Assert.Equal(new[] { Make.Box(-32, 51, 0, -1, 100, 31), Make.Box(0, 51, 0, 31, 100, 31) }, _game.Deleted);
        Assert.Empty(_game.DeletedAreaLiquids);
        Assert.Equal("Deleted", dialog.Content.DeleteLabel);
    }

    [Fact]
    public void MarkIsLockedUntilSomethingElseHappens()
    {
        AreaDialog dialog = Open();
        dialog.Add(At(0, 0), At(0, 0));
        Assert.Equal(("Mark", true), (dialog.Content.MarkLabel, dialog.Content.CanMark));

        dialog.Mark();
        dialog.Mark();
        Assert.Single(_game.Sent);
        Assert.Equal(("Marked", false), (dialog.Content.MarkLabel, dialog.Content.CanMark));
        Assert.True(dialog.Content.CanDelete);

        dialog.Toggle(At(1, 0));
        Assert.Equal(("Mark", true), (dialog.Content.MarkLabel, dialog.Content.CanMark));
    }

    [Fact]
    public void CancelStopsEverythingAndUnlocksTheButtons()
    {
        AreaDialog dialog = Open();
        dialog.Add(At(0, 0), At(0, 0));
        Assert.False(dialog.Content.ShowCancel);
        _game.Progress = new WorkProgress(2);
        dialog.Mark();
        Assert.True(dialog.Content.ShowCancel);

        dialog.Toggle(At(1, 0)); // The work goes on, so it can still be cancelled.
        Assert.True(dialog.Content.ShowCancel);

        dialog.Cancel();
        Assert.True(_game.Progress.IsDone);
        Assert.False(dialog.Content.ShowCancel);
        Assert.Equal(("Mark", true), (dialog.Content.MarkLabel, dialog.Content.CanMark));
        Assert.Contains("Cancelled", dialog.Content.Summary);
    }

    [Fact]
    public void CancelDisappearsWhenTheWorkIsDone()
    {
        AreaDialog dialog = Open();
        dialog.Add(At(0, 0), At(0, 0));
        _game.Progress = new WorkProgress(1);
        dialog.Mark();
        dialog.Toggle(At(1, 0));

        _game.Progress.Advance();
        Assert.True(dialog.UpdateProgress());
        Assert.False(dialog.Content.ShowCancel);
        Assert.True(dialog.Content.CanMark);
    }

    // Regression: the first change in the panel hid the progress and unlocked the button.
    [Fact]
    public void ProgressStaysVisibleWhileSomethingElseHappens()
    {
        AreaDialog dialog = Open();
        dialog.Add(At(0, 0), At(0, 0));
        WorkProgress deleting = _game.Progress = new WorkProgress(4);
        dialog.Delete();
        dialog.Delete();
        deleting.Advance();

        dialog.Toggle(At(0, 1));
        Assert.Equal(("Deleting 25%", false), (dialog.Content.DeleteLabel, dialog.Content.CanDelete));
        dialog.Delete();
        Assert.Single(_game.Deleted);

        WorkProgress marking = _game.Progress = new WorkProgress(2);
        dialog.Mark();
        deleting.Advance();
        Assert.True(dialog.UpdateProgress());
        Assert.Equal(("Marking 0%", "Deleting 50%"), (dialog.Content.MarkLabel, dialog.Content.DeleteLabel));
        Assert.Contains("Marking", dialog.Content.Summary);
        Assert.Contains("Deleting", dialog.Content.Summary);

        // Already changed something since, so nothing else is needed to delete again.
        deleting.Finish();
        Assert.True(dialog.UpdateProgress());
        Assert.Equal(("Delete", true), (dialog.Content.DeleteLabel, dialog.Content.CanDelete));
        Assert.Contains("Finished deleting", dialog.Content.Summary);
        Assert.False(dialog.Content.CanMark);

        // Progress must not hide or cancel the question.
        dialog.Delete();
        marking.Advance();
        Assert.True(dialog.UpdateProgress());
        Assert.Equal(("Marking 50%", "Really delete?"), (dialog.Content.MarkLabel, dialog.Content.DeleteLabel));
        Assert.Contains("Click again to delete", dialog.Content.Summary);
    }

    [Fact]
    public void ButtonsShowTheProgress()
    {
        AreaDialog dialog = Open();
        dialog.Add(At(0, 0), At(0, 0));
        Assert.False(dialog.UpdateProgress());

        _game.Progress = new WorkProgress(3);
        dialog.Mark();
        Assert.Equal("Marking 0%", dialog.Content.MarkLabel);
        Assert.False(dialog.UpdateProgress());
        _game.Progress.Advance();
        Assert.True(dialog.UpdateProgress());
        Assert.Equal("Marking 33%", dialog.Content.MarkLabel);
        Assert.DoesNotContain("Marked", dialog.Content.Summary);
        _game.Progress.Finish();
        Assert.True(dialog.UpdateProgress());
        Assert.Equal("Marked", dialog.Content.MarkLabel);
        Assert.Contains("Marked", dialog.Content.Summary);
        Assert.DoesNotContain("Marking", dialog.Content.Summary);
        Assert.False(dialog.UpdateProgress());

        _game.Progress = new WorkProgress(2);
        dialog.Delete();
        dialog.Delete();
        Assert.Equal(("Mark", "Deleting 0%"), (dialog.Content.MarkLabel, dialog.Content.DeleteLabel));
        _game.Progress.Fail();
        _game.Progress.Finish();
        Assert.True(dialog.UpdateProgress());
        Assert.Equal("Deleted", dialog.Content.DeleteLabel);
        Assert.Contains("went wrong", dialog.Content.Summary);
    }

    [Fact]
    public void OpeningAgainKeepsShowingRunningWork()
    {
        AreaDialog dialog = Open();
        dialog.Add(At(0, 0), At(0, 0));
        _game.Progress = new WorkProgress(2);
        dialog.Mark();
        _game.Progress.Advance();

        dialog.Open();
        Assert.Equal(("Marking 50%", false), (dialog.Content.MarkLabel, dialog.Content.CanMark));
        Assert.Contains("Marking 1 chunk,", dialog.Content.Summary);

        _game.Progress.Advance();
        dialog.Open();
        Assert.Equal(("Mark", true), (dialog.Content.MarkLabel, dialog.Content.CanMark));
    }

    [Fact]
    public void DeleteIsLockedAfterItStartedUntilSomethingElseHappens()
    {
        AreaDialog dialog = Open();
        dialog.Add(At(0, 0), At(0, 0));
        dialog.Delete();
        Assert.True(dialog.Content.CanDelete);
        dialog.Delete();
        Assert.False(dialog.Content.CanDelete);
        string summary = dialog.Content.Summary;

        dialog.Delete();
        dialog.Delete();
        Assert.Single(_game.Deleted);
        Assert.Equal("Deleted", dialog.Content.DeleteLabel);
        Assert.Equal(summary, dialog.Content.Summary);

        dialog.Toggle(At(1, 0));
        Assert.True(dialog.Content.CanDelete);
        Assert.Equal("Delete", dialog.Content.DeleteLabel);
        dialog.Delete();
        Assert.Single(_game.Deleted); // Asks again
    }

    [Fact]
    public void EverythingElseCancelsTheConfirmation()
    {
        AreaDialog dialog = Open();
        dialog.Add(At(0, 0), At(1, 0));
        var others = new System.Action[]
        {
            dialog.Mark, dialog.Unmark, dialog.Open, dialog.ToggleDeleteLiquids, dialog.ToggleLiquidWalls,
            () => dialog.ChangeBaseline(1), () => dialog.Add(At(2, 0), At(2, 0)), () => dialog.Remove(At(2, 0), At(2, 0)),
            () => dialog.Toggle(At(3, 0)),
        };

        foreach (System.Action other in others)
        {
            dialog.Delete();
            other();
            Assert.Equal("Delete", dialog.Content.DeleteLabel);
        }

        Assert.Empty(_game.Deleted);
    }

    [Fact]
    public void NothingToDelete()
    {
        AreaDialog dialog = Open();
        dialog.Delete();
        dialog.Delete();

        Assert.Empty(_game.Deleted);
        Assert.Equal("Delete", dialog.Content.DeleteLabel);
    }

    [Fact]
    public void LiquidsAreCountedAboveTheBaselineAndDeletedInLoadedChunks()
    {
        _game.Terrain.SetLiquid(3, 110, 3, 255);
        _game.Terrain.SetLiquid(3, 111, 3, 1);
        _game.Terrain.Set(3, 40, 3, FakeTerrain.Air);
        _game.Terrain.SetLiquid(3, 40, 3, 255);
        AreaDialog dialog = Open();
        dialog.Add(At(0, 0), At(0, 0));
        dialog.Add(At(5, 0), At(5, 0));
        Assert.DoesNotContain("Liquid", dialog.Content.Summary);

        dialog.ToggleDeleteLiquids();
        Assert.Contains("Liquid to delete: 2 blocks", dialog.Content.Summary);
        dialog.Delete();
        dialog.Delete();

        var (chunks, minY, walls) = Assert.Single(_game.DeletedAreaLiquids);
        Assert.Equal(new[] { At(0, 0) }, chunks);
        Assert.Equal((51, false), (minY, walls));
    }

    [Fact]
    public void WallsAreRequestedIfLiquidTouchesTheArea()
    {
        _game.Terrain.SetLiquid(0, 101, 3, 255); // Next to chunk -1, 0
        _settings.DeleteLiquids = true;
        AreaDialog dialog = Open();
        dialog.Add(At(-1, 0), At(-1, 0));

        dialog.ToggleLiquidWalls();
        Assert.Contains("Walls to keep liquids out: 1 block.", dialog.Content.Summary);
        dialog.Delete();
        dialog.Delete();

        Assert.True(Assert.Single(_game.DeletedAreaLiquids).Walls);
    }

    [Fact]
    public void ChangingTheBaselineOnlyAsksAgainWhereBuildingsMayHaveChanged()
    {
        _game.Building = new BlockPos(5, 60, 5);
        AreaDialog dialog = Open();
        dialog.Add(At(0, 0), At(3, 0));
        Assert.Equal(4, _game.BuildingLookups);

        dialog.ChangeBaseline(1); // Chunks without buildings still have none.
        Assert.Equal(5, _game.BuildingLookups);

        dialog.ChangeBaseline(-1); // The chunk with a building still has it.
        Assert.Equal(8, _game.BuildingLookups);
        Assert.Contains("1 chunk with buildings", dialog.Content.Summary);
    }

    [Fact]
    public void TheRequestedAreaDoesNotChangeWithTheSelection()
    {
        AreaDialog dialog = Open();
        dialog.Add(At(0, 0), At(1, 0));
        dialog.Mark();

        dialog.Clear();

        Assert.Equal(2, Assert.Single(_game.SentAreas).Boxes.Count);
    }

    // Regression: the game crashed when terrain next to an unexplored chunk was deleted.
    [Fact]
    public void ChunksNextToUnexploredTerrainAreMarkedButNotDeleted()
    {
        AreaDialog dialog = Open();
        dialog.Add(At(3, 0), At(4, 0)); // Chunk 5 does not exist
        Assert.Contains("1 chunk touches unexplored terrain", dialog.Content.Summary);
        Assert.Contains("Delete skips it", dialog.Content.Summary);

        dialog.Delete();
        Assert.Contains($"This deletes {50 * Layer:N0} blocks", dialog.Content.Summary);
        dialog.Delete();
        Assert.Equal(Make.Box(96, 51, 0, 127, 100, 31), Assert.Single(_game.Deleted));

        dialog.Mark();
        Assert.Equal(2, Assert.Single(_game.SentAreas).Boxes.Count);
    }

    [Fact]
    public void OnlyChunksNextToUnexploredTerrainDeleteNothing()
    {
        AreaDialog dialog = Open();
        dialog.Add(At(4, 3), At(4, 4));

        dialog.Delete();
        dialog.Delete();

        Assert.Contains("2 chunks touch unexplored terrain", dialog.Content.Summary);
        Assert.Contains("Nothing to delete", dialog.Content.Summary);
        Assert.Empty(_game.Deleted);
    }

    [Fact]
    public void LiquidsNextToUnexploredTerrainStay()
    {
        _settings.DeleteLiquids = _settings.BuildLiquidWalls = true;
        _game.Terrain.UnloadAll();
        _game.Terrain.Load(0, 0, surfaceY: 100);
        _game.Terrain.SetLiquid(3, 110, 3, 255);
        AreaDialog dialog = Open();
        dialog.Add(At(0, 0), At(0, 0));

        dialog.Delete();
        dialog.Delete();

        Assert.DoesNotContain("Liquid to delete", dialog.Content.Summary);
        Assert.Empty(_game.DeletedAreaLiquids);
    }

    [Fact]
    public void WarnsAboutUnexploredTerrainOnlyWhileItIsThere()
    {
        _settings.AllowDelete = false;
        AreaDialog dialog = Open();
        dialog.Add(At(3, 0), At(3, 0));
        Assert.DoesNotContain("unexplored", dialog.Content.Summary);

        dialog.Add(At(4, 0), At(4, 0));
        Assert.Contains("unexplored", dialog.Content.Summary);
        Assert.DoesNotContain("Delete skips", dialog.Content.Summary);

        for (int z = -1; z <= 1; z++)
        {
            _game.Terrain.Load(5, z, surfaceY: 100);
        }

        dialog.Open();
        Assert.DoesNotContain("unexplored", dialog.Content.Summary);
    }
}
