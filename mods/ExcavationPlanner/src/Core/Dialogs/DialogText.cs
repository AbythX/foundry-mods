using System.Collections.Generic;

namespace ExcavationPlanner.Core.Dialogs;

/// <summary>Colors and texts that both dialogs use.</summary>
internal static class DialogText
{
    public static string Cancelled =>
        Warning("Cancelled. What was already marked, harvested or deleted stays that way.");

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

    /// <summary>Same for selected chunks, where trees and rocks can be all there is to delete.</summary>
    public static string ConfirmDeleteArea(int blocks, int treesAndRocks, int liquidBlocks, int wallBlocks)
    {
        var parts = new List<string>();
        if (blocks > 0)
        {
            parts.Add(FormatBlocks(blocks));
        }

        if (treesAndRocks > 0)
        {
            parts.Add(FormatTreesAndRocks(treesAndRocks));
        }

        if (liquidBlocks > 0)
        {
            parts.Add($"{FormatBlocks(liquidBlocks)} of liquid");
        }

        string walls = wallBlocks > 0 ? $" It also builds walls of {FormatBlocks(wallBlocks)} around the area." : "";
        return Danger($"This deletes {string.Join(" and ", parts)} for good. You get no items.{walls} Click again to delete.");
    }

    public static string ConfirmHarvest(int treesAndRocks) => Danger(
        $"This harvests {FormatTreesAndRocks(treesAndRocks)} right away, also those that players planted. You get the items. "
        + "Click again to harvest.");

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

    public static string FormatTreesAndRocks(int count) => count == 1 ? "1 tree or rock" : $"{count:N0} trees and rocks";

    private static string FormatBlocks(int count) => count == 1 ? "1 block" : $"{count:N0} blocks";

    private static string Colorize(string text, string color) => $"<color={color}>{text}</color>";
}
