namespace TrackBorer.Core.Jobs;

internal enum StopReason
{
    None,
    Finished,
    Cancelled,
    NoTracks,
    WagonsFull,
    Blocked,
    LiquidNearby,
    TerrainNotLoaded,
    NoPower,
    TrainLost,
    Failed,
}
