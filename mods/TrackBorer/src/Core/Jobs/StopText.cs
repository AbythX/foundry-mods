namespace TrackBorer.Core.Jobs;

/// <summary>What the player reads when the train stops.</summary>
internal static class StopText
{
    /// <param name="remaining">Pieces that are left.</param>
    public static string Get(StopReason reason, int remaining) =>
        Get(reason) + (remaining > 0 ? $" {remaining * LayingJob.MetersPerPiece} m are left." : "");

    private static string Get(StopReason reason) => reason switch
    {
        StopReason.Finished => "Finished: the distance is reached.",
        StopReason.Cancelled => "Stopped.",
        StopReason.Overruled => "Stopped, because the speed of the train was changed.",
        StopReason.NoTracks => "No train tracks left. They belong into the first wagon behind the engine.",
        StopReason.WagonsFull => "No space left for the rubble. Unload it and resume.",
        StopReason.Blocked => "Something is in the way: a building, ore, or rock above your mining level.",
        StopReason.LiquidNearby => "There is liquid in front of the train.",
        StopReason.TerrainNotLoaded => "The terrain in front of the train could not be loaded.",
        StopReason.NoPower => "The train has no power.",
        StopReason.TrainLost => "The train is gone.",
        _ => "The track could not be placed. The log of the game has details.",
    };
}
