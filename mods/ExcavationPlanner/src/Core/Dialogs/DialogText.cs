namespace ExcavationPlanner.Core.Dialogs;

/// <summary>Colors and texts that both dialogs use.</summary>
internal static class DialogText
{
    public static string Success(string text) => Colorize(text, "#7CDB8A");

    public static string Warning(string text) => Colorize(text, "#FFB347");

    public static string Danger(string text) => Colorize(text, "#FF7B6B");

    public static string GetDeleteLabel(bool isDeletePending) => isDeletePending ? "Really delete?" : "Delete";

    /// <param name="place">What is dug, for example "pit".</param>
    public static string ConfirmDelete(int blocks, int liquidBlocks, int wallBlocks, string place)
    {
        string liquids = liquidBlocks > 0 ? $", and {liquidBlocks:N0} blocks of liquid" : "";
        string walls = wallBlocks > 0 ? $" It also places {wallBlocks:N0} wall blocks around the {place}." : "";
        return Danger($"This deletes {blocks:N0} blocks, with trees and rocks on them{liquids}, for good. "
            + $"You get no items.{walls} Click again to delete.");
    }

    /// <summary>Lines about hard blocks, liquids and walls, each starting with a line break. Leaves out zeros.</summary>
    public static string DescribeObstacles(
        int tooHardBlocks, int liquidBlocks, int wallBlocks, bool buildsWalls, string place)
    {
        string text = "";
        if (tooHardBlocks > 0)
        {
            text += "\n" + Warning($"{tooHardBlocks:N0} blocks are too hard for your mining level and will stay.");
        }

        if (liquidBlocks > 0)
        {
            text += $"\nLiquid to delete: {liquidBlocks:N0} blocks."
                + (buildsWalls ? "" : $" Liquid outside the {place} can flow back in.");
        }

        if (wallBlocks > 0)
        {
            text += $"\nWalls to keep liquids out: {wallBlocks:N0} blocks.";
        }

        return text;
    }

    private static string Colorize(string text, string color) => $"<color={color}>{text}</color>";
}
