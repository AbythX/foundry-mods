using ExcavationPlanner.Core.Shared;

namespace ExcavationPlanner.Game.World;

/// <summary>Gives the core access to <see cref="PitSettings"/>.</summary>
internal sealed class SettingsAdapter : ISettings
{
    public int Margin
    {
        get => PitSettings.Margin.value;
        set => PitSettings.Margin.value = value;
    }

    public int OrePatchExtraDepth
    {
        get => PitSettings.ExtraDepth.value;
        set => PitSettings.ExtraDepth.value = value;
    }

    public int ReservoirExtraDepth
    {
        get => PitSettings.ReservoirExtraDepth.value;
        set => PitSettings.ReservoirExtraDepth.value = value;
    }

    public int OreVeinExtraDepth
    {
        get => PitSettings.VeinExtraDepth.value;
        set => PitSettings.VeinExtraDepth.value = value;
    }

    public bool DigToSurface
    {
        get => PitSettings.DigToSurface.value;
        set => PitSettings.DigToSurface.value = value;
    }

    public int HeightAboveDeposit
    {
        get => PitSettings.HeightAboveOre.value;
        set => PitSettings.HeightAboveOre.value = value;
    }

    public int MaxAreaChunks => PitSettings.MaxAreaChunks.value;

    public bool AllowDelete => PitSettings.AllowDelete.value;

    public bool DeleteLiquids
    {
        get => PitSettings.DeleteLiquids.value;
        set => PitSettings.DeleteLiquids.value = value;
    }

    public bool BuildLiquidWalls
    {
        get => PitSettings.LiquidWalls.value;
        set => PitSettings.LiquidWalls.value = value;
    }
}
