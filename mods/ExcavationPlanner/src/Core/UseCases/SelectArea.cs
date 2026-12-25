using System;

using ExcavationPlanner.Core.Areas;
using ExcavationPlanner.Core.Shared;
using ExcavationPlanner.Core.Terrain;

namespace ExcavationPlanner.Core.UseCases;

/// <summary>The player selects chunks on the map, up to the limit in the mod settings.</summary>
internal sealed class SelectArea
{
    private readonly ISettings _settings;

    public SelectArea(ISettings settings)
    {
        _settings = settings;
    }

    /// <summary>
    /// Adds the rectangle between two corners. Changes nothing and returns false if there would be more chunks than
    /// the limit.
    /// </summary>
    public bool Execute(ChunkSelection selection, ChunkPos from, ChunkPos to, out int limit)
    {
        limit = Math.Clamp(_settings.MaxAreaChunks, ChunkSelection.LowestLimit, ChunkSelection.HighestLimit);
        return selection.TryAdd(from, to, limit);
    }
}
