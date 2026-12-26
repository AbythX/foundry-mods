using System.Collections.Generic;
using System.Linq;

using TrackBorer.Core.Shared;

namespace TrackBorer.Core.UseCases;

/// <summary>Digs the space for one piece of track, stores the rubble and places the track. All or nothing.</summary>
internal static class LayTrack
{
    public static LayResult Execute(ISite site, IReadOnlyList<IWagon> wagons)
    {
        if (!wagons.Any(wagon => wagon.Count(site.TrackItem) > 0))
        {
            return LayResult.NoTracks;
        }

        if (!site.IsLoaded)
        {
            return LayResult.NotLoaded;
        }

        if (site.HasLiquidNearby)
        {
            return LayResult.LiquidNearby;
        }

        IReadOnlyList<SiteBlock> blocks = site.GetBlocks();
        if (!site.IsFree || blocks.Any(block => !block.CanDig))
        {
            return LayResult.Blocked;
        }

        if (!TryStore(blocks, wagons))
        {
            return LayResult.WagonsFull;
        }

        site.Dig();
        if (!site.PlaceTrack())
        {
            // The blocks are gone, so their rubble stays in the wagons.
            return LayResult.Failed;
        }

        wagons.First(wagon => wagon.Count(site.TrackItem) > 0).TryRemove(site.TrackItem, 1);
        return LayResult.Laid;
    }

    /// <summary>Tries it instead of calculating it first, because different items compete for the same empty slots.</summary>
    private static bool TryStore(IReadOnlyList<SiteBlock> blocks, IReadOnlyList<IWagon> wagons)
    {
        var stored = new List<(IWagon Wagon, ulong Item, int Count)>();

        // Sorted, so that every player fills the slots in the same order.
        foreach (IGrouping<ulong, SiteBlock> rubble in blocks
            .Where(block => block.Rubble != 0).GroupBy(block => block.Rubble).OrderBy(group => group.Key))
        {
            int left = rubble.Count();
            foreach (IWagon wagon in wagons)
            {
                int count = System.Math.Min(left, wagon.GetSpace(rubble.Key));
                if (count > 0 && wagon.TryAdd(rubble.Key, count))
                {
                    stored.Add((wagon, rubble.Key, count));
                    left -= count;
                }
            }

            if (left > 0)
            {
                stored.ForEach(entry => entry.Wagon.TryRemove(entry.Item, entry.Count));
                return false;
            }
        }

        return true;
    }
}
