using C3.ModKit;
using UnityEngine;

namespace DepositDigger
{
    /// <summary>Last used pit settings. Changed in the popup and stored per player by the game.</summary>
    [ModSettingGroup]
    [ModSettingTitle("Pit defaults")]
    public static class PitSettings
    {
        public const int MaxMargin = 64;
        public const int MinExtraDepth = -32;
        public const int MaxExtraDepth = 64;
        public const int MaxHeightAboveOre = 200;

        [ModSettingTitle("Blocks around the deposit")]
        public static ModSetting<int> margin = 5;

        [ModSettingTitle("Ore patches: extra depth below the patch")]
        public static ModSetting<int> extraDepth = 0;

        [ModSettingTitle("Reservoirs: extra depth below the reservoir's top")]
        public static ModSetting<int> reservoirExtraDepth = 0;

        [ModSettingTitle("Dig up to the surface")]
        public static ModSetting<bool> digToSurface = true;

        [ModSettingTitle("Height above the deposit (if not up to the surface)")]
        public static ModSetting<int> heightAboveOre = 5;

        internal static int Margin => Mathf.Clamp(margin.value, 0, MaxMargin);

        internal static ModSetting<int> ExtraDepthSetting(DepositInfo deposit) =>
            deposit.IsReservoir ? reservoirExtraDepth : extraDepth;

        internal static int ExtraDepth(DepositInfo deposit) =>
            Mathf.Clamp(ExtraDepthSetting(deposit).value, MinExtraDepth, MaxExtraDepth);

        internal static int HeightAboveOre => Mathf.Clamp(heightAboveOre.value, 0, MaxHeightAboveOre);
    }
}
