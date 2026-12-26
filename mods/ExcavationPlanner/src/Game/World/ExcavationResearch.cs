using C3;

using ExcavationPlanner.Core.Dialogs;

namespace ExcavationPlanner.Game.World;

/// <summary>Adds the "Excavation Planning" research, which unlocks both panels on the map.</summary>
internal static class ExcavationResearch
{
    /// <summary>Stored in savegames: never change it after the release.</summary>
    public const string Identifier = "abythx_excavation_planning";

    private const string ParentIdentifier = "_base_construction_drone_ports"; // Construction Industry
    private const int Cost = 100;

    public static bool IsRegistered => AssetManager.tryGetAsset(Identifier, out ResearchTemplate _);

    public static bool IsUnlocked()
    {
        ResearchTemplate research = ItemTemplateManager.getResearchTemplateById(Identifier);
        // If the node could not be created, do not lock the feature forever.
        return research == null || research.isResearched(1);
    }

    /// <summary>If it could not be added, the feature stays unlocked.</summary>
    public static void Register() => ResearchNode.Register(
        Identifier,
        ParentIdentifier,
        PitDialog.ResearchName,
        "Plan excavations on the map: click an ore patch, reservoir or ore vein to mark the terrain around it for your drones and construction ships, or select chunks and level them down to a baseline height.",
        "mining_controller_rt",
        Cost);
}
