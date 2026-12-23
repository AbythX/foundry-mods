using UnityEngine;

namespace DepositDigger
{
    /// <summary>Read-only snapshot of an ore patch or reservoir, in native world coordinates.</summary>
    internal sealed class DepositInfo
    {
        public string Name;
        public bool IsReservoir;
        public Vector3Int Min;
        public Vector3Int Size;
        public bool IsReachable;
        public int RequiredMiningLevel;

        /// <summary>Formatted remaining content, or null if unknown.</summary>
        public string Remaining;

        public Vector3Int Max => Min + Size - Vector3Int.one;

        /// <summary>
        /// Pit floor without extra depth: the lowest ore layer, or the first layer on top of a reservoir,
        /// because reservoir blocks cannot be dug.
        /// </summary>
        public int DefaultFloorY => IsReservoir ? Max.y + 1 : Min.y;

        public static bool IsSupported(Scannable scannable)
        {
            return scannable.type == ScannableRegistrationSystem.RESOURCE_TYPE_ORE_PATCH || IsReservoirType(scannable);
        }

        public static DepositInfo From(Scannable scannable)
        {
            ChunkManager.getChunkCoordsFromChunkIdx(scannable.chunkId, out var chunkX, out var chunkZ);
            var chunkOrigin = new Vector3Int(chunkX * Chunk.CHUNKSIZE_XZ, 0, chunkZ * Chunk.CHUNKSIZE_XZ);

            var info = new DepositInfo
            {
                Name = scannable.terrainBlockType != null ? scannable.terrainBlockType.name : scannable.indicatorText,
                IsReservoir = IsReservoirType(scannable),
                Min = chunkOrigin + scannable.chunkLocalAABBPos,
                Size = scannable.aabbSize,
                RequiredMiningLevel = scannable.requiredMiningHardnessLevel,
                IsReachable = scannable.requiredMiningHardnessLevel <= ResearchSystem.getUnlockedMiningHardnessLevel(),
            };

            if (info.IsReservoir)
            {
                info.ApplyLiveReservoir(scannable, chunkOrigin);
            }
            else
            {
                info.ApplyLiveOrePatch(scannable, chunkOrigin);
            }
            return info;
        }

        private static bool IsReservoirType(Scannable scannable)
        {
            return scannable.type == ScannableRegistrationSystem.RESOURCE_TYPE_RESERVOIR;
        }

        private void ApplyLiveOrePatch(Scannable scannable, Vector3Int chunkOrigin)
        {
            uint count = ChunkManager.chunks_getOrePatchCount(scannable.chunkId);
            if (count == 0)
            {
                return;
            }

            var patches = new Chunk.OrePatchData[count];
            ChunkManager.chunks_populateOrePatchData(scannable.chunkId, patches, count);
            foreach (Chunk.OrePatchData patch in patches)
            {
                if (patch.id == scannable.id)
                {
                    Remaining = $"{patch.remainingOre:N0} ore left";
                    ApplyLiveBox(chunkOrigin + patch.aabbPos, patch.aabbSize);
                    return;
                }
            }
        }

        private void ApplyLiveReservoir(Scannable scannable, Vector3Int chunkOrigin)
        {
            Chunk.ReservoirData data = default;
            if (ChunkManager.chunks_getReservoirData(scannable.chunkId, scannable.id, ref data) != IOBool.iotrue)
            {
                return;
            }

            ReservoirTemplate template = ItemTemplateManager.getReservoirTemplate(data.reservoirTypeId);
            if (template != null)
            {
                Name = template.name;
            }
            Remaining = $"{data.contentLeft.toLiter()} left";
            ApplyLiveBox(chunkOrigin + data.aabbPos, data.aabbSize);
        }

        /// <summary>The live box is tighter than the one on the map marker, so prefer it if it is plausible.</summary>
        private void ApplyLiveBox(Vector3Int liveMin, Vector3Int liveSize)
        {
            Vector3Int liveMax = liveMin + liveSize - Vector3Int.one;
            Vector3Int low = Min - Vector3Int.one;
            Vector3Int high = Max + Vector3Int.one;
            bool isPlausible = liveSize.x > 0 && liveSize.y > 0 && liveSize.z > 0
                && Vector3Int.Max(liveMin, low) == liveMin
                && Vector3Int.Min(liveMax, high) == liveMax;

            Debug.Log($"[DepositDigger] {Name}: marker box {Min}..{Max}, live box {liveMin}..{liveMax}, "
                + (isPlausible ? "using live box" : "using marker box"));
            if (isPlausible)
            {
                Min = liveMin;
                Size = liveSize;
            }
        }
    }
}
