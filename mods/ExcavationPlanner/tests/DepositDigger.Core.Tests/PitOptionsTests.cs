using Xunit;

namespace DepositDigger.Core.Tests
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
        [InlineData(false, 3)]
        [InlineData(true, 8)]
        public void UsesTheDepthOfTheDepositType(bool isReservoir, int expected)
        {
            var settings = new FakeSettings { OrePatchExtraDepth = 3, ReservoirExtraDepth = 8 };

            Assert.Equal(expected, PitOptions.From(settings, isReservoir).ExtraDepth);
        }
    }
}
