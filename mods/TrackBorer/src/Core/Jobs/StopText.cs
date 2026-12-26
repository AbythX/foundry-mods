namespace TrackBorer.Core.Jobs;

/// <summary>What the player reads when the train stops.</summary>
internal static class StopText
{
    public static string Get(StopReason reason) => reason switch
    {
        StopReason.Finished => "Finished: the distance is reached.",
        StopReason.Cancelled => "Stopped.",
        StopReason.NoTracks => "No train tracks left in the cargo wagons.",
        StopReason.WagonsFull => "The cargo wagons are full. Unload the rubble and start again.",
        StopReason.Blocked => "Something is in the way: a building, ore, or rock above your mining level.",
        StopReason.LiquidNearby => "There is liquid in front of the train.",
        StopReason.TerrainNotLoaded => "The terrain in front of the train could not be loaded.",
        StopReason.NoPower => "The train has no power.",
        StopReason.TrainLost => "The train is gone.",
        _ => "The track could not be placed. The log of the game has details.",
    };
}
