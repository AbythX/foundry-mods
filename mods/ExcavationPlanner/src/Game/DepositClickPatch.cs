using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace ExcavationPlanner.Game
{
    /// <summary>
    /// Attaches a click handler to ore patch, reservoir and ore vein markers. Vanilla registers these markers without one,
    /// which also makes the marker renderer treat them as not clickable.
    /// </summary>
    [HarmonyPatch(typeof(MapMarkerSystem), nameof(MapMarkerSystem.TryCreateOrUpdateScannableMarker))]
    internal static class DepositClickPatch
    {
        private static bool hasFailed;

        private static void Postfix(
            Scannable scannable,
            bool __result,
            Dictionary<string, MapMarkerSystem.MarkerTypeRegistration> ___registeredTypes)
        {
            if (!__result || hasFailed)
            {
                return;
            }
            try
            {
                MakeClickable(scannable, ___registeredTypes);
            }
            catch (Exception ex)
            {
                // An exception here would break the game's markers. Give up after the first one: this runs per marker.
                hasFailed = true;
                Debug.LogWarning("[ExcavationPlanner] Could not make markers clickable: " + ex);
            }
        }

        private static void MakeClickable(
            Scannable scannable, Dictionary<string, MapMarkerSystem.MarkerTypeRegistration> registeredTypes)
        {
            if (!DepositReader.IsSupported(scannable))
            {
                return;
            }

            // Must match the type ID built in TryCreateOrUpdateScannableMarker.
            string typeId = $"{scannable.type}_{scannable.indicatorIcon.name}";
            if (!registeredTypes.TryGetValue(typeId, out MapMarkerSystem.MarkerTypeRegistration registration))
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
                // The marker renderer ignores UI on top of it, so filter clicks on the popup and other panels.
                if (marker == null || DepositPopup.IsBlockingPointer())
                {
                    return;
                }

                MapMarkerSystem markers = GameRoot.World.Systems.Get<MapMarkerSystem>();
                if (PrivateFields.ScannablesByBufferIndex(markers).TryGetValue(PrivateFields.BufferIndex(marker), out Scannable scannable))
                {
                    DepositPopup.Show(DepositReader.Read(scannable));
                }
            }
            catch (Exception ex)
            {
                // Not LogError: the game sends logged errors, including the savegame, to its developers.
                Debug.LogWarning("[ExcavationPlanner] Could not open popup: " + ex);
            }
        }

        /// <summary>Separate class, so that a field renamed by a game update only breaks the click.</summary>
        private static class PrivateFields
        {
            public static readonly AccessTools.FieldRef<FastMapMarkers.MarkerEntry, int> BufferIndex =
                AccessTools.FieldRefAccess<FastMapMarkers.MarkerEntry, int>("_bufferIndex");

            public static readonly AccessTools.FieldRef<MapMarkerSystem, Dictionary<int, Scannable>> ScannablesByBufferIndex =
                AccessTools.FieldRefAccess<MapMarkerSystem, Dictionary<int, Scannable>>("scannablesByMarkerBufferIndex");
        }
    }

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
}
