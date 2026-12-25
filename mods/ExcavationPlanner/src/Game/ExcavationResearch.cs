using System;
using System.Collections.Generic;
using C3;
using C3.ModKit;
using ExcavationPlanner.Core;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ExcavationPlanner.Game
{
    /// <summary>Adds the "Excavation Planning" research, which unlocks marking from the map.</summary>
    [HarmonyPatch(typeof(TweakManager), nameof(TweakManager.loadTweaks))]
    internal static class ExcavationResearch
    {
        // Stored in savegames, so it keeps the name from before the mod was renamed. Never change it.
        private const string Identifier = "excavationmarker_excavation_planning";
        private const string ParentIdentifier = "_base_construction_drone_ports"; // Construction Industry
        private const int Cost = 100;

        public static bool IsUnlocked()
        {
            ResearchTemplate research = ItemTemplateManager.getResearchTemplateById(Identifier);
            // If the node could not be created, do not lock the feature forever.
            return research == null || research.isResearched(1);
        }

        /// <summary>Runs once all assets are loaded, but before the game builds its research list.</summary>
        private static void Postfix()
        {
            try
            {
                Register();
            }
            catch (Exception ex)
            {
                // An exception here would stop the game from loading.
                Debug.LogWarning("[ExcavationPlanner] Could not add the research, feature stays unlocked: " + ex);
            }
        }

        private static void Register()
        {
            if (!AssetManager.tryGetAsset(ParentIdentifier, out ResearchTemplate parent))
            {
                // Not LogError: the game sends logged errors, including the savegame, to its developers.
                Debug.LogWarning("[ExcavationPlanner] Research '" + ParentIdentifier + "' not found, feature stays unlocked.");
                return;
            }

            // Cloning keeps fields valid that we do not care about. Everything the parent unlocks is cleared.
            ResearchTemplate research = Object.Instantiate(parent);
            research.identifier = Identifier;
            research.name = PitDialog.ResearchName;
            research.originalName = PitDialog.ResearchName;
            research.description = "Plan excavations from the map: select an ore patch, reservoir or ore vein to mark the surrounding terrain for your drones, or to delete it.";
            research.icon_identifier = "mining_controller_rt";
            research.flags = 0;
            research.list_researchDependencies_str = new List<string> { ParentIdentifier };
            research.list_craftingUnlocks_str = new List<string>();
            research.list_blastFurnaceModes_str = new List<string>();
            research.list_alots_str = new List<string>();
            research.list_oreScannerUnlocks_str = new List<string>();
            research.list_skyPlatformItemVisibility_str = new List<string>();
            research.list_shippingPadItemVisibility_str = new List<string>();
            research.list_galacticMarketItemVisibility_str = new List<string>();
            research.list_mapLayerIdsToUnlock_str = new List<string>();

            var inputs = new ResearchTemplate.ResearchTemplateItemInput[parent.input_data.Length];
            for (int i = 0; i < inputs.Length; i++)
            {
                inputs[i].identifier = parent.input_data[i].identifier;
                inputs[i].amount = Cost;
            }
            research.input_data = inputs;

            AssetManager.registerAsset(research, enableAssetOverwriting: false);
            Debug.Log("[ExcavationPlanner] Registered research '" + Identifier + "'");
        }
    }
}
