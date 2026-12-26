using ExcavationPlanner.Core.Areas;
using ExcavationPlanner.Core.Shared;

namespace ExcavationPlanner.Core.UseCases;

/// <summary>
/// The player harvests all trees and rocks that reach above the baseline in the selected chunks, also where there is
/// nothing to dig. Drones cannot do it, because the game only has marks for blocks. Only after a confirmation, because it
/// happens right away.
/// </summary>
internal sealed class HarvestArea
{
    private readonly IGame _game;
    private readonly PlanArea _planArea;

    public HarvestArea(IGame game, PlanArea planArea)
    {
        _game = game;
        _planArea = planArea;
    }

    /// <param name="isConfirmed">False only asks for confirmation.</param>
    /// <param name="totals">What is in the selected chunks now.</param>
    /// <param name="progress">How far the harvest is, or null if it has not started.</param>
    public HarvestOutcome Execute(
        ChunkSelection selection, bool isConfirmed, out AreaScan.Totals totals, out WorkProgress progress)
    {
        progress = null;

        // The trees may have changed since the player saw the plan.
        totals = _planArea.ExecuteAgain(selection);
        if (totals.TreesAndRocks.Count == 0)
        {
            return HarvestOutcome.NothingToHarvest;
        }

        if (!isConfirmed)
        {
            return HarvestOutcome.NeedsConfirmation;
        }

        progress = _game.Harvest(totals.TreesAndRocks);
        return HarvestOutcome.Started;
    }
}
