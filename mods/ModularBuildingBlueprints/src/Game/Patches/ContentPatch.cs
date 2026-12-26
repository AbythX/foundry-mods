using C3.ModKit;

using HarmonyLib;

using ModularBuildingBlueprints.Core.Help;

namespace ModularBuildingBlueprints.Game.Patches;

/// <summary>Runs once all assets are loaded, but before the game processes them.</summary>
[HarmonyPatch(typeof(TweakManager), nameof(TweakManager.loadTweaks))]
internal static class ContentPatch
{
    /// <summary>Savegames contain its hash: never change it after the release.</summary>
    internal const string HelpPageIdentifier = "abythx_modularbuildingblueprints_help";

    private static void Postfix() => Safely.Run(
        "Adding the help page", () => HelpPage.Add(HelpPageIdentifier, HelpPageText.Title, HelpPageText.Sections));
}
