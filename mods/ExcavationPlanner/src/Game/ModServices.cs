using ExcavationPlanner.Core.Shared;
using ExcavationPlanner.Game.World;

namespace ExcavationPlanner.Game;

/// <summary>The implementations of the core's interfaces. They have no state of their own, so all worlds share them.</summary>
internal static class ModServices
{
    public static IGame Game { get; } = new GameAdapter();

    public static ISettings Settings { get; } = new SettingsAdapter();
}
