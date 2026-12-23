namespace DepositDigger.Core
{
    internal enum DepositKind
    {
        OrePatch,
        Reservoir,
        OreVein,
    }

    /// <summary>Snapshot of an ore patch, reservoir or ore vein.</summary>
    internal sealed class Deposit
    {
        /// <summary>Unique within a world.</summary>
        public ulong Id;
        public string Name;
        public DepositKind Kind;
        public BlockBox Box;
        public bool IsReachable;
        public int RequiredMiningLevel;

        /// <summary>Formatted content, such as the remaining ore, or null if unknown.</summary>
        public string Contents;

        /// <summary>Ore veins only: bottom of the highest row of drill points.</summary>
        public int FirstDrillRowY;

        /// <summary>
        /// Pit floor without extra depth: the lowest ore layer, or the first layer on top of a reservoir,
        /// because reservoir blocks cannot be dug. Ore veins reach down to the bottom of the world, so their pit ends
        /// at the first drill points.
        /// </summary>
        public int DefaultFloorY => Kind switch
        {
            DepositKind.Reservoir => Box.Max.Y + 1,
            DepositKind.OreVein => FirstDrillRowY,
            _ => Box.Min.Y,
        };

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
