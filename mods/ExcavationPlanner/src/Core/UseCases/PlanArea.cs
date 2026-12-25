using ExcavationPlanner.Core.Areas;
using ExcavationPlanner.Core.Shared;

namespace ExcavationPlanner.Core.UseCases;

/// <summary>
/// The player sees what is above the baseline in the selected chunks, before anything is changed. Keeps the baseline and
/// what it has read, because there can be thousands of chunks.
/// </summary>
internal sealed class PlanArea
{
    private readonly IGame _game;
    private readonly ISettings _settings;
    private readonly AreaScan _scan;

    public PlanArea(IGame game, ISettings settings)
    {
        _game = game;
        _settings = settings;
        _scan = new AreaScan(game);
    }

    /// <summary>The highest layer that stays. Everything above it is dug.</summary>
    public int BaselineY => _scan.BaselineY;

    public bool DeletesLiquids => _settings.AllowDelete && _settings.DeleteLiquids;

    public bool BuildsWalls => DeletesLiquids && _settings.BuildLiquidWalls;

    /// <summary>Only reads chunks that are not known yet.</summary>
    public AreaScan.Totals Execute(ChunkSelection selection) => _scan.GetTotals(selection.Chunks, BuildsWalls);

    /// <summary>Reads everything again, because the terrain or the settings may have changed.</summary>
    public AreaScan.Totals ExecuteAgain(ChunkSelection selection)
    {
        _scan.Reset(countLiquids: DeletesLiquids);
        return Execute(selection);
    }

    public void ChangeBaseline(int delta) => _scan.SetBaseline(BaselineY + delta);

    /// <summary>The ground below the player stays.</summary>
    public void SetBaselineToPlayer() => _scan.SetBaseline(_game.PlayerGroundY);
}
