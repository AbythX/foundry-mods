using System;

namespace FoundryMods.Shared.Game;

/// <summary>Runs code that Unity or the game calls directly, for example through a patch.</summary>
internal static class Safely
{
    /// <summary>Returns false if the action failed, and logs a warning.</summary>
    public static bool Run(string name, Action action)
    {
        try
        {
            action();
            return true;
        }
        catch (Exception ex)
        {
            ModLog.Warning(name + " failed: " + ex);
            return false;
        }
    }
}
