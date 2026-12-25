using ExcavationPlanner.Core.Deposits;
using ExcavationPlanner.Core.Shared;

namespace ExcavationPlanner.Core.UseCases;

/// <summary>The player marks the pit around a deposit, so that drones and ships dig it.</summary>
internal sealed class MarkPit
{
    private readonly IGame _game;
    private readonly MarkMemory _memory;
    private readonly PlanPit _planPit;

    public MarkPit(IGame game, MarkMemory memory, PlanPit planPit)
    {
        _game = game;
        _memory = memory;
        _planPit = planPit;
    }

    /// <summary>Returns null if there is nothing to mark.</summary>
    /// <param name="plan">The pit in the current terrain, or null if the deposit cannot be excavated.</param>
    public WorkProgress Execute(Deposit deposit, out PitPlan plan)
    {
        // The terrain may have changed since the player saw the plan.
        plan = _planPit.Execute(deposit);
        if (plan == null || plan.Terrain.DiggableBlocks == 0)
        {
            return null;
        }

        WorkProgress progress = _game.SetMiningAreas(new[] { plan.Box }, true);
        _memory.Remember(deposit.Id, plan.Box);
        return progress;
    }
}
