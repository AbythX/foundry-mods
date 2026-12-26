using ExcavationPlanner.Core.Deposits;

namespace ExcavationPlanner.Core.Dialogs;

/// <summary>
/// Explains every option. Shown as tooltips in the panels and in the mod settings of the game, so that both say the same.
/// </summary>
internal static class HelpText
{
    public const string Margin = "How many blocks the pit is wider than the deposit, on every side.";

    public const string OrePatchDepth =
        "0 digs down to the lowest ore layer. A higher value digs deeper, a negative one stops earlier. The ore itself stays.";

    public const string ReservoirDepth =
        "0 digs down to the top of the reservoir. A higher value also digs around its sides, a negative one leaves ground "
        + "above it. The reservoir itself stays.";

    public const string OreVeinDepth =
        "0 digs down to the bottom of the world. A negative value stops higher, for example at the drill points. "
        + "The vein itself stays.";

    public const string DigToSurface =
        "Up to the surface digs away everything above the deposit. Fixed height only digs up to the height you set.";

    public const string TopHeight =
        "The highest layer to dig, in the same height as on the compass. Everything above it stays.";

    public const string PlayerHeight = "Uses the height that the compass shows where you stand now.";

    public const string DeleteLiquids =
        "Delete also removes water and other liquids where it digs. Otherwise they stay. Mark never changes liquids.";

    public const string LiquidWalls =
        "Delete also builds walls of natural ground just outside, where liquid touches the pit or area. Otherwise the rest "
        + "of a lake can flow back in. Buildings in the way leave a gap.";

    public const string Mark =
        "Marks the terrain for your drones and construction ships. Nothing is dug until they do it.";

    public const string UnmarkPit =
        "Removes all marks in the pit, also those you made by hand, and what you marked here with other settings since you "
        + "loaded the game.";

    public const string UnmarkArea =
        "Removes all marks in the selected chunks at any height, also those you made by hand.";

    public const string Harvest =
        "Harvests everything that reaches above the baseline, also where there is nothing to dig, because drones only dig "
        + "blocks. You get the items, and it stops when your inventory is full. Skips chunks next to unexplored terrain. "
        + "Asks once before it starts.";

    public const string Delete =
        "Removes the terrain for good, with trees and rocks, without drones. You get no items. Ore, buildings and blocks above your Mining Force "
        + "stay. Asks once before it starts.";

    public const string Cancel =
        "Stops all marking, harvesting and deleting that is still running, also from other deposits and areas. Marks that were already "
        + "added stay until you unmark them. Deleted terrain does not come back.";

    public const string SelectArea = "Select chunks on the map and level them down to a baseline height.";

    public const string Baseline =
        "This layer stays, everything above it is dug. Holes below it are not filled. Starts at the ground you stand on.";

    public const string Clear = "Clears the selection. Marks stay.";

    public const string MaxAreaChunks =
        "How many chunks of 32 x 32 blocks you can select at once. The game needs 256 KB of memory per marked chunk, and the "
        + "savegame grows until they are dug.";

    public const string AllowDelete =
        "Shows the Delete button and its options in both panels. Delete removes the terrain for good, without drones, and "
        + "gives no items.";

    public static string GetExtraDepth(DepositKind kind) => kind switch
    {
        DepositKind.Reservoir => ReservoirDepth,
        DepositKind.OreVein => OreVeinDepth,
        _ => OrePatchDepth,
    };
}
