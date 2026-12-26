using UnityEngine;

namespace FoundryMods.Shared.Game;

/// <summary>
/// Writes to the log of the game, with the name of the mod in front. There is no method for errors on purpose: the game
/// sends logged errors, including the savegame, to its developers.
/// </summary>
internal static class ModLog
{
    /// <summary>This file is compiled into every mod, so its assembly is the mod.</summary>
    private static readonly string Prefix = "[" + typeof(ModLog).Assembly.GetName().Name + "] ";

    public static void Info(string message) => Debug.Log(Prefix + message);

    public static void Warning(string message) => Debug.LogWarning(Prefix + message);
}
