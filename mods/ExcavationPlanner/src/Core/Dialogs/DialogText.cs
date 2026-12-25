namespace ExcavationPlanner.Core.Dialogs;

/// <summary>Colors and texts that both dialogs use.</summary>
internal static class DialogText
{
    public static string Cancelled =>
        Warning("Cancelled. What was already marked or deleted stays that way.");

    public static string Success(string text) => Colorize(text, "#7CDB8A");

    public static string Warning(string text) => Colorize(text, "#FFB347");

    public static string Danger(string text) => Colorize(text, "#FF7B6B");

    /// <param name="place">What is dug, for example "pit".</param>
    public static string ConfirmDelete(int blocks, int liquidBlocks, int wallBlocks, string place)
    {
        string liquids = liquidBlocks > 0 ? $", and {FormatBlocks(liquidBlocks)} of liquid" : "";
        string walls = wallBlocks > 0 ? $" It also builds walls of {FormatBlocks(wallBlocks)} around the {place}." : "";
        return Danger($"This deletes {FormatBlocks(blocks)}, with trees and rocks on them{liquids}, for good. "
            + $"You get no items.{walls} Click again to delete.");
    }

    /// <summary>Lines about hard blocks, liquids and walls, each starting with a line break. Leaves out zeros.</summary>
    public static string DescribeObstacles(
        int tooHardBlocks, int liquidBlocks, int wallBlocks, bool buildsWalls, string place)
    {
        string text = "";
        if (tooHardBlocks > 0)
        {
            text += "\n" + Warning(FormatBlocks(tooHardBlocks)
                + (tooHardBlocks == 1 ? " needs" : " need") + " a higher Mining Force and will stay.");
        }

        if (liquidBlocks > 0)
        {
            text += $"\nLiquid to delete: {FormatBlocks(liquidBlocks)}."
                + (buildsWalls ? "" : $" Liquid outside the {place} can flow back in.");
        }

        if (wallBlocks > 0)
        {
            text += $"\nWalls to keep liquids out: {FormatBlocks(wallBlocks)}.";
        }

        return text;
    }

    /// <summary>
    /// Warning about chunks next to unexplored terrain, see <see cref="Terrain.WorldEdge"/>, starting with a line break.
    /// Empty if there are none.
    /// </summary>
    public static string DescribeEdge(int edgeChunks, bool allowDelete) => edgeChunks == 0
        ? ""
        : "\n" + Warning(FormatChunks(edgeChunks) + (edgeChunks == 1 ? " touches" : " touch")
            + " unexplored terrain, even if only at a corner. Digging there can crash the game"
            + (allowDelete ? ", so Delete skips " + (edgeChunks == 1 ? "it" : "them") : "") + ". Explore further first.");

    public static string FormatChunks(int count) => count == 1 ? "1 chunk" : $"{count:N0} chunks";

    private static string FormatBlocks(int count) => count == 1 ? "1 block" : $"{count:N0} blocks";

    private static string Colorize(string text, string color) => $"<color={color}>{text}</color>";
}
