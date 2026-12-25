namespace ExcavationPlanner.Core.UseCases;

/// <summary>What happened when the player asked to delete terrain.</summary>
internal enum DeleteOutcome
{
    /// <summary>The player has not turned on deleting in the mod settings.</summary>
    NotAllowed,
    NothingToDelete,

    /// <summary>Nothing is deleted yet. The player has to confirm first.</summary>
    NeedsConfirmation,
    Started,
}
