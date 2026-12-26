namespace ExcavationPlanner.Core.UseCases;

/// <summary>What happened when the player asked to harvest trees and rocks.</summary>
internal enum HarvestOutcome
{
    NothingToHarvest,

    /// <summary>Nothing is harvested yet. The player has to confirm first.</summary>
    NeedsConfirmation,
    Started,
}
