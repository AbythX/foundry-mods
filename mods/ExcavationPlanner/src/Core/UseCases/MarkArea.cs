using ExcavationPlanner.Core.Areas;
using ExcavationPlanner.Core.Shared;

namespace ExcavationPlanner.Core.UseCases;

/// <summary>
/// The player marks everything above the baseline in the selected chunks, so that drones and ships dig it.
/// </summary>
internal sealed class MarkArea
{
    private readonly IGame _game;
    private readonly PlanArea _planArea;

    public MarkArea(IGame game, PlanArea planArea)
    {
        _game = game;
        _planArea = planArea;
    }

    /// <summary>Returns null if there is nothing to mark.</summary>
    /// <param name="totals">What is in the selected chunks now.</param>
    public WorkProgress Execute(ChunkSelection selection, out AreaScan.Totals totals)
    {
        // The terrain may have changed since the player saw the plan.
        totals = _planArea.ExecuteAgain(selection);
        if (totals.BoxesToDig.Count == 0)
        {
            return null;
        }

        return _game.SetMiningAreas(totals.BoxesToDig, true);
    }
}
