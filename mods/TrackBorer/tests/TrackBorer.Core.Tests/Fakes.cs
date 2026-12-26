using System;
using System.Collections.Generic;
using System.Linq;

using TrackBorer.Core.Shared;

namespace TrackBorer.Core.Tests;

/// <summary>Slots hold one kind of item each, like in the game.</summary>
internal sealed class FakeWagon(int slots, int stackSize = 1000) : IWagon
{
    private readonly Dictionary<ulong, int> _items = [];

    public int Count(ulong item) => _items.GetValueOrDefault(item);

    public int GetSpace(ulong item)
    {
        int freeSlots = slots - _items.Values.Sum(SlotsFor);
        return ((freeSlots + SlotsFor(Count(item))) * stackSize) - Count(item);
    }

    public bool TryAdd(ulong item, int count)
    {
        bool fits = count <= GetSpace(item);
        if (fits)
        {
            _items[item] = Count(item) + count;
        }

        return fits;
    }

    public bool TryRemove(ulong item, int count)
    {
        bool isThere = count <= Count(item);
        if (isThere)
        {
            _items[item] = Count(item) - count;
        }

        return isThere;
    }

    private int SlotsFor(int count) => (int)Math.Ceiling(count / (double)stackSize);
}

internal sealed class FakeSite : ISite
{
    public const ulong Track = 1, Stone = 2, Dirt = 3;

    public List<SiteBlock> Blocks { get; } = [];
    public bool IsDug { get; private set; }
    public bool IsPlaced { get; private set; }
    public bool AcceptsTrack { get; init; } = true;

    public ulong TrackItem => Track;
    public bool IsLoaded { get; init; } = true;
    public bool HasLiquidNearby { get; init; }
    public bool IsFree { get; init; } = true;

    public IReadOnlyList<SiteBlock> GetBlocks() => Blocks;

    public void Dig() => IsDug = true;

    public bool PlaceTrack() => IsPlaced = AcceptsTrack;

    public FakeSite With(ulong rubble, int count, bool canDig = true)
    {
        Blocks.AddRange(Enumerable.Repeat(new SiteBlock(rubble, canDig), count));
        return this;
    }
}
