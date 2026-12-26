using ExcavationPlanner.Core.Areas;
using ExcavationPlanner.Core.Shared;

namespace ExcavationPlanner.Core.UseCases;

/// <summary>
/// The player deletes everything above the baseline in the selected chunks right away, with trees and rocks, optionally with liquids and with
/// walls against new ones. Only if the mod settings allow it, and only after a confirmation.
/// </summary>
internal sealed class DeleteArea
{
    private readonly IGame _game;
    private readonly ISettings _settings;
    private readonly PlanArea _planArea;

    public DeleteArea(IGame game, ISettings settings, PlanArea planArea)
    {
        _game = game;
        _settings = settings;
        _planArea = planArea;
    }

    /// <param name="isConfirmed">False only asks for confirmation.</param>
    /// <param name="totals">What is in the selected chunks now.</param>
    /// <param name="progress">How far the deletion is, or null if it has not started.</param>
    public DeleteOutcome Execute(
        ChunkSelection selection, bool isConfirmed, out AreaScan.Totals totals, out WorkProgress progress)
    {
        progress = null;

        // The terrain and the setting may have changed since the player saw the plan.
        totals = _planArea.ExecuteAgain(selection);
        if (!_settings.AllowDelete)
        {
            return DeleteOutcome.NotAllowed;
        }

        if (totals.BoxesToDelete.Count == 0 && totals.LiquidBlocks == 0 && totals.TreesAndRocks.Count == 0)
        {
            return DeleteOutcome.NothingToDelete;
        }

        if (!isConfirmed)
        {
            return DeleteOutcome.NeedsConfirmation;
        }

        // Liquids disappear at once.
        progress = new WorkProgress(0);

        // First, so that they do not flow into the new pit.
        if (totals.LiquidBlocks > 0 || totals.WallBlocks > 0)
        {
            _game.DeleteLiquids(totals.ChunksToDelete, _planArea.BaselineY + 1, buildWalls: totals.WallBlocks > 0);
        }

        if (totals.BoxesToDelete.Count > 0 || totals.TreesAndRocks.Count > 0)
        {
            progress = _game.DeleteTerrain(totals.BoxesToDelete, totals.TreesAndRocks);
        }

        return DeleteOutcome.Started;
    }
}
