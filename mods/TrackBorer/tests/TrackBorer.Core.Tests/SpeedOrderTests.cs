using TrackBorer.Core.Jobs;

using Xunit;

namespace TrackBorer.Core.Tests;

public class SpeedOrderTests
{
    [Fact]
    public void NoticesIfSomebodyElseChangesTheSpeed()
    {
        var order = new SpeedOrder();
        order.Order(500, 0);
        for (int i = 0; i < 10; i++)
        {
            Assert.False(order.IsOverruled(500));
        }

        Assert.True(order.IsOverruled(0));
    }

    [Fact]
    public void WaitsUntilTheOrderArrives()
    {
        var order = new SpeedOrder();

        Assert.True(order.Order(500, 0));
        Assert.False(order.IsOverruled(0));
        Assert.False(order.IsOverruled(0));
        Assert.False(order.IsOverruled(500));
        Assert.False(order.Order(500, 500));
    }

    /// <summary>The train still has the older order when the newer one is given, and gets both late.</summary>
    [Fact]
    public void OwnOrdersInShortSuccessionAreFine()
    {
        var order = new SpeedOrder();
        order.Order(500, 0);
        order.Order(0, 0);

        Assert.False(order.IsOverruled(0));
        Assert.False(order.IsOverruled(500));
        Assert.False(order.IsOverruled(0));
    }
}
