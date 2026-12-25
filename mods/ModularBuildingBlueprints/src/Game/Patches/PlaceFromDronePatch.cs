using ModularBuildingBlueprints.Core.Modules;
using ModularBuildingBlueprints.Game.World;

using HarmonyLib;

using UnityEngine;

namespace ModularBuildingBlueprints.Game.Patches;

/// <summary>Starts the construction of the modules after a drone has built the base.</summary>
[HarmonyPatch(typeof(GhostBuildingInstanceBuildableEntity), nameof(GhostBuildingInstanceBuildableEntity.TryPlaceFromDrone))]
internal static class PlaceFromDronePatch
{
    /// <summary>The game resets the ghost when it is built, so remember it here.</summary>
    private static void Prefix(
        GhostBuildingInstanceBuildableEntity __instance, Character character, out (ModuleLayout Layout, Vector3Int Position, ulong Type) __state)
    {
        (ModuleLayout Layout, Vector3Int Position, ulong Type) state = default;

        // This runs for every player. Only the owner of the drone sends the event, otherwise it is sent several times.
        if (character.sessionOnly_isClientCharacter)
        {
            Safely.Run("Reading the modules of a ghost", () => state =
                (BlueprintLayouts.Of(__instance), __instance.position, __instance.buildableObjectTemplate.id));
        }

        __state = state;
    }

    private static void Postfix(bool __result, (ModuleLayout Layout, Vector3Int Position, ulong Type) __state)
    {
        if (__result && __state.Layout != null)
        {
            Safely.Run("Starting the construction of the modules",
                () => BlueprintLayouts.ConstructAt(__state.Position, __state.Type, __state.Layout));
        }
    }
}
