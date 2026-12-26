using HarmonyLib;

using TrackBorer.Game.Ui;

namespace TrackBorer.Game.Patches;

/// <summary>Runs often, for every visible screen in an engine. Normal engines have no page.</summary>
[HarmonyPatch(typeof(SPP_TrainEngine), nameof(SPP_TrainEngine.updatePanel))]
internal static class CabinScreenUpdatePatch
{
    private static void Postfix(SPP_TrainEngine __instance)
    {
        if (__instance.TryGetComponent(out LayingPage page))
        {
            page.OnScreenUpdate();
        }
    }
}
