using System;
using UnityEngine;

namespace ExcavationPlanner.Game
{
    /// <summary>Runs code that Unity calls directly.</summary>
    internal static class Safely
    {
        /// <summary>
        /// Returns false if the action failed. Logs only a warning, because the game sends logged errors, including the
        /// savegame, to its developers.
        /// </summary>
        public static bool Run(string name, Action action)
        {
            try
            {
                action();
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[ExcavationPlanner] " + name + " failed: " + ex);
                return false;
            }
        }
    }
}
