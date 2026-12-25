using System.Linq;
using Xunit;

namespace ExcavationPlanner.Core.Tests
{
    public class LiquidWallsTests
    {
        private static readonly BlockBox Pit = Make.Box(5, 8, 5, 9, 15, 9);

        private readonly FakeTerrain terrain = new FakeTerrain().Load(0, 0, surfaceY: 10);

        /// <summary>Fills layers 11 to 20 of the whole chunk.</summary>
        private void AddLake()
        {
            for (int x = 0; x < 32; x++)
            {
                for (int y = 11; y <= 20; y++)
                {
                    for (int z = 0; z < 32; z++)
                    {
                        terrain.SetLiquid(x, y, z, 255);
                    }
                }
            }
        }

        [Fact]
        public void CloseAllSidesAndTheTopButNotTheCorners()
        {
            AddLake();

            var walls = LiquidWalls.Find(terrain, Pit);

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

            Assert.Equal(4 * 5 * 10, LiquidWalls.Find(terrain, Make.Box(5, 8, 5, 9, 255, 9)).Count);
        }

        [Fact]
        public void OnlyWhereLiquidTouchesThePit()
        {
            terrain.SetLiquid(4, 11, 6, 1); // Touches
            terrain.SetLiquid(3, 11, 6, 255); // One block away
            terrain.SetLiquid(4, 11, 4, 255); // Corner
            terrain.SetLiquid(6, 11, 6, 255); // Inside
            terrain.SetLiquid(4, 10, 6, 255); // In a solid block

            LiquidWalls.WallBlock wall = Assert.Single(LiquidWalls.Find(terrain, Pit));

            Assert.Equal((4, 11, 6), (wall.Pos.X, wall.Pos.Y, wall.Pos.Z));
        }

        [Fact]
        public void SkipsGroundThatCannotBeDug()
        {
            terrain.Set(4, 10, 6, FakeTerrain.Ore);
            terrain.SetLiquid(4, 11, 6, 255);

            Assert.Equal(FakeTerrain.Dirt, Assert.Single(LiquidWalls.Find(terrain, Pit)).Ground);
        }

        [Fact]
        public void WithoutGroundBelowUsesTheGroundOfAnotherWall()
        {
            for (int y = 0; y <= 10; y++)
            {
                terrain.Set(4, y, 6, FakeTerrain.Air);
            }
            terrain.SetLiquid(4, 11, 6, 255);
            Assert.Empty(LiquidWalls.Find(terrain, Pit));

            terrain.SetLiquid(4, 11, 7, 255);

            Assert.Equal(new[] { FakeTerrain.Dirt, FakeTerrain.Dirt }, LiquidWalls.Find(terrain, Pit).Select(wall => wall.Ground));
        }

        [Fact]
        public void NothingInUnloadedTerrain()
        {
            AddLake();
            terrain.UnloadAll();

            Assert.Empty(LiquidWalls.Find(terrain, Pit));
        }
    }
}
