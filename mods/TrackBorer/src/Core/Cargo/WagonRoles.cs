using System.Collections.Generic;
using System.Linq;

using TrackBorer.Core.Shared;

namespace TrackBorer.Core.Cargo;

/// <summary>
/// Which wagon is for what. A loading station serves one wagon, and has no filter: it could not unload the rubble but keep the
/// tracks. So the first wagon behind the engine is for tracks and the others are for rubble. A single one is for both.
/// </summary>
/// <param name="wagons">In their order behind the engine.</param>
internal sealed class WagonRoles(IReadOnlyList<IWagon> wagons)
{
    public bool AreSeparate => wagons.Count > 1;

    public IReadOnlyList<IWagon> ForTracks { get; } = [.. wagons.Take(1)];

    public IReadOnlyList<IWagon> ForRubble { get; } = [.. wagons.Count > 1 ? wagons.Skip(1) : wagons];
}
