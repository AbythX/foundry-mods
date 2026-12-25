using ExcavationPlanner.Core.Terrain;

using Xunit;

namespace ExcavationPlanner.Core.Tests;

public class WorldEdgeTests
{
    private readonly FakeTerrain _terrain = new();

    [Fact]
    public void EveryMissingNeighborMakesAnEdge()
    {
        for (int x = -1; x <= 1; x++)
        {
            for (int z = -1; z <= 1; z++)
            {
                _terrain.UnloadAll();
                LoadAround(except: new ChunkPos(x, z));

                Assert.True(WorldEdge.IsAtEdge(_terrain, new ChunkPos(0, 0)), $"{x}, {z}");
            }
        }
    }

    [Fact]
    public void NoEdgeIfAllNeighborsExist()
    {
        LoadAround(except: null);

        Assert.False(WorldEdge.IsAtEdge(_terrain, new ChunkPos(0, 0)));
    }

    [Fact]
    public void InnerChunksLeaveOutTheEdge()
    {
        _terrain.LoadAll(surfaceY: 10); // Up to chunk 4

        Assert.Equal(
            new[] { new ChunkPos(2, 0), new ChunkPos(3, 0) },
            WorldEdge.GetInnerChunks(_terrain, Make.Box(64, 0, 0, 180, 10, 5)));
    }

    private void LoadAround(ChunkPos? except)
    {
        for (int x = -1; x <= 1; x++)
        {
            for (int z = -1; z <= 1; z++)
            {
                if (!new ChunkPos(x, z).Equals(except))
                {
                    _terrain.Load(x, z, surfaceY: 10);
                }
            }
        }
    }
}
