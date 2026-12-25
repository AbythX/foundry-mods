using ExcavationPlanner.Core.Terrain;

using Xunit;

namespace ExcavationPlanner.Core.Tests;

public class TerrainScanTests
{
    private readonly FakeTerrain _terrain = new();

    [Fact]
    public void CountsOnlyBlocksInsideTheBox()
    {
        _terrain.Load(0, 0, surfaceY: 100);

        TerrainScan.Result result = TerrainScan.Scan(_terrain, Make.Box(1, 99, 2, 3, 105, 5));

        Assert.Equal(3 * 4 * 2, result.DiggableBlocks);
        Assert.Equal(100, result.HighestBlock);
    }

    [Fact]
    public void FindsBlocksAcrossChunkBordersAndNegativeCoordinates()
    {
        for (int x = -2; x <= 1; x++)
        {
            for (int z = -2; z <= 1; z++)
            {
                _terrain.Load(x, z, surfaceY: -1);
            }
        }

        // Both corners, both sides of the chunk border at 0, and one block outside.
        _terrain.Set(-33, 10, -33, FakeTerrain.Dirt);
        _terrain.Set(-1, 11, -1, FakeTerrain.Dirt);
        _terrain.Set(0, 12, 0, FakeTerrain.Dirt);
        _terrain.Set(31, 13, 31, FakeTerrain.Dirt);
        _terrain.Set(-34, 14, -33, FakeTerrain.Dirt);

        TerrainScan.Result result = TerrainScan.Scan(_terrain, Make.Box(-33, 0, -33, 31, 255, 31));

        Assert.Equal(4, result.DiggableBlocks);
        Assert.Equal(13, result.HighestBlock);
        Assert.Equal((9, 9), (result.LoadedChunks, result.TotalChunks));
    }

    [Fact]
    public void ReportsMissingChunks()
    {
        _terrain.Load(0, 0, surfaceY: 10);

        TerrainScan.Result result = TerrainScan.Scan(_terrain, Make.Box(0, 10, 0, 32, 10, 0));

        Assert.Equal((1, 2), (result.LoadedChunks, result.TotalChunks));
        Assert.Equal(32, result.DiggableBlocks);
    }

    [Fact]
    public void HasNoHighestBlockInAir()
    {
        _terrain.Load(0, 0, surfaceY: -1);

        TerrainScan.Result result = TerrainScan.Scan(_terrain, Make.Box(0, 0, 0, 31, 255, 31));

        Assert.Equal(-1, result.HighestBlock);
        Assert.Equal(0, result.DiggableBlocks);
    }

    [Fact]
    public void OreIsNotDiggableButCountsAsSurface()
    {
        _terrain.Load(0, 0, surfaceY: 10);
        _terrain.Set(0, 11, 0, FakeTerrain.Ore);

        TerrainScan.Result result = TerrainScan.Scan(_terrain, Make.Box(0, 10, 0, 0, 20, 0));

        Assert.Equal(1, result.DiggableBlocks);
        Assert.Equal(11, result.HighestBlock);
    }

    [Fact]
    public void BuildingsAreNotSurface()
    {
        _terrain.Load(0, 0, surfaceY: 10);
        _terrain.Set(0, 50, 0, FakeTerrain.Building);

        Assert.Equal(10, TerrainScan.Scan(_terrain, Make.Box(0, 0, 0, 0, 255, 0)).HighestBlock);
    }

    [Fact]
    public void LooksUpEachBlockTypeOnceAndNeverAir()
    {
        _terrain.Load(0, 0, surfaceY: 10);
        _terrain.Set(0, 5, 0, FakeTerrain.Ore);

        TerrainScan.Scan(_terrain, Make.Box(0, 0, 0, 31, 255, 31));

        Assert.Equal(new[] { FakeTerrain.Dirt, FakeTerrain.Ore }, _terrain.DiggableLookups);
    }

    [Fact]
    public void CountsLiquidsInAirOnlyOnRequest()
    {
        _terrain.Load(0, 0, surfaceY: 10);
        _terrain.SetLiquid(1, 11, 1, 255);
        _terrain.SetLiquid(2, 11, 1, 1);
        _terrain.SetLiquid(3, 10, 1, 255); // Inside a solid block
        _terrain.SetLiquid(9, 11, 1, 255); // Outside the box
        BlockBox box = Make.Box(0, 0, 0, 8, 20, 8);

        Assert.Equal(2, TerrainScan.Scan(_terrain, box, countLiquids: true).LiquidBlocks);
        Assert.Equal(0, TerrainScan.Scan(_terrain, box).LiquidBlocks);
    }

    [Fact]
    public void IgnoresHeightsOutsideTheWorld()
    {
        _terrain.Load(0, 0, surfaceY: 255);

        Assert.Equal(256, TerrainScan.Scan(_terrain, Make.Box(0, -10, 0, 0, 300, 0)).DiggableBlocks);
    }
}
