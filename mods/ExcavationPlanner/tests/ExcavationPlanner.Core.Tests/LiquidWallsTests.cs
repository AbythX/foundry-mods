using System.Linq;

using ExcavationPlanner.Core.Liquids;
using ExcavationPlanner.Core.Terrain;

using Xunit;

namespace ExcavationPlanner.Core.Tests;

public class LiquidWallsTests
{
    private static readonly BlockBox Pit = Make.Box(5, 8, 5, 9, 15, 9);

    private readonly FakeTerrain _terrain = new FakeTerrain().LoadAll(surfaceY: 10);

    /// <summary>Fills layers 11 to 20 of the whole chunk.</summary>
    private void AddLake()
    {
        for (int x = 0; x < 32; x++)
        {
            for (int y = 11; y <= 20; y++)
            {
                for (int z = 0; z < 32; z++)
                {
                    _terrain.SetLiquid(x, y, z, 255);
                }
            }
        }
    }

    [Fact]
    public void CloseAllSidesAndTheTopButNotTheCorners()
    {
        AddLake();

        var walls = LiquidWalls.Find(_terrain, Pit);

        // 4 sides of 5 blocks, 5 layers of water (11 to 15), and the lid.
        Assert.Equal(4 * 5 * 5 + 5 * 5, walls.Count);
        Assert.Equal(walls.Count, walls.Select(wall => (wall.Pos.X, wall.Pos.Y, wall.Pos.Z)).Distinct().Count());
        Assert.All(walls, wall => Assert.False(Pit.Contains(new BlockBox(wall.Pos, wall.Pos), tolerance: 0)));
        Assert.Equal(25, walls.Count(wall => wall.Pos.Y == 16));
        Assert.All(walls, wall => Assert.Equal(FakeTerrain.Dirt, wall.Ground));
    }

    [Fact]
    public void NoLidAtTheTopOfTheWorld()
    {
        AddLake();

        Assert.Equal(4 * 5 * 10, LiquidWalls.Find(_terrain, Make.Box(5, 8, 5, 9, 255, 9)).Count);
    }

    [Fact]
    public void OnlyWhereLiquidTouchesThePit()
    {
        _terrain.SetLiquid(4, 11, 6, 1); // Touches
        _terrain.SetLiquid(3, 11, 6, 255); // One block away
        _terrain.SetLiquid(4, 11, 4, 255); // Corner
        _terrain.SetLiquid(6, 11, 6, 255); // Inside
        _terrain.SetLiquid(4, 10, 6, 255); // In a solid block

        LiquidWalls.WallBlock wall = Assert.Single(LiquidWalls.Find(_terrain, Pit));

        Assert.Equal((4, 11, 6), (wall.Pos.X, wall.Pos.Y, wall.Pos.Z));
    }

    [Fact]
    public void SkipsGroundThatCannotBeDug()
    {
        _terrain.Set(4, 10, 6, FakeTerrain.Ore);
        _terrain.SetLiquid(4, 11, 6, 255);

        Assert.Equal(FakeTerrain.Dirt, Assert.Single(LiquidWalls.Find(_terrain, Pit)).Ground);
    }

    [Fact]
    public void WithoutGroundBelowUsesTheGroundOfAnotherWall()
    {
        for (int y = 0; y <= 10; y++)
        {
            _terrain.Set(4, y, 6, FakeTerrain.Air);
        }

        _terrain.SetLiquid(4, 11, 6, 255);
        Assert.Empty(LiquidWalls.Find(_terrain, Pit));

        _terrain.SetLiquid(4, 11, 7, 255);

        Assert.Equal(new[] { FakeTerrain.Dirt, FakeTerrain.Dirt }, LiquidWalls.Find(_terrain, Pit).Select(wall => wall.Ground));
    }

    [Fact]
    public void NothingInUnloadedTerrain()
    {
        AddLake();
        _terrain.UnloadAll();

        Assert.Empty(LiquidWalls.Find(_terrain, Pit));
    }

    [Fact]
    public void ChunksAtTheEdgeAreWalledOff()
    {
        AddLake(); // Only in chunk 0, 0
        BlockBox pit = Make.Box(-5, 8, 5, 4, 15, 9);
        int count = LiquidWalls.Find(_terrain, pit).Count;

        // Two sides of 5 blocks and one end of 5 blocks, 5 layers of water, and the lid.
        Assert.Equal((5 + 5 + 5) * 5 + 5 * 5, count);

        // Now chunk 0, 0 is at the edge and stays, so its water needs a wall towards the rest of the pit.
        _terrain.UnloadAll();
        for (int x = -2; x <= 0; x++)
        {
            for (int z = -1; z <= 1; z++)
            {
                _terrain.Load(x, z, surfaceY: 10);
            }
        }

        var walls = LiquidWalls.Find(_terrain, pit);
        Assert.Equal(5 * 5, walls.Count);
        Assert.All(walls, wall => Assert.Equal(0, wall.Pos.X));
    }

    [Fact]
    public void NoWallsBetweenSelectedChunks()
    {
        AddLake(); // Only in chunk 0, 0

        // The lake is inside the area.
        Assert.Empty(LiquidWalls.Find(_terrain, new[] { new ChunkPos(0, 0), new ChunkPos(-1, 0) }, 8));

        // One side, 32 blocks wide and 10 high.
        Assert.Equal(32 * 10, LiquidWalls.Find(_terrain, new[] { new ChunkPos(-1, 0) }, 8).Count);

        // Two sides around an inner corner. The corner block belongs to both, but is only built once.
        var walls = LiquidWalls.Find(
            _terrain, new[] { new ChunkPos(-1, 0), new ChunkPos(0, -1), new ChunkPos(-1, -1) }, 8);
        Assert.Equal((32 + 32 - 1) * 10, walls.Count);
    }

    [Fact]
    public void AreaOnlyReadsLiquidsNextToItsOuterSides()
    {
        var chunks = new System.Collections.Generic.List<ChunkPos>();
        for (int x = -2; x <= 2; x++)
        {
            for (int z = -2; z <= 2; z++)
            {
                chunks.Add(new ChunkPos(x, z));
            }
        }

        LiquidWalls.Find(_terrain, chunks, 8);

        Assert.Equal(4 * 5, _terrain.LiquidReads);
    }

    [Theory]
    [InlineData(5, 9, 7, true)] // Outer side
    [InlineData(9, 9, 7, false)] // Side next to a selected chunk
    [InlineData(7, 15, 7, true)] // Top
    [InlineData(7, 9, 7, false)]
    public void OpenBorderIsTheTopAndTheGivenSides(int x, int y, int z, bool expected) =>
        Assert.Equal(expected, LiquidWalls.IsAtOpenBorder(Pit, LiquidWalls.Sides.MinX, x, y, z));
}
