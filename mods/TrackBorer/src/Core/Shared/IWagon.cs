namespace TrackBorer.Core.Shared;

/// <summary>The inventory of a cargo wagon.</summary>
internal interface IWagon
{
    int Count(ulong item);

    /// <summary>How many more of this item fit.</summary>
    int GetSpace(ulong item);

    /// <summary>Returns false and changes nothing if not all of them fit.</summary>
    bool TryAdd(ulong item, int count);

    /// <summary>Returns false and changes nothing if there are fewer.</summary>
    bool TryRemove(ulong item, int count);
}
