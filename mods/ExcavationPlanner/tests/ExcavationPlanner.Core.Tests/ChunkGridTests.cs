using System.Linq;

using ExcavationPlanner.Core.Terrain;

using Xunit;

namespace ExcavationPlanner.Core.Tests;

public class ChunkGridTests
{
    [Fact]
    public void BlockInTheMiddleOnlyTouchesItsOwnChunk() =>
        Assert.Equal(new[] { new ChunkPos(-1, 0) }, ChunkGrid.GetChunksAround(new BlockPos(-16, 5, 16), 32));

    [Fact]
    public void BlockAtTheBorderAlsoTouchesTheNextChunk()
    {
        Assert.Equal(
            new[] { new ChunkPos(-1, 0), new ChunkPos(0, 0) },
            ChunkGrid.GetChunksAround(new BlockPos(-1, 5, 16), 32));
        Assert.Equal(
            new[] { new ChunkPos(0, -1), new ChunkPos(0, 0) },
            ChunkGrid.GetChunksAround(new BlockPos(16, 5, 0), 32));
    }

    [Fact]
    public void BlockInTheCornerTouchesFourChunks() =>
        Assert.Equal(4, ChunkGrid.GetChunksAround(new BlockPos(31, 5, 31), 32).Distinct().Count());
}
