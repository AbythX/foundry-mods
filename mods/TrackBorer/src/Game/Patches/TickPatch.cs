using System;

using HarmonyLib;

using TrackBorer.Game.Laying;

namespace TrackBorer.Game.Patches;

/// <summary>Runs as soon as a world is loaded. The native method has the same name.</summary>
[HarmonyPatch(typeof(GameRoot), "lockstep_tickUpdate", [])]
internal static class TickPatch
{
    private static readonly Action Attach = BorerJobs.Attach;

    private static bool s_hasFailed;

    /// <summary>Runs 60 times per second.</summary>
    private static void Postfix() => s_hasFailed = s_hasFailed || !Safely.Run("Starting", Attach);
}
