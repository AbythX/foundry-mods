using System;

using ExcavationPlanner.Core.Shared;

namespace ExcavationPlanner.Core.Deposits;

/// <summary>The settings that apply to one deposit, limited to their allowed ranges.</summary>
internal readonly struct PitOptions(int margin, int extraDepth, bool digToSurface, int topY,
    DepositKind kind = DepositKind.OrePatch, bool deleteLiquids = false,
    bool buildLiquidWalls = false)
{
    public const int MaxMargin = 64;
    public const int MinExtraDepth = -32;
    public const int MaxExtraDepth = 64;

    /// <summary>Ore veins already reach the bottom of the world, so their pit can only end higher.</summary>
    public const int MinVeinExtraDepth = -200;
    public const int MaxVeinExtraDepth = 0;
    public const int MinTopY = 1;

    public readonly int Margin = Math.Clamp(margin, 0, MaxMargin);
    public readonly int ExtraDepth = ClampExtraDepth(extraDepth, kind);
    public readonly bool DigToSurface = digToSurface;

    /// <summary>World height of the highest layer to dig. Not used if <see cref="DigToSurface"/> is set.</summary>
    public readonly int TopY = Math.Max(topY, MinTopY);
    public readonly bool DeleteLiquids = deleteLiquids;

    /// <summary>Only together with <see cref="DeleteLiquids"/>.</summary>
    public readonly bool BuildLiquidWalls = deleteLiquids && buildLiquidWalls;

    public static int ClampExtraDepth(int depth, DepositKind kind) => kind == DepositKind.OreVein
        ? Math.Clamp(depth, MinVeinExtraDepth, MaxVeinExtraDepth)
        : Math.Clamp(depth, MinExtraDepth, MaxExtraDepth);

    public static PitOptions From(ISettings settings, DepositKind kind) => new(
        settings.Margin,
        kind switch
        {
            DepositKind.Reservoir => settings.ReservoirExtraDepth,
            DepositKind.OreVein => settings.OreVeinExtraDepth,
            _ => settings.OrePatchExtraDepth,
        },
        settings.DigToSurface,
        settings.TopY,
        kind,
        settings.AllowDelete && settings.DeleteLiquids,
        settings.BuildLiquidWalls);
}
