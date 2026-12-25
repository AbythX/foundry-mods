using ExcavationPlanner.Core.Deposits;
using ExcavationPlanner.Core.Terrain;

using Xunit;

namespace ExcavationPlanner.Core.Tests;

public class MarkMemoryTests
{
    private static readonly BlockBox Small = Make.Box(-1, 20, -1, 1, 30, 1);
    private static readonly BlockBox Large = Make.Box(-9, 20, -9, 9, 30, 9);
    private static readonly BlockBox Tall = Make.Box(-1, 20, -1, 1, 90, 1);

    private readonly MarkMemory _memory = new();

    [Fact]
    public void KeepsOnlyTheLargerOfTwoNestedBoxes()
    {
        _memory.Remember(1, Small);
        _memory.Remember(1, Large);
        _memory.Remember(1, Small);

        Assert.Equal(new[] { Large }, _memory.Get(1));
    }

    [Fact]
    public void KeepsBoxesThatOnlyOverlap()
    {
        _memory.Remember(1, Large);
        _memory.Remember(1, Tall);

        Assert.Equal(new[] { Large, Tall }, _memory.Get(1));
    }

    [Fact]
    public void ForgetsOnlyTheGivenDeposit()
    {
        _memory.Remember(1, Small);
        _memory.Remember(2, Large);

        _memory.Forget(1);

        Assert.Empty(_memory.Get(1));
        Assert.Equal(new[] { Large }, _memory.Get(2));
    }
}
