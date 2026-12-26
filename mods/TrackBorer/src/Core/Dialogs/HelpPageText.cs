using System.Collections.Generic;

namespace TrackBorer.Core.Dialogs;

/// <summary>The page in the help of the game.</summary>
internal static class HelpPageText
{
    public const string Notification = "The Track Borer digs tunnels and lays track in front of itself.";

    public static readonly IReadOnlyList<(string Header, string Text)> Sections =
    [
        (BorerDialog.Name,
            "A train engine with a drill. It drives forward, digs its way through the terrain and lays the track that it drives on."),
        ("How to use",
            "1. Place the engine at the end of a straight and level track with power, with the drill to the open side.\n"
            + "2. Couple cargo wagons behind it. The first one is for train tracks, and all others are for the rubble. With a single wagon, "
            + "it is used for both.\n"
            + "3. Set the distance on the screen in the cabin and press Start. \"" + BorerDialog.DriveLabel + "\" switches to the normal "
            + "controls, to drive the train by hand."),
        ("Supplies",
            "\"" + BorerDialog.StationLabel + "\" drives the train back to the nearest train station on the same straight track. Behind "
            + "the station, the track must be long enough for the wagons.\n\n"
            + "Build a loading station for every wagon next to it: one that loads train tracks for the first wagon, and one that "
            + "unloads the rubble for each of the others. Then press Resume, and the train returns to the end of its track.\n\n"
            + "The train ignores signals on this way, so keep other trains off this track."),
        ("Good to know",
            "The new track gets its power through the track behind it.\n\n"
            + "The train stops when the tracks run out, when the wagons are full, and in front of buildings, ore, liquids and rock "
            + "above your mining level. Solve the problem and press Resume.\n\n"
            + "Any of the speed buttons in the cabin also stops the work.\n\n"
            + "The track stays level and straight. It runs through hills, and floats over valleys.\n\n"
            + "The speed is in the mod settings. The faster the train is, the farther ahead of the drill it has to dig, because it "
            + "needs the distance to brake."),
    ];
}
