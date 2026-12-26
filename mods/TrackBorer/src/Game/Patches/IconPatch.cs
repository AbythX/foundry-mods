using HarmonyLib;

using TrackBorer.Game.World;

namespace TrackBorer.Game.Patches;

/// <summary>The game has just loaded its icons, and the templates look for theirs a bit later.</summary>
[HarmonyPatch(typeof(ResourceDB), nameof(ResourceDB.InitOnApplicationStart))]
internal static class IconPatch
{
    private static void Postfix() => Safely.Run("Adding the icon", BorerIcon.Register);
}
