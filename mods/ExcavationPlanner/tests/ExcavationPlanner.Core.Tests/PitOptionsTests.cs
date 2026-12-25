using Xunit;

namespace ExcavationPlanner.Core.Tests
{
    public class PitOptionsTests
    {
        [Theory]
        [InlineData(-1, 0)]
        [InlineData(0, 0)]
        [InlineData(64, 64)]
        [InlineData(65, 64)]
        public void LimitsMargin(int value, int expected) =>
            Assert.Equal(expected, new PitOptions(value, 0, true, 0).Margin);

        [Theory]
        [InlineData(-33, -32)]
        [InlineData(-32, -32)]
        [InlineData(64, 64)]
        [InlineData(65, 64)]
        public void LimitsExtraDepth(int value, int expected) =>
            Assert.Equal(expected, new PitOptions(0, value, true, 0).ExtraDepth);

        [Theory]
        [InlineData(-1, 0)]
        [InlineData(0, 0)]
        [InlineData(200, 200)]
        [InlineData(201, 200)]
        public void LimitsHeight(int value, int expected) =>
            Assert.Equal(expected, new PitOptions(0, 0, false, value).HeightAboveDeposit);

        [Theory]
        [InlineData((int)DepositKind.OrePatch, 3)]
        [InlineData((int)DepositKind.Reservoir, 8)]
        [InlineData((int)DepositKind.OreVein, -90)]
        public void UsesTheDepthOfTheDepositKind(int kind, int expected)
        {
            var settings = new FakeSettings { OrePatchExtraDepth = 3, ReservoirExtraDepth = 8, OreVeinExtraDepth = -90 };

            Assert.Equal(expected, PitOptions.From(settings, (DepositKind)kind).ExtraDepth);
        }

        [Theory]
        [InlineData(-201, -200)]
        [InlineData(-200, -200)]
        [InlineData(1, 0)]
        public void VeinPitsCanOnlyEndHigher(int value, int expected) =>
            Assert.Equal(expected, new PitOptions(0, value, true, 0, DepositKind.OreVein).ExtraDepth);
    }
}
