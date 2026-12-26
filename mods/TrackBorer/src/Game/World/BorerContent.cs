using TrackBorer.Core.Dialogs;

namespace TrackBorer.Game.World;

/// <summary>Adds the engine, its research and the help page to the game.</summary>
internal static class BorerContent
{
    /// <summary>Savegames contain its hash: never change it after the release.</summary>
    public const string HelpIdentifier = "abythx_trackborer_help";

    /// <summary>"Trains"</summary>
    public const string ParentResearch = "_base_trains";

    /// <summary>The page of the game whose icon the notification shows.</summary>
    public const string IconPage = "_base_trains_basics";

    private const int ResearchCost = 100;

    public static void Register()
    {
        if (!BorerEngine.Register())
        {
            return;
        }

        bool hasResearch = ResearchNode.Register(BorerEngine.Identifier, ParentResearch, BorerDialog.Name,
            "A train engine with a drill. It digs its way through the terrain and lays track in front of itself, with the tracks "
            + "from its cargo wagons.",
            BorerIcon.Identifier, ResearchCost, BorerEngine.Identifier);
        if (hasResearch)
        {
            HelpPage.AddForResearch(HelpIdentifier, BorerDialog.Name, HelpPageText.Sections, BorerEngine.Identifier,
                HelpPageText.Notification, IconPage);
        }
        else
        {
            HelpPage.Add(HelpIdentifier, BorerDialog.Name, HelpPageText.Sections); // The recipe is unlocked too.
        }
    }
}
