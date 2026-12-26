using System.Collections.Generic;

namespace TrackBorer.Core.Shared;

/// <summary>The place of the next piece of track.</summary>
internal interface ISite
{
    /// <summary>The item that the piece costs.</summary>
    ulong TrackItem { get; }

    /// <summary>False if some terrain in or right next to the space is still unexplored.</summary>
    bool IsLoaded { get; }

    bool HasLiquidNearby { get; }

    /// <summary>False if a building is in the way, or if the game does not allow track here. Terrain does not count.</summary>
    bool IsFree { get; }

    /// <summary>The terrain that has to go. Without air.</summary>
    IReadOnlyList<SiteBlock> GetBlocks();

    void Dig();

    /// <summary>Returns false if the game refused.</summary>
    bool PlaceTrack();
}

/// <summary>A block of terrain. <paramref name="rubble"/> is the item it gives, or 0 for none.</summary>
internal readonly struct SiteBlock(ulong rubble, bool canDig)
{
    public readonly ulong Rubble = rubble;
    public readonly bool CanDig = canDig;
}
