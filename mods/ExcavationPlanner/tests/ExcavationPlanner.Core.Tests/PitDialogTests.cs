using Xunit;

namespace ExcavationPlanner.Core.Tests
{
    public class PitDialogTests
    {
        private readonly FakeGame game = new();
        private readonly FakeSettings settings = new();
        private readonly MarkMemory memory = new();

        public PitDialogTests() => game.Terrain.LoadAll(surfaceY: 100);

        private PitDialog Open(Deposit deposit = null) => 
            new(game, settings, memory, deposit ?? Make.Deposit());

        [Fact]
        public void ShowsDepositPitAndSettings()
        {
            PitDialog.ViewContent content = Open().Content;

            Assert.True(content.ShowControls);
            Assert.Contains("Test ore", content.Header);
            Assert.Contains("Size: 10 x 10, height 20 to 24, 7 left", content.Header);
            Assert.Contains("Pit: 20 x 20, height 20 to 100 (81 layers)", content.Summary);
            Assert.Contains($"Blocks to dig: {20 * 20 * 81:N0}", content.Summary);
            Assert.DoesNotContain("chunks are loaded", content.Summary);
            Assert.Equal((5, 0, 5), (content.Margin, content.ExtraDepth, content.HeightAboveDeposit));
            Assert.False(content.ShowHeight);
        }

        [Fact]
        public void DeletingIsHiddenAndBlockedUnlessAllowed()
        {
            game.Terrain.SetLiquid(3, 110, 3, 5);
            settings.DeleteLiquids = settings.BuildLiquidWalls = true;
            settings.AllowDelete = false;

            PitDialog dialog = Open();
            dialog.Delete();
            dialog.Delete();

            Assert.False(dialog.Content.ShowDelete);
            Assert.False(dialog.Content.DeleteLiquids);
            Assert.DoesNotContain("iquid", dialog.Content.Summary);
            Assert.Empty(game.Deleted);
            Assert.Empty(game.DeletedLiquids);
        }

        [Fact]
        public void DisallowingWhileConfirmingDeletesNothing()
        {
            PitDialog dialog = Open();
            Assert.True(dialog.Content.ShowDelete);
            dialog.Delete();
            settings.AllowDelete = false;

            dialog.Delete();

            Assert.False(dialog.Content.ShowDelete);
            Assert.Empty(game.Deleted);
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
            Assert.Empty(game.Sent);
        }

        [Fact]
        public void LockedResearchShowsAHintAndSendsNothing()
        {
            game.IsResearchUnlocked = false;

            PitDialog dialog = Open();
            dialog.Mark();
            dialog.Unmark();

            Assert.False(dialog.Content.ShowControls);
            Assert.Contains(PitDialog.ResearchName, dialog.Content.Summary);
            Assert.Empty(game.Sent);
        }

        [Fact]
        public void ChangesAreStoredAndLimited()
        {
            PitDialog dialog = Open();

            dialog.ChangeMargin(1);
            Assert.Equal(6, settings.Margin);
            Assert.Equal(6, dialog.Content.Margin);
            dialog.ChangeMargin(-100);
            Assert.Equal(0, settings.Margin);

            dialog.ChangeHeightAboveDeposit(-1);
            Assert.Equal(4, settings.HeightAboveDeposit);
            dialog.ChangeHeightAboveDeposit(1000);
            Assert.Equal(PitOptions.MaxHeightAboveDeposit, settings.HeightAboveDeposit);
        }

        [Fact]
        public void StepsFromTheLimitIfTheStoredValueIsOutOfRange()
        {
            settings.Margin = 999;

            Open().ChangeMargin(-1);

            Assert.Equal(PitOptions.MaxMargin - 1, settings.Margin);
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
                (settings.OrePatchExtraDepth, settings.ReservoirExtraDepth, settings.OreVeinExtraDepth));
        }

        [Fact]
        public void VeinIsMarkedFromTheBottomToTheTop()
        {
            PitDialog dialog = Open(Make.Vein());

            dialog.Mark();

            Assert.Contains("highest drill points are at height 60", dialog.Content.Summary);
            Assert.Equal((Make.Box(-5, 1, -5, 14, 100, 14), true), Assert.Single(game.Sent));
        }

        [Fact]
        public void VeinPitCanEndHigher()
        {
            PitDialog dialog = Open(Make.Vein());

            dialog.ChangeExtraDepth(-60);
            dialog.Mark();

            Assert.Equal(60, Assert.Single(game.Sent).Box.Min.Y);
        }

        [Fact]
        public void VeinIsDeletedFromTheBottomToTheTop()
        {
            settings.OreVeinExtraDepth = 85; // Saved by an earlier version
            PitDialog dialog = Open(Make.Vein());

            dialog.Delete();
            dialog.Delete();

            Assert.Equal(Make.Box(-5, 1, -5, 14, 100, 14), Assert.Single(game.Deleted));
        }

        [Fact]
        public void WarnsAboutBlocksAboveTheMiningLevel()
        {
            Assert.DoesNotContain("too hard", Open().Content.Summary);
            game.Terrain.Set(1, 30, 1, FakeTerrain.HardRock);

            Assert.Contains("1 blocks are too hard", Open().Content.Summary);
        }

        [Fact]
        public void DeleteNeedsASecondClick()
        {
            PitDialog dialog = Open();
            Assert.Equal("Delete", dialog.Content.DeleteLabel);

            dialog.Delete();

            Assert.Empty(game.Deleted);
            Assert.Equal("Really delete?", dialog.Content.DeleteLabel);
            Assert.Contains($"deletes {20 * 20 * 81:N0} blocks", dialog.Content.Summary);

            dialog.Delete();

            Assert.Equal(Make.Box(-5, 20, -5, 14, 100, 14), Assert.Single(game.Deleted));
            Assert.Equal("Delete", dialog.Content.DeleteLabel);
            Assert.Empty(game.Sent);
        }

        [Fact]
        public void EveryOtherActionCancelsTheDeletion()
        {
            PitDialog dialog = Open();
            foreach (System.Action other in new System.Action[]
            {
                dialog.Mark, dialog.Unmark, dialog.ToggleDigToSurface, dialog.ToggleDeleteLiquids, dialog.ToggleLiquidWalls, () => dialog.ChangeMargin(1),
                () => dialog.ChangeExtraDepth(1), () => dialog.ChangeHeightAboveDeposit(1),
            })
            {
                dialog.Delete();
                other();
                Assert.Equal("Delete", dialog.Content.DeleteLabel);
            }

            Assert.Empty(game.Deleted);
        }

        [Fact]
        public void LiquidsAreOnlyDeletedIfEnabled()
        {
            game.Terrain.SetLiquid(1, 105, 1, 255);
            PitDialog dialog = Open();
            Assert.False(dialog.Content.DeleteLiquids);

            dialog.Delete();
            dialog.Delete();

            Assert.Single(game.Deleted);
            Assert.Empty(game.DeletedLiquids);
        }

        [Fact]
        public void LiquidsAreDeletedAboveTheGround()
        {
            game.Terrain.SetLiquid(1, 105, 1, 255);
            PitDialog dialog = Open();

            dialog.ToggleDeleteLiquids();
            Assert.True(dialog.Content.DeleteLiquids);
            Assert.Contains("Liquid to delete: 1 blocks", dialog.Content.Summary);
            dialog.Delete();
            Assert.Contains("1 blocks of liquid", dialog.Content.Summary);
            Assert.Empty(game.DeletedLiquids);
            dialog.Delete();

            Assert.Equal((Make.Box(-5, 20, -5, 14, 255, 14), false), Assert.Single(game.DeletedLiquids));
            Assert.Equal(Make.Box(-5, 20, -5, 14, 100, 14), Assert.Single(game.Deleted));
        }

        [Fact]
        public void LiquidsAloneCanBeDeleted()
        {
            game.Terrain.LoadAll(surfaceY: -1);
            game.Terrain.SetLiquid(1, 30, 1, 255);
            settings.DeleteLiquids = true;
            PitDialog dialog = Open();

            dialog.Delete();
            dialog.Delete();

            Assert.Single(game.DeletedLiquids);
            Assert.Empty(game.Deleted);
        }

        [Fact]
        public void NoLiquidsNoLiquidDeletion()
        {
            settings.DeleteLiquids = true;
            PitDialog dialog = Open();

            dialog.Delete();
            dialog.Delete();

            Assert.Single(game.Deleted);
            Assert.Empty(game.DeletedLiquids);
        }

        [Fact]
        public void WallsAreBuiltEvenIfThePitItselfIsDry()
        {
            game.Terrain.SetLiquid(15, 101, 3, 255); // Next to the pit
            settings.DeleteLiquids = true;
            PitDialog dialog = Open();

            dialog.ToggleLiquidWalls();
            Assert.True(dialog.Content.BuildLiquidWalls);
            Assert.Contains("Walls to keep liquids out: 1 blocks", dialog.Content.Summary);
            dialog.Delete();
            Assert.Contains("places 1 wall blocks", dialog.Content.Summary);
            dialog.Delete();

            Assert.Equal((Make.Box(-5, 20, -5, 14, 255, 14), true), Assert.Single(game.DeletedLiquids));
        }

        [Fact]
        public void WallsNeedTheLiquidOption()
        {
            game.Terrain.SetLiquid(15, 101, 3, 255);
            settings.BuildLiquidWalls = true;
            PitDialog dialog = Open();

            dialog.Delete();
            dialog.Delete();

            Assert.False(dialog.Content.BuildLiquidWalls);
            Assert.Empty(game.DeletedLiquids);
        }

        [Fact]
        public void MarkAndUnmarkNeverDelete()
        {
            PitDialog dialog = Open();

            dialog.Mark();
            dialog.Mark();
            dialog.Unmark();

            Assert.Empty(game.Deleted);
        }

        [Fact]
        public void NothingToDeleteWithoutDiggableBlocks()
        {
            game.Terrain.UnloadAll();
            PitDialog dialog = Open();

            dialog.Delete();
            dialog.Delete();

            Assert.Empty(game.Deleted);
            Assert.Contains("Nothing to delete", dialog.Content.Summary);
        }

        [Fact]
        public void LockedResearchPreventsDeletion()
        {
            PitDialog dialog = Open();
            dialog.Delete();
            game.IsResearchUnlocked = false;

            dialog.Delete();

            Assert.Empty(game.Deleted);
        }

        [Fact]
        public void ToggleSwitchesToFixedHeight()
        {
            PitDialog dialog = Open();

            dialog.ToggleDigToSurface();

            Assert.False(settings.DigToSurface);
            Assert.True(dialog.Content.ShowHeight);
            Assert.Contains("height 20 to 29", dialog.Content.Summary);
        }

        [Fact]
        public void MarkSendsThePitAndConfirms()
        {
            PitDialog dialog = Open();

            dialog.Mark();

            Assert.Equal((Make.Box(-5, 20, -5, 14, 100, 14), true), Assert.Single(game.Sent));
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
            settings.DigToSurface = false;

            Open().Unmark();

            Assert.Equal((Make.Box(-5, 20, -5, 14, 29, 14), false), Assert.Single(game.Sent));
        }

        [Fact]
        public void PartlyLoadedPitIsMarkedWithAWarning()
        {
            game.Terrain.UnloadAll();
            game.Terrain.Load(0, 0, surfaceY: 100);

            PitDialog dialog = Open();
            dialog.Mark();

            Assert.Contains("Only 1 of 4 chunks are loaded", dialog.Content.Summary);
            Assert.Single(game.Sent);
        }

        [Fact]
        public void UnmarkClearsAnEarlierLargerMark()
        {
            settings.Margin = 10;
            Open().Mark();
            settings.Margin = 5;
            PitDialog dialog = Open();
            Assert.Contains("Unmark also clears", dialog.Content.Summary);
            game.Sent.Clear();

            dialog.Unmark();

            Assert.Equal(
                new[] { (Make.Box(-5, 20, -5, 14, 255, 14), false), (Make.Box(-10, 20, -10, 19, 100, 19), false) },
                game.Sent);
            Assert.DoesNotContain("Unmark also clears", dialog.Content.Summary);
            Assert.Empty(memory.Get(5));
        }

        [Fact]
        public void UnmarkSendsOneBoxIfItCoversTheEarlierMark()
        {
            Open().Mark();
            settings.Margin = 10;
            game.Sent.Clear();

            PitDialog dialog = Open();
            Assert.DoesNotContain("Unmark also clears", dialog.Content.Summary);
            dialog.Unmark();

            Assert.Single(game.Sent);
        }

        [Fact]
        public void MarkingSmallerDoesNotForgetTheLargerMark()
        {
            PitDialog dialog = Open();
            dialog.ChangeMargin(5);
            dialog.Mark();
            dialog.ChangeMargin(-5);
            dialog.Mark();
            game.Sent.Clear();

            dialog.Unmark();

            Assert.Contains((Make.Box(-10, 20, -10, 19, 100, 19), false), game.Sent);
        }

        [Fact]
        public void EarlierMarksOfOtherDepositsAreKept()
        {
            settings.Margin = 10;
            Open().Mark();
            settings.Margin = 0;
            game.Sent.Clear();

            Deposit other = Make.Deposit();
            other.Id = 6;
            Open(other).Unmark();

            Assert.Single(game.Sent);
            Assert.Single(memory.Get(5));
        }

        [Fact]
        public void NothingIsRememberedIfNothingWasMarked()
        {
            game.Terrain.UnloadAll();

            Open().Mark();

            Assert.Empty(memory.Get(5));
        }

        // Regression: marks in unloaded terrain or above the current surface were left behind.
        [Fact]
        public void UnmarkCoversEverythingMarkedBeforeTheTerrainWasUnloaded()
        {
            Open().Mark();
            game.Terrain.UnloadAll();

            Open().Unmark();

            Assert.True(game.Sent[1].Box.Contains(game.Sent[0].Box, tolerance: 0));
        }

        // Regression: reported success although the game skips unloaded terrain.
        [Fact]
        public void MarkDoesNotReportSuccessIfThereIsNothingToDig()
        {
            game.Terrain.UnloadAll();
            PitDialog dialog = Open();

            dialog.Mark();

            Assert.Empty(game.Sent);
            Assert.DoesNotContain("Marked for excavation.", dialog.Content.Summary);
            Assert.Contains("Nothing to mark", dialog.Content.Summary);
        }

        // Regression: used the terrain from when the popup was last refreshed.
        [Fact]
        public void MarkUsesTheCurrentTerrain()
        {
            game.Terrain.UnloadAll();
            PitDialog dialog = Open();
            game.Terrain.LoadAll(surfaceY: 100);

            dialog.Mark();

            Assert.Equal(100, Assert.Single(game.Sent).Box.Max.Y);
        }
    }
}
