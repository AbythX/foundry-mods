using System;
using System.Collections.Generic;

using TrackBorer.Core.Shared;
using TrackBorer.Core.UseCases;
using TrackBorer.Game.World;

namespace TrackBorer.Game.Laying;

/// <summary>
/// Network messages. The RPC runs in the simulation of every player at the same tick, so it must only depend on the synced
/// game state. The game finds it by the names of class and method, without the namespace.
/// </summary>
[FoundryRPC]
internal static class AbythXTrackBorerRpcs
{
    /// <summary>Called during the tick, with the engine, the number of new pieces and the result of the last one that was tried.</summary>
    public static event Action<ulong, int, LayResult> Finished;

    /// <param name="endOfTrack">The new pieces are connected to this one, one after the other.</param>
    public static void SendLayTrack(ulong vehicleId, TrackPiece endOfTrack, int pieces) =>
        Rpc.Lockstep.Run(LayTrackRpc, vehicleId, endOfTrack.FindEntity(), endOfTrack.LeavesAtFront ? 1 : 0, pieces);

    [FoundryRPC]
    private static void LayTrackRpc(ulong vehicleId, ulong endOfTrackId, int leavesAtFront, int pieces)
    {
        int laid = 0;
        LayResult result = LayResult.Failed;
        Safely.Run("Laying track", () =>
        {
            if (!new Locomotive(vehicleId).IsBorer || !TrackPiece.TryRead(endOfTrackId, leavesAtFront != 0, out TrackPiece piece))
            {
                return;
            }

            List<IWagon> wagons = Locomotive.GetWagons(vehicleId);
            do
            {
                // Stays correct if anything below throws.
                result = LayResult.Failed;
                if (!piece.TryGetNext(out piece))
                {
                    return;
                }

                result = LayTrack.Execute(new TrackSite(piece), wagons);
                laid += result == LayResult.Laid ? 1 : 0;
            }
            while (result == LayResult.Laid && laid < pieces);
        });
        Safely.Run("Continuing after laying track", () => Finished?.Invoke(vehicleId, laid, result));
    }
}
