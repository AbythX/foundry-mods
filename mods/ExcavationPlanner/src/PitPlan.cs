using UnityEngine;

namespace DepositDigger
{
    /// <summary>The box to excavate around a deposit, based on the current settings.</summary>
    internal sealed class PitPlan
    {
        private const int LowestY = 1;
        private const int HighestY = Chunk.CHUNKSIZE_Y - 1;

        /// <summary>Both corners are inclusive.</summary>
        public Vector3Int Min { get; private set; }
        public Vector3Int Max { get; private set; }
        public TerrainScan.Result Terrain { get; private set; }

        public Vector3Int Size => Max - Min + Vector3Int.one;

        public static PitPlan Create(DepositInfo deposit)
        {
            int margin = PitSettings.Margin;
            int floorY = Mathf.Clamp(deposit.DefaultFloorY - PitSettings.ExtraDepth(deposit), LowestY, HighestY);
            var min = new Vector3Int(deposit.Min.x - margin, floorY, deposit.Min.z - margin);

            int topY = PitSettings.digToSurface.value
                ? HighestY
                : Mathf.Clamp(deposit.Max.y + PitSettings.HeightAboveOre, floorY, HighestY);
            var max = new Vector3Int(deposit.Max.x + margin, topY, deposit.Max.z + margin);

            TerrainScan.Result terrain = TerrainScan.Scan(min, max);
            if (PitSettings.digToSurface.value)
            {
                // Without any loaded terrain the surface is unknown, so fall back to the deposit itself.
                int surface = terrain.HighestBlock >= 0 ? terrain.HighestBlock : deposit.Max.y;
                max.y = Mathf.Max(floorY, surface);
            }

            return new PitPlan { Min = min, Max = max, Terrain = terrain };
        }

        /// <summary>
        /// Uses the same event as the vanilla drone controller, so it is synced and saved by the game.
        /// </summary>
        public void Send(bool mark)
        {
            Vector3Int size = Size;
            var box = new AABB3D(Min.x, Min.y, Min.z, size.x, size.y, size.z);
            Debug.Log($"[DepositDigger] {(mark ? "Mark" : "Unmark")} {Min}..{Max}, {Terrain.DiggableBlocks} diggable blocks");
            GameRoot.addLockstepEvent(new GameRoot.SetMiningAreaEvent(box, mark));
        }
    }
}
