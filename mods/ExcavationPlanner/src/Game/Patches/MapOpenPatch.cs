using ExcavationPlanner.Game.Ui;

using HarmonyLib;

namespace ExcavationPlanner.Game.Patches;

/// <summary>Adds the area button, and avoids showing outdated panels when the map is opened again.</summary>
[HarmonyPatch(typeof(MapFrame), nameof(MapFrame.showFrame))]
internal static class MapOpenPatch
{
    private static void Prefix() => Safely.Run("Preparing the map", MapUi.OnMapOpening);
}
