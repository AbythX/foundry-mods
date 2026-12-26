using ExcavationPlanner.Core.Deposits;
using ExcavationPlanner.Core.Shared;

namespace ExcavationPlanner.Core.UseCases;

/// <summary>
/// The player clicks an ore patch, reservoir or ore vein and sees which pit the settings give, before anything is changed.
/// </summary>
internal sealed class PlanPit(IGame game, ISettings settings)
{
    /// <summary>Why there is no pit for a deposit.</summary>
    public enum Blocker
    {
        None,
        OutOfReach,
        ResearchMissing,
    }

    private readonly IGame _game = game;
    private readonly ISettings _settings = settings;

    /// <summary>Reads the current terrain. Returns null if <see cref="GetBlocker"/> finds a reason against it.</summary>
    public PitPlan Execute(Deposit deposit) => GetBlocker(deposit) == Blocker.None
        ? PitPlan.Create(deposit, PitOptions.From(_settings, deposit.Kind), _game.Terrain)
        : null;

    public Blocker GetBlocker(Deposit deposit)
    {
        if (!deposit.IsReachable)
        {
            return Blocker.OutOfReach;
        }

        return _game.IsResearchUnlocked ? Blocker.None : Blocker.ResearchMissing;
    }
}
