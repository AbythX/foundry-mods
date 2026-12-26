namespace TrackBorer.Core.Jobs;

internal enum StopReason
{
    None,
    Finished,
    Cancelled,

    /// <summary>Somebody changed the speed of the train.</summary>
    Overruled,
    NoTracks,
    WagonsFull,
    Blocked,
    LiquidNearby,
    TerrainNotLoaded,
    NoPower,
    TrainLost,
    Failed,
}
