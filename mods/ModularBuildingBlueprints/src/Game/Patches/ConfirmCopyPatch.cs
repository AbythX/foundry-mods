using System.Collections.Generic;

using HarmonyLib;

using ModularBuildingBlueprints.Game.World;

namespace ModularBuildingBlueprints.Game.Patches;

/// <summary>The game clears the selection while it creates the blueprint, so read the modules before.</summary>
[HarmonyPatch(typeof(BlueprintSystem), nameof(BlueprintSystem.ConfirmCopySelection))]
internal static class ConfirmCopyPatch
{
    private static void Prefix(Dictionary<ulong, BlueprintSystem.SelectedBuildingData> ____selectedBuildings) =>
        Safely.Run("Reading the modules", () => BlueprintLayouts.Collect(____selectedBuildings.Keys));

    /// <summary>Also runs if creating the blueprint failed, so the modules do not end up in the next one.</summary>
    private static void Finalizer() => BlueprintLayouts.Forget();
}
