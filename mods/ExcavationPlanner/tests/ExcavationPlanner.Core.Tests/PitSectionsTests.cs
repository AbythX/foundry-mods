using System.Collections.Generic;
using System.Linq;

using ExcavationPlanner.Core.Shared;
using ExcavationPlanner.Core.Terrain;

using Xunit;

namespace ExcavationPlanner.Core.Tests;

public class PitSectionsTests
{
    private readonly FakeTerrain _terrain = new FakeTerrain().LoadAll(surfaceY: 100);

    [Fact]
    public void CoverEveryBlockExactlyOnce()
    {
        BlockBox pit = Make.Box(-40, 71, -3, 35, 100, 33);
        var seen = new HashSet<(int, int, int)>();

        foreach (BlockBox section in PitSections.Split(_terrain, pit))
        {
            Assert.True(pit.Contains(section, tolerance: 0));
            Assert.InRange(section.SizeY, 1, PitSections.Height);
            // A section must not cross a chunk border.
            Assert.Equal(section.Min.X >> 5, section.Max.X >> 5);
            Assert.Equal(section.Min.Z >> 5, section.Max.Z >> 5);
            for (int x = section.Min.X; x <= section.Max.X; x++)
            {
                for (int y = section.Min.Y; y <= section.Max.Y; y++)
                {
                    for (int z = section.Min.Z; z <= section.Max.Z; z++)
                    {
                        Assert.True(seen.Add((x, y, z)));
                    }
                }
            }
        }

        Assert.Equal(pit.SizeX * pit.SizeY * pit.SizeZ, seen.Count);
    }

    [Fact]
    public void GoFromTopToBottom()
    {
        int[] tops = PitSections.Split(_terrain, Make.Box(0, 81, 0, 5, 100, 5)).Select(section => section.Max.Y).ToArray();

        Assert.Equal(new[] { 100, 92, 84 }, tops);
    }

    [Fact]
    public void ProgressAlsoCountsSkippedSections()
    {
        BlockBox pit = Make.Box(-40, 71, -3, 35, 200, 33); // The upper half is air.
        var progress = new WorkProgress(PitSections.Count(_terrain, pit));

        int last = -1;
        foreach (BlockBox _ in PitSections.Split(_terrain, pit, progress))
        {
            Assert.InRange(progress.Percent, last, 99);
            last = progress.Percent;
        }

        Assert.Equal((100, true), (progress.Percent, progress.IsDone));
        Assert.Equal(12 * 17, PitSections.Count(_terrain, pit)); // 4 x 3 chunks, 130 layers
    }

    [Fact]
    public void SkipAirAndUnloadedChunks()
    {
        Assert.Empty(PitSections.Split(_terrain, Make.Box(0, 101, 0, 5, 200, 5)));
        _terrain.UnloadAll();
        Assert.Empty(PitSections.Split(_terrain, Make.Box(0, 1, 0, 5, 100, 5)));
    }
}
