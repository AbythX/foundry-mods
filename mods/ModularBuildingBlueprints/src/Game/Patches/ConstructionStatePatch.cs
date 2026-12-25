using ModularBuildingBlueprints.Game.World;

using HarmonyLib;

namespace ModularBuildingBlueprints.Game.Patches;

/// <summary>The game does not tell whether the construction has started, so check it right after the event.</summary>
[HarmonyPatch(typeof(SetModularEntityConstructionStateDataEvent), nameof(SetModularEntityConstructionStateDataEvent.processEvent))]
internal static class ConstructionStatePatch
{
    private static void Postfix(SetModularEntityConstructionStateDataEvent __instance) =>
        Safely.Run("Checking the construction", () => BlueprintLayouts.ReportStart(__instance.relatedEntityId));
}
