using System.Linq;

using ExcavationPlanner.Core.Deposits;
using ExcavationPlanner.Core.Shared;

namespace ExcavationPlanner.Core.UseCases;

/// <summary>
/// The player removes all marks from the pit around a deposit, also those from earlier, larger settings.
/// </summary>
internal sealed class UnmarkPit
{
    private readonly IGame _game;
    private readonly MarkMemory _memory;
    private readonly PlanPit _planPit;

    public UnmarkPit(IGame game, MarkMemory memory, PlanPit planPit)
    {
        _game = game;
        _memory = memory;
        _planPit = planPit;
    }

    /// <param name="plan">The pit in the current terrain, or null if the deposit cannot be excavated.</param>
    public void Execute(Deposit deposit, out PitPlan plan)
    {
        plan = _planPit.Execute(deposit);
        if (plan == null)
        {
            return;
        }

        _game.SetMiningAreas(_memory.GetOutside(deposit.Id, plan.FullBox).Prepend(plan.FullBox).ToList(), false);
        _memory.Forget(deposit.Id);
    }
}
