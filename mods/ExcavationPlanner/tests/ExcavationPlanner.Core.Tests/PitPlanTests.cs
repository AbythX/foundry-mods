using ExcavationPlanner.Core.Deposits;
using ExcavationPlanner.Core.Terrain;

using Xunit;

namespace ExcavationPlanner.Core.Tests;

public class PitPlanTests
{
    private readonly FakeTerrain _terrain = new FakeTerrain().LoadAll(surfaceY: 100);

    private BlockBox Plan(
        Deposit deposit, int margin = 0, int extraDepth = 0, bool digToSurface = false, int topY = 29) =>
        PitPlan.Create(deposit, new PitOptions(margin, extraDepth, digToSurface, topY), _terrain).Box;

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
    public void TopIsAWorldHeight()
    {
        Deposit higher = Make.Deposit();
        higher.Box = Make.Box(0, 30, 0, 9, 40, 9);

        Assert.Equal((70, 70), (Plan(Make.Deposit(), topY: 70).Max.Y, Plan(higher, topY: 70).Max.Y));
    }

    [Fact]
    public void TopIsLimitedToTheHighestLayer() =>
        Assert.Equal(255, Plan(Make.Deposit(), topY: 999).Max.Y);

    [Fact]
    public void TopIsNeverBelowTheFloor()
    {
        BlockBox box = Plan(Make.Deposit(), extraDepth: -32, topY: 30);

        Assert.Equal((52, 52), (box.Min.Y, box.Max.Y));
    }

    /// <summary>The pit starts on top of the reservoir, at height 25, and always has at least one layer.</summary>
    [Theory]
    [InlineData(24, 1)]
    [InlineData(25, 1)]
    [InlineData(26, 2)]
    [InlineData(29, 5)]
    public void ReservoirPitStartsOnItsTop(int topY, int expectedLayers) =>
        Assert.Equal(expectedLayers, Plan(Make.Deposit(DepositKind.Reservoir), topY: topY).SizeY);

    [Fact]
    public void DeeperReservoirPitCanEndAtItsTop()
    {
        BlockBox box = Plan(Make.Deposit(DepositKind.Reservoir), extraDepth: 5, topY: 24);

        Assert.Equal((20, 24), (box.Min.Y, box.Max.Y));
    }

    [Fact]
    public void DigsUpToTheHighestGroundInThePit()
    {
        _terrain.Set(-5, 110, 3, FakeTerrain.Dirt);
        _terrain.Set(-6, 120, 3, FakeTerrain.Dirt); // Outside

        Assert.Equal(110, Plan(Make.Deposit(), margin: 5, digToSurface: true).Max.Y);
    }

    [Fact]
    public void WithoutTerrainTheSurfaceIsTheDepositTop()
    {
        _terrain.UnloadAll();

        Assert.Equal(24, Plan(Make.Deposit(), digToSurface: true).Max.Y);
    }
}
