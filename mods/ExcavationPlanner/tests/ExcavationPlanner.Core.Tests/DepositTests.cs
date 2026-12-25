using Xunit;

namespace ExcavationPlanner.Core.Tests
{
    public class DepositTests
    {
        [Fact]
        public void BoxFromSizeHasInclusiveCorners()
        {
            BlockBox box = BlockBox.FromSize(new BlockPos(-3, 10, 5), 4, 1, 2);

            Assert.Equal(Make.Box(-3, 10, 5, 0, 10, 6), box);
            Assert.Equal((4, 1, 2), (box.SizeX, box.SizeY, box.SizeZ));
        }

        [Fact]
        public void OreFloorIsTheLowestLayer() => Assert.Equal(20, Make.Deposit().DefaultFloorY);

        [Fact]
        public void ReservoirFloorIsAboveTheTop() => Assert.Equal(25, Make.Deposit(DepositKind.Reservoir).DefaultFloorY);

        [Fact]
        public void VeinFloorIsTheBottomOfTheWorld() => Assert.Equal(0, Make.Vein().DefaultFloorY);

        [Theory]
        [InlineData(0, 0)] // Same box
        [InlineData(2, 2)] // Smaller
        [InlineData(-1, -1)] // One block larger on every side
        public void UsesPlausibleLiveBox(int minInset, int maxInset)
        {
            Deposit deposit = Make.Deposit();
            BlockBox live = Make.Box(minInset, 20 + minInset, minInset, 9 - maxInset, 24 - maxInset, 9 - maxInset);

            Assert.True(deposit.TryUseLiveBox(live));
            Assert.Equal(live, deposit.Box);
        }

        [Theory]
        [InlineData(-2, 20, 0, 9, 24, 9)]
        [InlineData(0, 18, 0, 9, 24, 9)]
        [InlineData(0, 20, -2, 9, 24, 9)]
        [InlineData(0, 20, 0, 11, 24, 9)]
        [InlineData(0, 20, 0, 9, 26, 9)]
        [InlineData(0, 20, 0, 9, 24, 11)]
        [InlineData(5, 20, 0, 4, 24, 9)] // Empty
        public void RejectsImplausibleLiveBox(int minX, int minY, int minZ, int maxX, int maxY, int maxZ)
        {
            Deposit deposit = Make.Deposit();
            BlockBox before = deposit.Box;

            Assert.False(deposit.TryUseLiveBox(Make.Box(minX, minY, minZ, maxX, maxY, maxZ)));
            Assert.Equal(before, deposit.Box);
        }
    }
}
