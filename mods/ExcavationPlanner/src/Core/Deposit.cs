namespace DepositDigger.Core
{
    /// <summary>Snapshot of an ore patch or reservoir.</summary>
    internal sealed class Deposit
    {
        /// <summary>Unique within a world.</summary>
        public ulong Id;
        public string Name;
        public bool IsReservoir;
        public BlockBox Box;
        public bool IsReachable;
        public int RequiredMiningLevel;

        /// <summary>Formatted remaining content, or null if unknown.</summary>
        public string Remaining;

        /// <summary>
        /// Pit floor without extra depth: the lowest ore layer, or the first layer on top of a reservoir,
        /// because reservoir blocks cannot be dug.
        /// </summary>
        public int DefaultFloorY => IsReservoir ? Box.Max.Y + 1 : Box.Min.Y;

        /// <summary>
        /// The live box is tighter than the one on the map marker, so prefer it if it is plausible.
        /// Returns false if it was rejected.
        /// </summary>
        public bool TryUseLiveBox(BlockBox live)
        {
            if (live.IsEmpty || !Box.Contains(live, tolerance: 1))
            {
                return false;
            }
            Box = live;
            return true;
        }
    }
}
