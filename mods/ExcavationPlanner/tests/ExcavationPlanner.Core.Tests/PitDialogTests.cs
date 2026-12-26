using ExcavationPlanner.Core.Deposits;
using ExcavationPlanner.Core.Dialogs;
using ExcavationPlanner.Core.Shared;

using Xunit;

namespace ExcavationPlanner.Core.Tests;

public class PitDialogTests
{
    private readonly FakeGame _game = new();
    private readonly FakeSettings _settings = new();
    private readonly MarkMemory _memory = new();

    public PitDialogTests() => _game.Terrain.LoadAll(surfaceY: 100);

    private PitDialog Open(Deposit deposit = null) =>
        new(_game, _settings, _memory, deposit ?? Make.Deposit());

    [Fact]
    public void ShowsDepositPitAndSettings()
    {
        PitDialog.ViewContent content = Open().Content;

        Assert.True(content.ShowControls);
        Assert.Equal("Test ore", content.Title);
        Assert.Equal("Size: 10 x 10, height 20 to 24, 7 left", content.Details);
        Assert.Contains("Pit: 20 x 20, height 20 to 100 (81 layers)", content.Summary);
        Assert.Contains($"Blocks to dig: {20 * 20 * 81:N0}", content.Summary);
        Assert.DoesNotContain("chunks are loaded", content.Summary);
        Assert.Equal((5, 0, 29), (content.Margin, content.ExtraDepth, content.TopY));
        Assert.False(content.ShowHeight);
    }

    [Fact]
    public void DeletingIsHiddenAndBlockedUnlessAllowed()
    {
        _game.Terrain.SetLiquid(3, 110, 3, 5);
        _settings.DeleteLiquids = _settings.BuildLiquidWalls = true;
        _settings.AllowDelete = false;

        PitDialog dialog = Open();
        dialog.Delete();
        dialog.Delete();

        Assert.False(dialog.Content.ShowDelete);
        Assert.False(dialog.Content.DeleteLiquids);
        Assert.DoesNotContain("iquid", dialog.Content.Summary);
        Assert.Empty(_game.Deleted);
        Assert.Empty(_game.DeletedLiquids);
    }

    [Fact]
    public void DisallowingWhileConfirmingDeletesNothing()
    {
        PitDialog dialog = Open();
        Assert.True(dialog.Content.ShowDelete);
        dialog.Delete();
        _settings.AllowDelete = false;

        dialog.Delete();

        Assert.False(dialog.Content.ShowDelete);
        Assert.Empty(_game.Deleted);
    }

    [Fact]
    public void OutOfReachShowsAHintAndSendsNothing()
    {
        Deposit deposit = Make.Deposit();
        deposit.IsReachable = false;

        PitDialog dialog = Open(deposit);
        dialog.Mark();
        dialog.Unmark();

        Assert.False(dialog.Content.ShowControls);
        Assert.Contains("Mining force required: 3", dialog.Content.Summary);
        Assert.Empty(_game.Sent);
    }

    [Fact]
    public void LockedResearchShowsAHintAndSendsNothing()
    {
        _game.IsResearchUnlocked = false;

        PitDialog dialog = Open();
        dialog.Mark();
        dialog.Unmark();

        Assert.False(dialog.Content.ShowControls);
        Assert.Contains(PitDialog.ResearchName, dialog.Content.Summary);
        Assert.Empty(_game.Sent);
    }

    [Fact]
    public void ChangesAreStoredAndLimited()
    {
        PitDialog dialog = Open();

        dialog.ChangeMargin(1);
        Assert.Equal(6, _settings.Margin);
        Assert.Equal(6, dialog.Content.Margin);
        dialog.ChangeMargin(-100);
        Assert.Equal(0, _settings.Margin);

        dialog.ChangeTop(-1);
        Assert.Equal(28, _settings.TopY);
        dialog.SetTop(70);
        Assert.Equal((70, 70), (_settings.TopY, dialog.Content.TopY));
        dialog.SetTop(1000);
        Assert.Equal(255, _settings.TopY);
        dialog.SetTop(-1);
        Assert.Equal(PitOptions.MinTopY, _settings.TopY);
    }

    [Fact]
    public void StepsFromTheLimitIfTheStoredValueIsOutOfRange()
    {
        _settings.Margin = 999;

        Open().ChangeMargin(-1);

        Assert.Equal(PitOptions.MaxMargin - 1, _settings.Margin);
    }

    [Theory]
    [InlineData((int)DepositKind.OrePatch, -5, 0, 0)]
    [InlineData((int)DepositKind.Reservoir, 0, -5, 0)]
    [InlineData((int)DepositKind.OreVein, 0, 0, -5)]
    public void DepthIsStoredPerDepositKind(int kind, int expectedOre, int expectedReservoir, int expectedVein)
    {
        Open(Make.Deposit((DepositKind)kind)).ChangeExtraDepth(-5);

        Assert.Equal(
            (expectedOre, expectedReservoir, expectedVein),
            (_settings.OrePatchExtraDepth, _settings.ReservoirExtraDepth, _settings.OreVeinExtraDepth));
    }

    [Fact]
    public void ExplainsTheDepthForEveryKindOfDeposit()
    {
        Assert.Contains("lowest ore layer", Open().Content.ExtraDepthHelp);
        Assert.Contains("top of the reservoir", Open(Make.Deposit(DepositKind.Reservoir)).Content.ExtraDepthHelp);
        Assert.Contains("bottom of the world", Open(Make.Vein()).Content.ExtraDepthHelp);
    }

    [Fact]
    public void VeinIsMarkedFromTheBottomToTheTop()
    {
        PitDialog dialog = Open(Make.Vein());

        dialog.Mark();

        Assert.Contains("highest drill points are at height 60", dialog.Content.Summary);
        Assert.Equal((Make.Box(-5, 1, -5, 14, 100, 14), true), Assert.Single(_game.Sent));
    }

    [Fact]
    public void VeinPitCanEndHigher()
    {
        PitDialog dialog = Open(Make.Vein());

        dialog.ChangeExtraDepth(-60);
        dialog.Mark();

        Assert.Equal(60, Assert.Single(_game.Sent).Box.Min.Y);
    }

    [Fact]
    public void VeinIsDeletedFromTheBottomToTheTop()
    {
        _settings.OreVeinExtraDepth = 85; // Saved by an earlier version
        PitDialog dialog = Open(Make.Vein());

        dialog.Delete();
        dialog.Delete();

        Assert.Equal(Make.Box(-5, 1, -5, 14, 100, 14), Assert.Single(_game.Deleted));
    }

    [Fact]
    public void WarnsAboutBlocksAboveTheMiningLevel()
    {
        Assert.DoesNotContain("Mining Force", Open().Content.Summary);
        _game.Terrain.Set(1, 30, 1, FakeTerrain.HardRock);

        Assert.Contains("1 block needs a higher Mining Force", Open().Content.Summary);
    }

    [Fact]
    public void DeleteNeedsASecondClick()
    {
        PitDialog dialog = Open();
        Assert.Equal("Delete", dialog.Content.DeleteLabel);

        dialog.Delete();

        Assert.Empty(_game.Deleted);
        Assert.Equal("Really delete?", dialog.Content.DeleteLabel);
        Assert.Contains($"deletes {20 * 20 * 81:N0} blocks", dialog.Content.Summary);

        dialog.Delete();

        Assert.Equal(Make.Box(-5, 20, -5, 14, 100, 14), Assert.Single(_game.Deleted));
        Assert.Equal("Deleted", dialog.Content.DeleteLabel);
        Assert.Empty(_game.Sent);
    }

    [Fact]
    public void MarkIsLockedUntilSomethingElseHappens()
    {
        PitDialog dialog = Open();
        Assert.Equal(("Mark", true), (dialog.Content.MarkLabel, dialog.Content.CanMark));

        dialog.Mark();
        dialog.Mark();
        Assert.Single(_game.Sent);
        Assert.Equal(("Marked", false), (dialog.Content.MarkLabel, dialog.Content.CanMark));
        Assert.True(dialog.Content.CanDelete);

        dialog.ChangeMargin(1);
        Assert.Equal(("Mark", true), (dialog.Content.MarkLabel, dialog.Content.CanMark));
    }

    [Fact]
    public void CancelStopsEverythingAndUnlocksTheButtons()
    {
        PitDialog dialog = Open();
        Assert.False(dialog.Content.ShowCancel);
        _game.Progress = new WorkProgress(2);
        dialog.Mark();
        Assert.True(dialog.Content.ShowCancel);

        dialog.ChangeMargin(1); // The work goes on, so it can still be cancelled.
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
        PitDialog dialog = Open();
        _game.Progress = new WorkProgress(1);
        dialog.Mark();
        dialog.ChangeMargin(1);

        _game.Progress.Advance();
        Assert.True(dialog.UpdateProgress());
        Assert.False(dialog.Content.ShowCancel);
        Assert.True(dialog.Content.CanMark);
    }

    // Regression: the first change in the panel hid the progress and unlocked the button.
    [Fact]
    public void ProgressStaysVisibleWhileSomethingElseHappens()
    {
        PitDialog dialog = Open();
        WorkProgress deleting = _game.Progress = new WorkProgress(4);
        dialog.Delete();
        dialog.Delete();
        deleting.Advance();

        dialog.ChangeMargin(1);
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
        PitDialog dialog = Open();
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
    public void DeleteIsLockedAfterItStartedUntilSomethingElseHappens()
    {
        PitDialog dialog = Open();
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

        dialog.ChangeMargin(1);
        Assert.True(dialog.Content.CanDelete);
        Assert.Equal("Delete", dialog.Content.DeleteLabel);
        dialog.Delete();
        Assert.Single(_game.Deleted); // Asks again
    }

    [Fact]
    public void EveryOtherActionCancelsTheDeletion()
    {
        PitDialog dialog = Open();
        foreach (System.Action other in new System.Action[]
        {
            dialog.Mark, dialog.Unmark, dialog.ToggleDigToSurface, dialog.ToggleDeleteLiquids, dialog.ToggleLiquidWalls, () => dialog.ChangeMargin(1),
            () => dialog.ChangeExtraDepth(1), () => dialog.ChangeTop(1), () => dialog.SetTop(40), dialog.SetTopToPlayer,
        })
        {
            dialog.Delete();
            other();
            Assert.Equal("Delete", dialog.Content.DeleteLabel);
        }

        Assert.Empty(_game.Deleted);
    }

    [Fact]
    public void LiquidsAreOnlyDeletedIfEnabled()
    {
        _game.Terrain.SetLiquid(1, 105, 1, 255);
        PitDialog dialog = Open();
        Assert.False(dialog.Content.DeleteLiquids);

        dialog.Delete();
        dialog.Delete();

        Assert.Single(_game.Deleted);
        Assert.Empty(_game.DeletedLiquids);
    }

    [Fact]
    public void LiquidsAreDeletedAboveTheGround()
    {
        _game.Terrain.SetLiquid(1, 105, 1, 255);
        PitDialog dialog = Open();

        dialog.ToggleDeleteLiquids();
        Assert.True(dialog.Content.DeleteLiquids);
        Assert.Contains("Liquid to delete: 1 block.", dialog.Content.Summary);
        dialog.Delete();
        Assert.Contains("1 block of liquid", dialog.Content.Summary);
        Assert.Empty(_game.DeletedLiquids);
        dialog.Delete();

        Assert.Equal((Make.Box(-5, 20, -5, 14, 255, 14), false), Assert.Single(_game.DeletedLiquids));
        Assert.Equal(Make.Box(-5, 20, -5, 14, 100, 14), Assert.Single(_game.Deleted));
    }

    [Fact]
    public void LiquidsAloneCanBeDeleted()
    {
        _game.Terrain.LoadAll(surfaceY: -1);
        _game.Terrain.SetLiquid(1, 30, 1, 255);
        _settings.DeleteLiquids = true;
        PitDialog dialog = Open();

        dialog.Delete();
        dialog.Delete();

        Assert.Single(_game.DeletedLiquids);
        Assert.Empty(_game.Deleted);
    }

    [Fact]
    public void NoLiquidsNoLiquidDeletion()
    {
        _settings.DeleteLiquids = true;
        PitDialog dialog = Open();

        dialog.Delete();
        dialog.Delete();

        Assert.Single(_game.Deleted);
        Assert.Empty(_game.DeletedLiquids);
    }

    [Fact]
    public void WallsAreBuiltEvenIfThePitItselfIsDry()
    {
        _game.Terrain.SetLiquid(15, 101, 3, 255); // Next to the pit
        _settings.DeleteLiquids = true;
        PitDialog dialog = Open();

        dialog.ToggleLiquidWalls();
        Assert.True(dialog.Content.BuildLiquidWalls);
        Assert.Contains("Walls to keep liquids out: 1 block.", dialog.Content.Summary);
        dialog.Delete();
        Assert.Contains("builds walls of 1 block", dialog.Content.Summary);
        dialog.Delete();

        Assert.Equal((Make.Box(-5, 20, -5, 14, 255, 14), true), Assert.Single(_game.DeletedLiquids));
    }

    [Fact]
    public void WallsNeedTheLiquidOption()
    {
        _game.Terrain.SetLiquid(15, 101, 3, 255);
        _settings.BuildLiquidWalls = true;
        PitDialog dialog = Open();

        dialog.Delete();
        dialog.Delete();

        Assert.False(dialog.Content.BuildLiquidWalls);
        Assert.Empty(_game.DeletedLiquids);
    }

    [Fact]
    public void MarkAndUnmarkNeverDelete()
    {
        PitDialog dialog = Open();

        dialog.Mark();
        dialog.Mark();
        dialog.Unmark();

        Assert.Empty(_game.Deleted);
    }

    [Fact]
    public void NothingToDeleteWithoutDiggableBlocks()
    {
        _game.Terrain.UnloadAll();
        PitDialog dialog = Open();

        dialog.Delete();
        dialog.Delete();

        Assert.Empty(_game.Deleted);
        Assert.Contains("Nothing to delete", dialog.Content.Summary);
    }

    [Fact]
    public void LockedResearchPreventsDeletion()
    {
        PitDialog dialog = Open();
        dialog.Delete();
        _game.IsResearchUnlocked = false;

        dialog.Delete();

        Assert.Empty(_game.Deleted);
    }

    [Fact]
    public void FirstFixedHeightIsTheOneOfThePlayer()
    {
        _game.PlayerGroundY = 69;
        _settings.TopY = 0;
        PitDialog dialog = Open();

        dialog.ToggleDigToSurface();

        Assert.False(_settings.DigToSurface);
        Assert.True(dialog.Content.ShowHeight);
        Assert.Equal(70, dialog.Content.TopY);
        Assert.Contains("height 20 to 70", dialog.Content.Summary);
    }

    [Fact]
    public void TogglingKeepsTheFixedHeight()
    {
        PitDialog dialog = Open();
        dialog.ToggleDigToSurface();
        dialog.SetTop(40);

        dialog.ToggleDigToSurface();
        dialog.ToggleDigToSurface();

        Assert.Equal(40, dialog.Content.TopY);
    }

    [Fact]
    public void FixedHeightIsKeptUntilThePlayerHeightIsRequested()
    {
        _settings.DigToSurface = false;
        PitDialog dialog = Open();
        Assert.Equal(29, dialog.Content.TopY);

        _game.PlayerGroundY = 69;
        dialog.SetTopToPlayer();

        Assert.Equal(70, _settings.TopY);
        Assert.Contains("height 20 to 70", dialog.Content.Summary);
    }

    [Fact]
    public void UnsetFixedHeightStartsAtThePlayer()
    {
        _settings.DigToSurface = false;
        _settings.TopY = 0;

        Assert.Equal(51, Open().Content.TopY);
    }

    [Fact]
    public void WarnsIfTheHeightIsBelowThePitFloor()
    {
        _settings.DigToSurface = false;
        PitDialog dialog = Open();

        dialog.SetTop(20);
        Assert.DoesNotContain("below the pit floor", dialog.Content.Summary);
        dialog.SetTop(19);
        Assert.Contains("Height 19 is below the pit floor", dialog.Content.Summary);

        _settings.DigToSurface = true;
        Assert.DoesNotContain("below the pit floor", Open().Content.Summary);
    }

    [Fact]
    public void MarkSendsThePitAndConfirms()
    {
        PitDialog dialog = Open();

        dialog.Mark();

        Assert.Equal((Make.Box(-5, 20, -5, 14, 100, 14), true), Assert.Single(_game.Sent));
        Assert.Contains("Marked for excavation.", dialog.Content.Summary);
    }

    [Fact]
    public void StatusDisappearsAfterTheNextChange()
    {
        PitDialog dialog = Open();
        dialog.Mark();

        dialog.ChangeMargin(1);

        Assert.DoesNotContain("Marked for excavation.", dialog.Content.Summary);
    }

    [Fact]
    public void UnmarkWithFixedHeightSendsExactlyThePit()
    {
        _settings.DigToSurface = false;

        Open().Unmark();

        Assert.Equal((Make.Box(-5, 20, -5, 14, 29, 14), false), Assert.Single(_game.Sent));
    }

    [Fact]
    public void PartlyLoadedPitIsMarkedWithAWarning()
    {
        _game.Terrain.UnloadAll();
        _game.Terrain.Load(0, 0, surfaceY: 100);

        PitDialog dialog = Open();
        dialog.Mark();

        Assert.Contains("Only 1 of 4 chunks are loaded", dialog.Content.Summary);
        Assert.Single(_game.Sent);
    }

    [Fact]
    public void UnmarkClearsAnEarlierLargerMark()
    {
        _settings.Margin = 10;
        Open().Mark();
        _settings.Margin = 5;
        PitDialog dialog = Open();
        Assert.Contains("Unmark also clears", dialog.Content.Summary);
        _game.Sent.Clear();

        dialog.Unmark();

        Assert.Equal(
            new[] { (Make.Box(-5, 20, -5, 14, 255, 14), false), (Make.Box(-10, 20, -10, 19, 100, 19), false) },
            _game.Sent);
        Assert.DoesNotContain("Unmark also clears", dialog.Content.Summary);
        Assert.Empty(_memory.Get(5));
    }

    [Fact]
    public void UnmarkSendsOneBoxIfItCoversTheEarlierMark()
    {
        Open().Mark();
        _settings.Margin = 10;
        _game.Sent.Clear();

        PitDialog dialog = Open();
        Assert.DoesNotContain("Unmark also clears", dialog.Content.Summary);
        dialog.Unmark();

        Assert.Single(_game.Sent);
    }

    [Fact]
    public void MarkingSmallerDoesNotForgetTheLargerMark()
    {
        PitDialog dialog = Open();
        dialog.ChangeMargin(5);
        dialog.Mark();
        dialog.ChangeMargin(-5);
        dialog.Mark();
        _game.Sent.Clear();

        dialog.Unmark();

        Assert.Contains((Make.Box(-10, 20, -10, 19, 100, 19), false), _game.Sent);
    }

    [Fact]
    public void EarlierMarksOfOtherDepositsAreKept()
    {
        _settings.Margin = 10;
        Open().Mark();
        _settings.Margin = 0;
        _game.Sent.Clear();

        Deposit other = Make.Deposit();
        other.Id = 6;
        Open(other).Unmark();

        Assert.Single(_game.Sent);
        Assert.Single(_memory.Get(5));
    }

    [Fact]
    public void NothingIsRememberedIfNothingWasMarked()
    {
        _game.Terrain.UnloadAll();

        Open().Mark();

        Assert.Empty(_memory.Get(5));
    }

    // Regression: marks in unloaded terrain or above the current surface were left behind.
    [Fact]
    public void UnmarkCoversEverythingMarkedBeforeTheTerrainWasUnloaded()
    {
        Open().Mark();
        _game.Terrain.UnloadAll();

        Open().Unmark();

        Assert.True(_game.Sent[1].Box.Contains(_game.Sent[0].Box, tolerance: 0));
    }

    // Regression: reported success although the game skips unloaded terrain.
    [Fact]
    public void MarkDoesNotReportSuccessIfThereIsNothingToDig()
    {
        _game.Terrain.UnloadAll();
        PitDialog dialog = Open();

        dialog.Mark();

        Assert.Empty(_game.Sent);
        Assert.DoesNotContain("Marked for excavation.", dialog.Content.Summary);
        Assert.Contains("Nothing to mark", dialog.Content.Summary);
    }

    // Regression: used the terrain from when the popup was last refreshed.
    [Fact]
    public void MarkUsesTheCurrentTerrain()
    {
        _game.Terrain.UnloadAll();
        PitDialog dialog = Open();
        _game.Terrain.LoadAll(surfaceY: 100);

        dialog.Mark();

        Assert.Equal(100, Assert.Single(_game.Sent).Box.Max.Y);
    }

    // Regression: the game crashed when terrain next to an unexplored chunk was deleted.
    [Fact]
    public void OnlyThePartAwayFromUnexploredTerrainIsDeleted()
    {
        Deposit deposit = Make.Deposit();
        deposit.Box = Make.Box(123, 20, 10, 132, 24, 19); // The pit reaches from chunk 3 into chunk 4, and 5 does not exist
        PitDialog dialog = Open(deposit);
        Assert.Contains("1 chunk touches unexplored terrain", dialog.Content.Summary);

        dialog.Delete();
        Assert.Contains($"deletes {10 * 20 * 81:N0} blocks", dialog.Content.Summary);
        dialog.Delete();

        Assert.Equal(Make.Box(118, 20, 5, 127, 100, 24), Assert.Single(_game.Deleted));
    }
}
