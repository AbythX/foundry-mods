using Xunit;

namespace ExcavationPlanner.Core.Tests
{
    public class PitPlanTests
    {
        private readonly FakeTerrain terrain = new FakeTerrain().LoadAll(surfaceY: 100);

        private BlockBox Plan(
            Deposit deposit, int margin = 0, int extraDepth = 0, bool digToSurface = false, int height = 5) =>
            PitPlan.Create(deposit, new PitOptions(margin, extraDepth, digToSurface, height), terrain).Box;

        [Fact]
        public void MarginIsAddedOnAllSides() =>
            Assert.Equal(Make.Box(-7, 20, -7, 16, 29, 16), Plan(Make.Deposit(), margin: 7));

        [Theory]
        [InlineData(4, 16)]
        [InlineData(-3, 23)]
        [InlineData(64, 1)] // Never below the lowest layer
        public void ExtraDepthMovesTheFloor(int extraDepth, int expectedFloor) =>
            Assert.Equal(expectedFloor, Plan(Make.Deposit(), extraDepth: extraDepth).Min.Y);

        [Fact]
        public void TopStaysInsideTheWorld() => Assert.Equal(224, Plan(Make.Deposit(), height: 200).Max.Y);

        [Fact]
        public void TopIsLimitedToTheHighestLayer()
        {
            Deposit deposit = Make.Deposit();
            deposit.Box = Make.Box(0, 200, 0, 9, 210, 9);

            Assert.Equal(255, Plan(deposit, height: 200).Max.Y);
        }

        [Fact]
        public void TopIsNeverBelowTheFloor()
        {
            BlockBox box = Plan(Make.Deposit(), extraDepth: -32, height: 0);

            Assert.Equal((52, 52), (box.Min.Y, box.Max.Y));
        }

        /// <summary>Height counts from the reservoir's top. A pit always has at least one layer.</summary>
        [Theory]
        [InlineData(0, 1)]
        [InlineData(1, 1)]
        [InlineData(2, 2)]
        [InlineData(5, 5)]
        public void ReservoirHeightCountsFromItsTop(int height, int expectedLayers) =>
            Assert.Equal(expectedLayers, Plan(Make.Deposit(DepositKind.Reservoir), height: height).SizeY);

        /// <summary>With extra depth, height 0 digs around the reservoir exactly up to its top.</summary>
        [Fact]
        public void ReservoirHeightZeroEndsAtItsTopIfDeeper()
        {
            BlockBox box = Plan(Make.Deposit(DepositKind.Reservoir), extraDepth: 5, height: 0);

            Assert.Equal((20, 24), (box.Min.Y, box.Max.Y));
        }

        [Fact]
        public void DigsUpToTheHighestGroundInThePit()
        {
            terrain.Set(-5, 110, 3, FakeTerrain.Dirt);
            terrain.Set(-6, 120, 3, FakeTerrain.Dirt); // Outside

            Assert.Equal(110, Plan(Make.Deposit(), margin: 5, digToSurface: true).Max.Y);
        }

        [Fact]
        public void WithoutTerrainTheSurfaceIsTheDepositTop()
        {
            terrain.UnloadAll();

            Assert.Equal(24, Plan(Make.Deposit(), digToSurface: true).Max.Y);
        }
    }
}
