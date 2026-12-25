using System.Linq;

using ExcavationPlanner.Core.Areas;
using ExcavationPlanner.Core.Shared;
using ExcavationPlanner.Core.Terrain;

namespace ExcavationPlanner.Core.UseCases;

/// <summary>
/// The player removes all marks from the selected chunks. At any height, because the baseline may have been lower when the
/// marks were made.
/// </summary>
internal sealed class UnmarkArea
{
    private readonly IGame _game;

    public UnmarkArea(IGame game)
    {
        _game = game;
    }

    /// <summary>Returns false if nothing is selected.</summary>
    public bool Execute(ChunkSelection selection)
    {
        if (selection.Count == 0)
        {
            return false;
        }

        ITerrain terrain = _game.Terrain;
        _game.SetMiningAreas(
            selection.Chunks.Select(chunk => chunk.GetBox(terrain, 0, terrain.Height - 1)).ToList(), false);
        return true;
    }
}
