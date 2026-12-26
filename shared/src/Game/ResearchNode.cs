using C3;

using UnityEngine;

namespace FoundryMods.Shared.Game;

/// <summary>
/// Adds a research to the game. Has to run in a postfix of <c>TweakManager.loadTweaks</c>: the templates exist then, but the
/// game has not processed them yet.
/// </summary>
internal static class ResearchNode
{
    /// <param name="identifier">Stored in savegames, so never change it after a release.</param>
    /// <param name="parent">The research that has to be done before. The new one costs the same kinds of science packs.</param>
    /// <param name="cost">Number of science packs of each kind.</param>
    /// <param name="recipes">What it unlocks.</param>
    /// <returns>False if the parent does not exist.</returns>
    public static bool Register(
        string identifier, string parent, string name, string description, string icon, int cost, params string[] recipes)
    {
        if (!AssetManager.tryGetAsset(parent, out ResearchTemplate original))
        {
            ModLog.Warning("Research '" + parent + "' not found, so '" + identifier + "' was not added.");
            return false;
        }

        // Cloning keeps fields valid that we do not care about. Everything the parent unlocks is cleared.
        ResearchTemplate research = Object.Instantiate(original);
        research.identifier = identifier;
        research.name = name;
        research.originalName = name;
        research.description = description;
        research.icon_identifier = icon;
        research.flags = 0;
        research.list_researchDependencies_str = [parent];
        research.list_craftingUnlocks_str = [.. recipes];
        research.list_blastFurnaceModes_str = [];
        research.list_alots_str = [];
        research.list_oreScannerUnlocks_str = [];
        research.list_skyPlatformItemVisibility_str = [];
        research.list_shippingPadItemVisibility_str = [];
        research.list_galacticMarketItemVisibility_str = [];
        research.list_mapLayerIdsToUnlock_str = [];

        var inputs = new ResearchTemplate.ResearchTemplateItemInput[original.input_data.Length];
        for (int i = 0; i < inputs.Length; i++)
        {
            inputs[i].identifier = original.input_data[i].identifier;
            inputs[i].amount = cost;
        }

        research.input_data = inputs;
        AssetManager.registerAsset(research, enableAssetOverwriting: false);
        ModLog.Info("Registered research '" + identifier + "'");
        return true;
    }
}
