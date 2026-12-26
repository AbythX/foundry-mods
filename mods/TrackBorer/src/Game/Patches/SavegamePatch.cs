using HarmonyLib;

using TrackBorer.Game.World;

namespace TrackBorer.Game.Patches;

/// <summary>Runs before every world that is opened: new ones, savegames, and those of other players.</summary>
[HarmonyPatch(typeof(GlobalStateManager), nameof(GlobalStateManager.setDataForNextGameSceneLoad))]
internal static class SavegamePatch
{
    private static void Prefix(SaveFileReader saveFileReader) =>
        Safely.Run("Reading the jobs of the savegame", () => BorerSettings.LoadJobs(saveFileReader));
}
