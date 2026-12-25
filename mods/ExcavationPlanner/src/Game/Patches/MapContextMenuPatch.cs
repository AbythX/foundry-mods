using HarmonyLib;

using UnityEngine;

namespace ExcavationPlanner.Game;

/// <summary>Otherwise, moving the map with the right mouse button opens the waypoint menu every time.</summary>
[HarmonyPatch(typeof(RightClickContextMenu), nameof(RightClickContextMenu.PresentContextMenu))]
internal static class MapContextMenuPatch
{
    private static bool Prefix(GameObject relatedGameobject)
    {
        MapFrame map = MapFrame.getInstance();
        return !MapUi.IsSelectingArea || map == null || relatedGameobject != map.gameObject;
    }
}
