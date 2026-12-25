using System.Linq;
using Xunit;

namespace ExcavationPlanner.Core.Tests
{
    public class AreaDialogTests
    {
        private const int Layer = 32 * 32;

        private readonly FakeGame game = new();

        public AreaDialogTests() => game.Terrain.LoadAll(surfaceY: 100);

        private readonly FakeSettings settings = new();

        private AreaDialog Open() => new(game, settings);

        private static ChunkPos At(int x, int z) => new(x, z);

        [Fact]
        public void StartsAtTheGroundBelowThePlayer()
        {
            AreaDialog dialog = Open();

            Assert.Equal(50, dialog.BaselineY);
            Assert.Contains("Drag over the map", dialog.Summary);
        }

        [Fact]
        public void DragInAnyDirectionSelectsTheRectangle()
        {
            AreaDialog dialog = Open();

            dialog.Add(At(1, 0), At(-1, -1));

            Assert.Equal(
                new[] { At(-1, -1), At(0, -1), At(1, -1), At(-1, 0), At(0, 0), At(1, 0) }, dialog.SelectedChunks);
            Assert.Contains("6 chunks", dialog.Summary);
            Assert.Contains($"Blocks to dig: {6 * 50 * Layer:N0}", dialog.Summary);
        }

        [Fact]
        public void RemoveAndToggleChangeTheSelection()
        {
            AreaDialog dialog = Open();
            dialog.Add(At(0, 0), At(2, 0));

            dialog.Remove(At(2, 1), At(1, -1));
            dialog.Toggle(At(0, 0));
            dialog.Toggle(At(3, 3));

            Assert.Equal(new[] { At(3, 3) }, dialog.SelectedChunks);
        }

        [Fact]
        public void TooManyChunksAreRejectedAsAWhole()
        {
            AreaDialog dialog = Open();
            dialog.Add(At(0, 0), At(15, 15));
            Assert.Equal(256, dialog.SelectedChunks.Count());

            dialog.Add(At(0, 0), At(16, 0));

            Assert.Equal(256, dialog.SelectedChunks.Count());
            Assert.Contains("up to 256 chunks", dialog.Summary);
        }

        [Fact]
        public void TheLimitCanBeRaised()
        {
            settings.MaxAreaChunks = 1024;
            AreaDialog dialog = Open();

            dialog.Add(At(0, 0), At(31, 31));
            Assert.Equal(1024, dialog.SelectedChunks.Count());

            dialog.Toggle(At(32, 0));
            Assert.Equal(1024, dialog.SelectedChunks.Count());
            Assert.Contains($"up to {1024:N0} chunks. The mod settings can raise this.", dialog.Summary);
        }

        [Theory]
        [InlineData(1000000, 4096)]
        [InlineData(-5, 16)]
        public void TheLimitHasARange(int setting, int expected)
        {
            settings.MaxAreaChunks = setting;
            AreaDialog dialog = Open();

            dialog.Add(At(0, 0), At(expected - 1, 0));
            Assert.Equal(expected, dialog.SelectedChunks.Count());

            dialog.Add(At(0, 1), At(0, 1));
            Assert.Equal(expected, dialog.SelectedChunks.Count());
        }

        [Fact]
        public void ALowerLimitKeepsTheSelection()
        {
            AreaDialog dialog = Open();
            dialog.Add(At(0, 0), At(9, 9));
            settings.MaxAreaChunks = 16;

            dialog.Add(At(0, 0), At(1, 1));

            Assert.Equal(100, dialog.SelectedChunks.Count());
            Assert.DoesNotContain("too much", dialog.Summary);
        }

        [Fact]
        public void BuildingWarningFollowsTheBaseline()
        {
            game.Building = new BlockPos(5, 54, 5);
            AreaDialog dialog = Open();
            dialog.Add(At(0, 0), At(0, 0));
            Assert.Contains("with buildings", dialog.Summary);

            dialog.ChangeBaseline(5);
            Assert.DoesNotContain("with buildings", dialog.Summary);

            dialog.ChangeBaseline(-5);
            Assert.Contains("with buildings", dialog.Summary);
        }

        [Fact]
        public void HugeRectangleIsRejected()
        {
            AreaDialog dialog = Open();

            dialog.Add(At(-1000000, -1000000), At(1000000, 1000000));

            Assert.Empty(dialog.SelectedChunks);
            Assert.Contains("too much", dialog.Summary);
        }

        [Fact]
        public void MarkKeepsTheBaselineLayerAndSendsOneBoxPerChunk()
        {
            AreaDialog dialog = Open();
            dialog.Add(At(-1, 0), At(0, 0));

            dialog.Mark();

            var (boxes, mark) = Assert.Single(game.SentAreas);
            Assert.True(mark);
            Assert.Equal(new[] { Make.Box(-32, 51, 0, -1, 100, 31), Make.Box(0, 51, 0, 31, 100, 31) }, boxes);
            Assert.Contains("Marking 2 chunks", dialog.Summary);
        }

        [Fact]
        public void MarkEndsAtTheHighestBlockOfEachChunk()
        {
            game.Terrain.Set(3, 120, 3, FakeTerrain.Dirt);
            game.Terrain.Set(3, 130, 3, FakeTerrain.Ore);
            game.Terrain.Load(1, 0, surfaceY: 50);
            AreaDialog dialog = Open();
            dialog.Add(At(0, 0), At(1, 0));

            dialog.Mark();

            Assert.Equal(new[] { Make.Box(0, 51, 0, 31, 120, 31) }, Assert.Single(game.SentAreas).Boxes);
        }

        [Fact]
        public void MarkUsesTheCurrentTerrain()
        {
            AreaDialog dialog = Open();
            dialog.Add(At(0, 0), At(0, 0));
            game.Terrain.Load(0, 0, surfaceY: 80);

            dialog.Mark();

            Assert.Equal(80, Assert.Single(game.SentAreas).Boxes[0].Max.Y);
        }

        [Fact]
        public void NothingAboveTheBaselineMarksNothing()
        {
            game.PlayerGroundY = 100;
            AreaDialog dialog = Open();
            dialog.Mark();
            dialog.Add(At(0, 0), At(0, 0));
            dialog.Mark();

            Assert.Empty(game.SentAreas);
            Assert.Contains("Nothing to mark", dialog.Summary);
        }

        [Fact]
        public void UnmarkCoversTheFullHeightAlsoOfUnloadedChunks()
        {
            game.Terrain.UnloadAll();
            AreaDialog dialog = Open();
            dialog.Unmark();
            Assert.Empty(game.SentAreas);
            dialog.Add(At(0, 0), At(0, 0));

            dialog.Unmark();

            var (boxes, mark) = Assert.Single(game.SentAreas);
            Assert.False(mark);
            Assert.Equal(new[] { Make.Box(0, 0, 0, 31, 255, 31) }, boxes);
        }

        [Fact]
        public void UnloadedChunksAreSkippedWithAWarning()
        {
            AreaDialog dialog = Open();
            dialog.Add(At(4, 0), At(5, 0));
            Assert.Contains("1 chunk not loaded", dialog.Summary);

            dialog.Mark();

            Assert.Single(Assert.Single(game.SentAreas).Boxes);
        }

        [Fact]
        public void OpeningAgainKeepsTheSelectionAndReadsTheTerrain()
        {
            AreaDialog dialog = Open();
            dialog.Add(At(5, 0), At(5, 0));
            dialog.ChangeBaseline(5);
            game.Terrain.Load(5, 0, surfaceY: 60);
            game.PlayerGroundY = 20;

            dialog.Open();

            Assert.Equal(55, dialog.BaselineY);
            Assert.Contains($"Blocks to dig: {5 * Layer:N0}", dialog.Summary);
            Assert.DoesNotContain("not loaded", dialog.Summary);

            dialog.Clear();
            dialog.Open();
            Assert.Equal(20, dialog.BaselineY);
        }

        [Fact]
        public void BaselineIsLimited()
        {
            AreaDialog dialog = Open();

            dialog.ChangeBaseline(-1000);
            Assert.Equal(0, dialog.BaselineY);

            dialog.ChangeBaseline(1000);
            dialog.Add(At(0, 0), At(0, 0));
            Assert.Equal(254, dialog.BaselineY);
        }

        [Fact]
        public void HardBlocksAreCountedOnlyAboveTheBaseline()
        {
            game.Terrain.Set(0, 50, 0, FakeTerrain.HardRock);
            game.Terrain.Set(0, 51, 0, FakeTerrain.HardRock);
            AreaDialog dialog = Open();

            dialog.Add(At(0, 0), At(0, 0));

            Assert.Contains("1 blocks are too hard", dialog.Summary);
            Assert.Contains($"Blocks to dig: {50 * Layer - 1:N0}", dialog.Summary);
        }

        [Theory]
        [InlineData(51, false)]
        [InlineData(52, true)]
        public void WarnsOnlyAboutBuildingsThatLoseTheirGround(int buildingY, bool isWarning)
        {
            game.Building = new BlockPos(5, buildingY, 5);
            AreaDialog dialog = Open();

            dialog.Add(At(0, 0), At(1, 0));

            Assert.Equal(isWarning, dialog.Summary.Contains("1 chunk with buildings above the baseline"));
        }

        [Fact]
        public void DeletingIsHiddenAndBlockedUnlessAllowed()
        {
            game.Terrain.SetLiquid(3, 110, 3, 255);
            settings.DeleteLiquids = settings.BuildLiquidWalls = true;
            settings.AllowDelete = false;
            AreaDialog dialog = Open();
            dialog.Add(At(0, 0), At(0, 0));

            dialog.Delete();
            dialog.Delete();

            Assert.False(dialog.ShowDelete || dialog.DeleteLiquids || dialog.BuildLiquidWalls);
            Assert.DoesNotContain("iquid", dialog.Summary);
            Assert.Empty(game.Deleted);
            Assert.Empty(game.DeletedAreaLiquids);
        }

        [Fact]
        public void DeleteNeedsASecondClickAndDeletesWhatMarkWouldMark()
        {
            AreaDialog dialog = Open();
            dialog.Add(At(-1, 0), At(0, 0));

            dialog.Delete();
            Assert.Empty(game.Deleted);
            Assert.Equal("Really delete?", dialog.DeleteLabel);
            Assert.Contains($"This deletes {2 * 50 * Layer:N0} blocks", dialog.Summary);

            dialog.Delete();
            Assert.Equal(new[] { Make.Box(-32, 51, 0, -1, 100, 31), Make.Box(0, 51, 0, 31, 100, 31) }, game.Deleted);
            Assert.Empty(game.DeletedAreaLiquids);
            Assert.Equal("Delete", dialog.DeleteLabel);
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
                Assert.Equal("Delete", dialog.DeleteLabel);
            }

            Assert.Empty(game.Deleted);
        }

        [Fact]
        public void NothingToDelete()
        {
            AreaDialog dialog = Open();
            dialog.Delete();
            dialog.Delete();

            Assert.Empty(game.Deleted);
            Assert.Equal("Delete", dialog.DeleteLabel);
        }

        [Fact]
        public void LiquidsAreCountedAboveTheBaselineAndDeletedInLoadedChunks()
        {
            game.Terrain.SetLiquid(3, 110, 3, 255);
            game.Terrain.SetLiquid(3, 111, 3, 1);
            game.Terrain.Set(3, 40, 3, FakeTerrain.Air);
            game.Terrain.SetLiquid(3, 40, 3, 255);
            AreaDialog dialog = Open();
            dialog.Add(At(0, 0), At(0, 0));
            dialog.Add(At(5, 0), At(5, 0));
            Assert.DoesNotContain("Liquid", dialog.Summary);

            dialog.ToggleDeleteLiquids();
            Assert.Contains("Liquid to delete: 2 blocks", dialog.Summary);
            dialog.Delete();
            dialog.Delete();

            var (chunks, minY, walls) = Assert.Single(game.DeletedAreaLiquids);
            Assert.Equal(new[] { At(0, 0) }, chunks);
            Assert.Equal((51, false), (minY, walls));
        }

        [Fact]
        public void WallsAreRequestedIfLiquidTouchesTheArea()
        {
            game.Terrain.SetLiquid(0, 101, 3, 255); // Next to chunk -1, 0
            settings.DeleteLiquids = true;
            AreaDialog dialog = Open();
            dialog.Add(At(-1, 0), At(-1, 0));

            dialog.ToggleLiquidWalls();
            Assert.Contains("Walls to keep liquids out: 1 blocks", dialog.Summary);
            dialog.Delete();
            dialog.Delete();

            Assert.True(Assert.Single(game.DeletedAreaLiquids).Walls);
        }
    }
}
