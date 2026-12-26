using C3.ModKit;

using ExcavationPlanner.Game.World;

using HarmonyLib;

namespace ExcavationPlanner.Game.Patches;

/// <summary>Runs once all assets are loaded, but before the game builds its research list.</summary>
[HarmonyPatch(typeof(TweakManager), nameof(TweakManager.loadTweaks))]
internal static class ContentPatch
{
    /// <summary>An exception here would stop the game from loading. Without the research, the feature stays unlocked.</summary>
    private static void Postfix()
    {
        Safely.Run("Adding the research", ExcavationResearch.Register);
        Safely.Run("Adding the help page", ExcavationHelp.Register);
    }
}
