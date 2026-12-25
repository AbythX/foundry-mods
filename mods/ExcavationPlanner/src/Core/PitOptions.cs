using System;

namespace ExcavationPlanner.Core
{
    /// <summary>The settings that apply to one deposit, limited to their allowed ranges.</summary>
    internal readonly struct PitOptions
    {
        public const int MaxMargin = 64;
        public const int MinExtraDepth = -32;
        public const int MaxExtraDepth = 64;

        /// <summary>Ore veins already reach the bottom of the world, so their pit can only end higher.</summary>
        public const int MinVeinExtraDepth = -200;
        public const int MaxVeinExtraDepth = 0;
        public const int MaxHeightAboveDeposit = 200;

        public readonly int Margin;
        public readonly int ExtraDepth;
        public readonly bool DigToSurface;
        public readonly int HeightAboveDeposit;
        public readonly bool DeleteLiquids;

        /// <summary>Only together with <see cref="DeleteLiquids"/>.</summary>
        public readonly bool BuildLiquidWalls;

        public PitOptions(int margin, int extraDepth, bool digToSurface, int heightAboveDeposit,
            DepositKind kind = DepositKind.OrePatch, bool deleteLiquids = false,
            bool buildLiquidWalls = false)
        {
            Margin = Math.Clamp(margin, 0, MaxMargin);
            ExtraDepth = ClampExtraDepth(extraDepth, kind);
            DigToSurface = digToSurface;
            HeightAboveDeposit = Math.Clamp(heightAboveDeposit, 0, MaxHeightAboveDeposit);
            DeleteLiquids = deleteLiquids;
            BuildLiquidWalls = deleteLiquids && buildLiquidWalls;
        }

        public static int ClampExtraDepth(int depth, DepositKind kind) => kind == DepositKind.OreVein
            ? Math.Clamp(depth, MinVeinExtraDepth, MaxVeinExtraDepth)
            : Math.Clamp(depth, MinExtraDepth, MaxExtraDepth);

        public static PitOptions From(IPitSettings settings, DepositKind kind) => new PitOptions(
            settings.Margin,
            kind switch
            {
                DepositKind.Reservoir => settings.ReservoirExtraDepth,
                DepositKind.OreVein => settings.OreVeinExtraDepth,
                _ => settings.OrePatchExtraDepth,
            },
            settings.DigToSurface,
            settings.HeightAboveDeposit,
            kind,
            settings.AllowDelete && settings.DeleteLiquids,
            settings.BuildLiquidWalls);
    }
}
