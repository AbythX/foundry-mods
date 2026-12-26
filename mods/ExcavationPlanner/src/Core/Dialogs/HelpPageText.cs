using System.Collections.Generic;

namespace ExcavationPlanner.Core.Dialogs;

/// <summary>The page in the help of the game. Explains the steps, <see cref="HelpText"/> the single options.</summary>
internal static class HelpPageText
{
    public const string Title = "Excavation Planner";

    public const string Notification = "Learn how to plan excavations on the map.";

    public static readonly IReadOnlyList<(string Header, string Text)> Sections =
    [
        (Title,
            "Plan excavations on the map. Your drones and construction ships do the digging.\n\n"
            + "Hold the cursor over an option in the panels to see what it does."),
        ("Around a deposit",
            "Open the map and click an ore patch, reservoir or ore vein. Set the size of the pit in the panel next to the map, "
            + "then press <b>Mark</b>. The ore, reservoir or vein itself stays.\n\n"
            + "<b>Unmark</b> removes all marks in the pit, also those you made by hand."),
        ("In selected chunks",
            "Press <b>Select area</b> at the bottom right of the map. Drag to select chunks, Ctrl + drag to remove them, and drag with "
            + "the right mouse button to move the map.\n\n"
            + "Then set the baseline height and press <b>Mark</b>. " + HelpText.Baseline),
        ("Trees and rocks",
            "Drones only dig blocks, so Mark leaves trees and rocks alone. <b>Harvest trees and rocks</b> in Select area harvests "
            + "everything that reaches above the baseline, also trees that players planted. You get the items, and it stops when "
            + "your inventory is full."),
        ("Deleting terrain",
            "Turn on <b>Allow deleting</b> in the mod settings to show the Delete button. It removes the terrain for good, with "
            + "trees and rocks, without drones. You get no items.\n\n"
            + "It can also remove liquids, and build walls that keep new ones out."),
        ("Unexplored terrain",
            "Digging in chunks that touch unexplored terrain, even if only at a corner, can crash the game. The panel warns you "
            + "about it, and Delete and Harvest skip these chunks. Explore further first."),
        ("Multiplayer",
            "The server and all players need the mod. Every player has their own settings, also for Allow deleting."),
    ];
}
