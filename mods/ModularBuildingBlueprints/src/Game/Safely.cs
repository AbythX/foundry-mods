using System;

using UnityEngine;

namespace ModularBuildingBlueprints.Game;

/// <summary>Runs code that the game calls through a patch.</summary>
internal static class Safely
{
    /// <summary>Logs only a warning, because the game sends logged errors, including the savegame, to its developers.</summary>
    public static void Run(string name, Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[ModularBuildingBlueprints] " + name + " failed: " + ex);
        }
    }
}
