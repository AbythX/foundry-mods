using System;

using ExcavationPlanner.Core.Deposits;
using ExcavationPlanner.Core.Shared;

namespace ExcavationPlanner.Core.UseCases;

/// <summary>
/// The player deletes the terrain in the pit around a deposit right away, optionally with liquids and with walls against
/// new ones. Only if the mod settings allow it, and only after a confirmation.
/// </summary>
internal sealed class DeletePit
{
    private readonly IGame _game;
    private readonly ISettings _settings;
    private readonly PlanPit _planPit;

    public DeletePit(IGame game, ISettings settings, PlanPit planPit)
    {
        _game = game;
        _settings = settings;
        _planPit = planPit;
    }

    /// <param name="isConfirmed">False only asks for confirmation.</param>
    /// <param name="plan">The pit in the current terrain, or null if the deposit cannot be excavated.</param>
    /// <param name="progress">How far the deletion is, or null if it has not started.</param>
    public DeleteOutcome Execute(
        Deposit deposit, bool isConfirmed, out PitPlan plan, out WorkProgress progress)
    {
        progress = null;

        // The terrain and the setting may have changed since the player saw the plan.
        plan = _planPit.Execute(deposit);
        if (!_settings.AllowDelete)
        {
            return DeleteOutcome.NotAllowed;
        }

        if (plan == null || (plan.Terrain.DeletableBlocks == 0 && plan.Terrain.LiquidBlocks == 0))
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
        if (plan.Terrain.LiquidBlocks > 0 || plan.WallBlocks > 0)
        {
            _game.DeleteLiquids(plan.FullBox, buildWalls: plan.WallBlocks > 0);
        }

        if (plan.Terrain.DeletableBlocks > 0)
        {
            progress = _game.DeleteTerrain(plan.BoxesToDelete, Array.Empty<ulong>());
        }

        return DeleteOutcome.Started;
    }
}
