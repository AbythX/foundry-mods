namespace ExcavationPlanner.Core;

/// <summary>Converts block coordinates to chunk coordinates.</summary>
internal static class ChunkGrid
{
    /// <summary>Rounds down, also for negative coordinates.</summary>
    public static int FloorDivide(int value, int divisor) =>
        value >= 0 ? value / divisor : ((value + 1) / divisor) - 1;
}
