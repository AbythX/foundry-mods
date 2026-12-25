namespace ExcavationPlanner.Core.Shared;

/// <summary>Stored player settings. Values may be out of range, <see cref="Deposits.PitOptions"/> limits them.</summary>
internal interface ISettings
{
    int Margin { get; set; }
    int OrePatchExtraDepth { get; set; }
    int ReservoirExtraDepth { get; set; }
    int OreVeinExtraDepth { get; set; }
    bool DigToSurface { get; set; }

    /// <summary>World height of the highest layer to dig if <see cref="DigToSurface"/> is off. 0 is not set yet.</summary>
    int TopY { get; set; }

    /// <summary>How many chunks can be selected on the map.</summary>
    int MaxAreaChunks { get; }

    /// <summary>If this is off, nothing can be deleted and the popup does not offer it.</summary>
    bool AllowDelete { get; }
    bool DeleteLiquids { get; set; }
    bool BuildLiquidWalls { get; set; }
}
