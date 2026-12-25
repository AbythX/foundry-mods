using ExcavationPlanner.Core;

namespace ExcavationPlanner.Game;

/// <summary>Gives the core access to <see cref="PitSettings"/>.</summary>
internal sealed class SettingsAdapter : ISettings
{
    public int Margin
    {
        get => PitSettings.margin.value;
        set => PitSettings.margin.value = value;
    }

    public int OrePatchExtraDepth
    {
        get => PitSettings.extraDepth.value;
        set => PitSettings.extraDepth.value = value;
    }

    public int ReservoirExtraDepth
    {
        get => PitSettings.reservoirExtraDepth.value;
        set => PitSettings.reservoirExtraDepth.value = value;
    }

    public int OreVeinExtraDepth
    {
        get => PitSettings.veinExtraDepth.value;
        set => PitSettings.veinExtraDepth.value = value;
    }

    public bool DigToSurface
    {
        get => PitSettings.digToSurface.value;
        set => PitSettings.digToSurface.value = value;
    }

    public int HeightAboveDeposit
    {
        get => PitSettings.heightAboveOre.value;
        set => PitSettings.heightAboveOre.value = value;
    }

    public int MaxAreaChunks => PitSettings.maxAreaChunks.value;

    public bool AllowDelete => PitSettings.allowDelete.value;

    public bool DeleteLiquids
    {
        get => PitSettings.deleteLiquids.value;
        set => PitSettings.deleteLiquids.value = value;
    }

    public bool BuildLiquidWalls
    {
        get => PitSettings.liquidWalls.value;
        set => PitSettings.liquidWalls.value = value;
    }
}
