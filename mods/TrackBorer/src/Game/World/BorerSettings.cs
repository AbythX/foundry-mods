using System.Collections.Generic;

using C3.ModKit;

using TrackBorer.Core.Dialogs;
using TrackBorer.Core.Jobs;

namespace TrackBorer.Game.World;

/// <summary>
/// Stored per player by the game, by class name and identifier, so changing either one resets them.
/// </summary>
[ModSettingGroup]
[ModSettingTitle("Track Borer")]
public static class BorerSettings
{
    [ModSettingTitle("Speed while laying track (km/h)")]
    [ModSettingDescription(
        "How fast the train drives while it digs and lays track. A change is used the next time you start it.\n\n"
        + "More realistic: 5 to 20. The Drill Ship of the game moves at about 7 km/h.\n"
        + "Quick work: up to 173, the limit of the engine. The tunnel is then dug far ahead of the train, because it needs "
        + "about 320 m to stop.")]
    [ModSettingRange(WorkingSpeed.Slowest, WorkingSpeed.Fastest)]
    [ModSettingIdentifier("speed")]
    public static ModSetting<int> Speed = WorkingSpeed.Default;

    [ModSettingTitle("Distance (m)")]
    [ModSettingDescription("How much track the train lays. The screen in the cabin starts with this value, and remembers the last one here.")]
    [ModSettingRange(BorerDialog.ShortestDistance, BorerDialog.LongestDistance)]
    [ModSettingIdentifier("distance")]
    public static ModSetting<int> Distance = BorerDialog.DefaultDistance;

    /// <summary>
    /// Not a real setting: the game writes save-locked ones into every savegame, and offers nothing else to store data of a mod
    /// there. It does not read them when it loads a savegame, so <see cref="LoadJobs"/> does.
    /// </summary>
    [ModSettingTitle("Jobs")]
    [ModSettingDescription("Internal")]
    [ModSettingHidden]
    [ModSettingSaveLocked]
    [ModSettingIdentifier("jobs")]
    public static ModSetting<string> Jobs = "";

    /// <summary>The entry of a savegame with the mods and their save-locked settings.</summary>
    private const int ModDataEntry = 5;

    /// <summary>Not by the property, because the game refuses to change save-locked settings while a world is open.</summary>
    internal static void SetJobs(string jobs) => Jobs.load(jobs);

    /// <summary>Has to run for every world that is opened, also for new ones, so that no jobs of another world stay.</summary>
    /// <param name="savegame">Null for a new world.</param>
    internal static void LoadJobs(SaveFileReader savegame)
    {
        SetJobs("");
        Dictionary<ulong, string> values = [];
        if (savegame != null && savegame.TryGetEntry(ModDataEntry, out byte[] data)
            && ModDataSerialization.tryDeserialize(data, [], values) && values.TryGetValue(Jobs.id, out string jobs))
        {
            SetJobs(jobs);
        }
    }
}
