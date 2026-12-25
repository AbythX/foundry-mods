using System;

using ModularBuildingBlueprints.Game.World;

using HarmonyLib;

namespace ModularBuildingBlueprints.Game.Patches;

/// <summary>Events that are added during a tick get lost, so send them after it. The native method has the same name.</summary>
[HarmonyPatch(typeof(GameRoot), "lockstep_tickUpdate", new Type[0])]
internal static class TickPatch
{
    private static readonly Action SendStarts = BlueprintLayouts.SendStarts;

    /// <summary>Runs 60 times per second.</summary>
    private static void Postfix() => Safely.Run("Sending the start of the construction", SendStarts);
}
