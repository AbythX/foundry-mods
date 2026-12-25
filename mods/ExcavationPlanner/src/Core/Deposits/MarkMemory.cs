using System;
using System.Collections.Generic;

using ExcavationPlanner.Core.Terrain;

namespace ExcavationPlanner.Core.Deposits;

/// <summary>
/// Remembers which boxes were marked per deposit, so that they can be unmarked after the settings changed.
/// Only valid for one loaded world: another savegame has other marks.
/// </summary>
internal sealed class MarkMemory
{
    private readonly Dictionary<ulong, List<BlockBox>> _boxes = new Dictionary<ulong, List<BlockBox>>();

    /// <summary>The boxes marked since the deposit was last unmarked.</summary>
    public IReadOnlyList<BlockBox> Get(ulong deposit) =>
        _boxes.TryGetValue(deposit, out List<BlockBox> found) ? found : (IReadOnlyList<BlockBox>)Array.Empty<BlockBox>();

    /// <summary>Keeps only boxes that are not inside another one.</summary>
    public void Remember(ulong deposit, BlockBox box)
    {
        if (!_boxes.TryGetValue(deposit, out List<BlockBox> known))
        {
            _boxes[deposit] = known = new List<BlockBox>();
        }

        if (known.Exists(other => other.Contains(box, tolerance: 0)))
        {
            return;
        }

        known.RemoveAll(other => box.Contains(other, tolerance: 0));
        known.Add(box);
    }

    public void Forget(ulong deposit) => _boxes.Remove(deposit);
}
