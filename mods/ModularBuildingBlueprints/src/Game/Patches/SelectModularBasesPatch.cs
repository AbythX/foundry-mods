using System;

using ModularBuildingBlueprints.Game.World;

using HarmonyLib;

using UnityEngine;

namespace ModularBuildingBlueprints.Game.Patches;

/// <summary>
/// Lets the blueprint tool select the base of a modular building. The game rejects all modular buildings.
/// Modules stay rejected, because they cannot be placed without their base.
/// </summary>
[HarmonyPatch(typeof(BlueprintSystem), "IsBuildingSelectable")]
internal static class SelectModularBasesPatch
{
    private static bool s_hasFailed;

    private static void Postfix(ulong entityId, ref bool __result)
    {
        if (__result || s_hasFailed)
        {
            return;
        }

        try
        {
            __result = ModularBases.IsCopyable(entityId);
        }
        catch (Exception exception)
        {
            // Runs for every building in the selected area, so stop after the first failure instead of filling the log.
            // Not an error: the game sends logged errors to its developers.
            s_hasFailed = true;
            Debug.LogWarning($"[ModularBuildingBlueprints] Disabled until the game is restarted: {exception}");
        }
    }
}
