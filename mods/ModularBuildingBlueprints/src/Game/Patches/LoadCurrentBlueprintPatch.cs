using HarmonyLib;

using ModularBuildingBlueprints.Game.World;

namespace ModularBuildingBlueprints.Game.Patches;

/// <summary>Runs right after a blueprint was created, before the game reads it for the preview.</summary>
[HarmonyPatch(typeof(BlueprintSystem), "LoadCurrentBlueprintFromNative")]
internal static class LoadCurrentBlueprintPatch
{
    private static void Prefix(ulong characterHash) =>
        Safely.Run("Adding the modules to the blueprint", () => BlueprintLayouts.AddToCurrentBlueprint(characterHash));
}
