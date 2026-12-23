using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace DepositDigger
{
    /// <summary>
    /// Attaches a click handler to ore patch and reservoir markers. Vanilla registers these markers without one,
    /// which also makes the marker renderer treat them as not clickable.
    /// </summary>
    [HarmonyPatch(typeof(MapMarkerSystem), nameof(MapMarkerSystem.TryCreateOrUpdateScannableMarker))]
    internal static class DepositClickPatch
    {
        private static readonly AccessTools.FieldRef<FastMapMarkers.MarkerEntry, int> BufferIndex =
            AccessTools.FieldRefAccess<FastMapMarkers.MarkerEntry, int>("_bufferIndex");

        private static readonly AccessTools.FieldRef<MapMarkerSystem, Dictionary<int, Scannable>> ScannablesByBufferIndex =
            AccessTools.FieldRefAccess<MapMarkerSystem, Dictionary<int, Scannable>>("scannablesByMarkerBufferIndex");

        private static void Postfix(
            Scannable scannable,
            bool __result,
            Dictionary<string, MapMarkerSystem.MarkerTypeRegistration> ___registeredTypes)
        {
            if (!__result || !DepositInfo.IsSupported(scannable))
            {
                return;
            }

            // Must match the type ID built in TryCreateOrUpdateScannableMarker.
            string typeId = $"{scannable.type}_{scannable.indicatorIcon.name}";
            if (!___registeredTypes.TryGetValue(typeId, out MapMarkerSystem.MarkerTypeRegistration registration))
            {
                return;
            }

            // Vanilla clears the handler whenever it registers the type again, so always restore it.
            registration.OnClick = OnMarkerClicked;
            FastMapMarkers renderer = FastMapMarkers.Singleton;
            if (renderer != null)
            {
                renderer.SetTypeClickable(typeId, true);
            }
        }

        private static void OnMarkerClicked(FastMapMarkers.MarkerEntry marker)
        {
            try
            {
                // The marker renderer ignores UI on top of it, so filter clicks on the popup itself.
                if (marker == null || DepositPopup.IsBlockingPointer())
                {
                    return;
                }

                MapMarkerSystem markers = GameRoot.World.Systems.Get<MapMarkerSystem>();
                if (ScannablesByBufferIndex(markers).TryGetValue(BufferIndex(marker), out Scannable scannable))
                {
                    DepositPopup.Show(DepositInfo.From(scannable));
                }
            }
            catch (Exception ex)
            {
                // Not LogError: the game sends logged errors, including the savegame, to its developers.
                Debug.LogWarning("[DepositDigger] Could not open popup: " + ex);
            }
        }
    }

    /// <summary>Avoids showing an outdated popup when the map is opened again.</summary>
    [HarmonyPatch(typeof(MapFrame), nameof(MapFrame.showFrame))]
    internal static class MapOpenPatch
    {
        private static void Prefix() => DepositPopup.Hide();
    }
}
