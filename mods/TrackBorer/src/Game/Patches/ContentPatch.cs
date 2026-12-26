using C3.ModKit;

using HarmonyLib;

using TrackBorer.Game.World;

namespace TrackBorer.Game.Patches;

/// <summary>Runs once all assets are loaded, but before the game processes them.</summary>
[HarmonyPatch(typeof(TweakManager), nameof(TweakManager.loadTweaks))]
internal static class ContentPatch
{
    /// <summary>An exception here would stop the game from loading.</summary>
    private static void Postfix() => Safely.Run("Adding the Track Borer", BorerContent.Register);
}
