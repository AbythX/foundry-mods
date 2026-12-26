namespace TrackBorer.Core.UseCases;

internal enum LayResult
{
    Laid,
    NoTracks,
    NotLoaded,
    LiquidNearby,

    /// <summary>A building, ore, or rock above the mining level.</summary>
    Blocked,
    WagonsFull,

    /// <summary>The game refused the track after digging, or something else went wrong.</summary>
    Failed,
}
