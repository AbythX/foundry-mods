using HarmonyLib;

using TrackBorer.Game.Ui;

namespace TrackBorer.Game.Patches;

/// <summary>Runs for every engine that the game starts to display.</summary>
[HarmonyPatch(typeof(SPP_TrainEngine), nameof(SPP_TrainEngine.initForTrainVehicle))]
internal static class CabinScreenPatch
{
    private static void Postfix(SPP_TrainEngine __instance, TrainVehicleTemplate tvt, ulong relatedEntityId) =>
        Safely.Run("Setting up the screen", () => CabinScreen.SetUp(__instance, tvt, relatedEntityId));
}
