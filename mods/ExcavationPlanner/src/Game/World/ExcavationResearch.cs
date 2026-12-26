using System.Collections.Generic;

using C3;

using ExcavationPlanner.Core.Dialogs;

using UnityEngine;

using Object = UnityEngine.Object;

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

    public static void Register()
    {
        if (!AssetManager.tryGetAsset(ParentIdentifier, out ResearchTemplate parent))
        {
            // Not LogError: the game sends logged errors, including the savegame, to its developers.
            ModLog.Warning("Research '" + ParentIdentifier + "' not found, feature stays unlocked.");
            return;
        }

        // Cloning keeps fields valid that we do not care about. Everything the parent unlocks is cleared.
        ResearchTemplate research = Object.Instantiate(parent);
        research.identifier = Identifier;
        research.name = PitDialog.ResearchName;
        research.originalName = PitDialog.ResearchName;
        research.description = "Plan excavations on the map: click an ore patch, reservoir or ore vein to mark the terrain around it for your drones and construction ships, or select chunks and level them down to a baseline height.";
        research.icon_identifier = "mining_controller_rt";
        research.flags = 0;
        research.list_researchDependencies_str = [ParentIdentifier];
        research.list_craftingUnlocks_str = [];
        research.list_blastFurnaceModes_str = [];
        research.list_alots_str = [];
        research.list_oreScannerUnlocks_str = [];
        research.list_skyPlatformItemVisibility_str = [];
        research.list_shippingPadItemVisibility_str = [];
        research.list_galacticMarketItemVisibility_str = [];
        research.list_mapLayerIdsToUnlock_str = [];

        var inputs = new ResearchTemplate.ResearchTemplateItemInput[parent.input_data.Length];
        for (int i = 0; i < inputs.Length; i++)
        {
            inputs[i].identifier = parent.input_data[i].identifier;
            inputs[i].amount = Cost;
        }

        research.input_data = inputs;

        AssetManager.registerAsset(research, enableAssetOverwriting: false);
        ModLog.Info("Registered research '" + Identifier + "'");
    }
}
