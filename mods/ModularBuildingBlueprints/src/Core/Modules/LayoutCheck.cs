namespace ModularBuildingBlueprints.Core.Modules;

internal enum LayoutCheck
{
    Ok,

    /// <summary>The layout does not fit the building, for example after a game update.</summary>
    DoesNotFit,

    /// <summary>A module needs research that is not finished.</summary>
    NotUnlocked,
}
