using C3.ModKit;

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
}
