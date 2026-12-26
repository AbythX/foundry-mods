using ExcavationPlanner.Core.Dialogs;

namespace ExcavationPlanner.Game.World;

/// <summary>Adds the page about this mod to the help of the game.</summary>
internal static class ExcavationHelp
{
    /// <summary>Savegames contain its hash: never change it after the release.</summary>
    public const string Identifier = "abythx_excavationplanner_help";

    /// <summary>"Personal Drones: Excavation"</summary>
    public const string IconPage = "_base_drone_controller";

    /// <summary>Has to run after <see cref="ExcavationResearch.Register"/>.</summary>
    public static void Register()
    {
        if (ExcavationResearch.IsRegistered)
        {
            HelpPage.AddForResearch(Identifier, HelpPageText.Title, HelpPageText.Sections,
                ExcavationResearch.Identifier, HelpPageText.Notification, IconPage);
        }
        else
        {
            HelpPage.Add(Identifier, HelpPageText.Title, HelpPageText.Sections); // The feature is unlocked too.
        }
    }
}
