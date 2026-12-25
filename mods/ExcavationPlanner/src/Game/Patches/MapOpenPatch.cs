using HarmonyLib;

namespace ExcavationPlanner.Game;

/// <summary>Adds the area button, and avoids showing outdated panels when the map is opened again.</summary>
[HarmonyPatch(typeof(MapFrame), nameof(MapFrame.showFrame))]
internal static class MapOpenPatch
{
    private static void Prefix()
    {
        DepositPopup.Hide();
        Safely.Run("Adding the area button", AreaPanel.OnMapOpening);
    }
}
