using DepositDigger.Core;
using UnityEngine;

namespace DepositDigger.Game
{
    /// <summary>Translates the game's ore patches and reservoirs into a <see cref="Deposit"/>.</summary>
    internal static class DepositReader
    {
        public static bool IsSupported(Scannable scannable)
        {
            return scannable.type == ScannableRegistrationSystem.RESOURCE_TYPE_ORE_PATCH || IsReservoir(scannable);
        }

        public static Deposit Read(Scannable scannable)
        {
            ChunkManager.getChunkCoordsFromChunkIdx(scannable.chunkId, out var chunkX, out var chunkZ);
            var chunkOrigin = new Vector3Int(chunkX * Chunk.CHUNKSIZE_XZ, 0, chunkZ * Chunk.CHUNKSIZE_XZ);

            var deposit = new Deposit
            {
                Id = scannable.id,
                Name = scannable.terrainBlockType != null ? scannable.terrainBlockType.name : scannable.indicatorText,
                IsReservoir = IsReservoir(scannable),
                Box = ToBox(chunkOrigin + scannable.chunkLocalAABBPos, scannable.aabbSize),
                RequiredMiningLevel = scannable.requiredMiningHardnessLevel,
                IsReachable = scannable.requiredMiningHardnessLevel <= ResearchSystem.getUnlockedMiningHardnessLevel(),
            };

            if (deposit.IsReservoir)
            {
                ApplyLiveReservoir(deposit, scannable, chunkOrigin);
            }
            else
            {
                ApplyLiveOrePatch(deposit, scannable, chunkOrigin);
            }
            return deposit;
        }

        private static bool IsReservoir(Scannable scannable)
        {
            return scannable.type == ScannableRegistrationSystem.RESOURCE_TYPE_RESERVOIR;
        }

        private static void ApplyLiveOrePatch(Deposit deposit, Scannable scannable, Vector3Int chunkOrigin)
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
                    deposit.Remaining = $"{patch.remainingOre:N0} ore left";
                    ApplyLiveBox(deposit, ToBox(chunkOrigin + patch.aabbPos, patch.aabbSize));
                    return;
                }
            }
        }

        private static void ApplyLiveReservoir(Deposit deposit, Scannable scannable, Vector3Int chunkOrigin)
        {
            Chunk.ReservoirData data = default;
            if (ChunkManager.chunks_getReservoirData(scannable.chunkId, scannable.id, ref data) != IOBool.iotrue)
            {
                return;
            }

            ReservoirTemplate template = ItemTemplateManager.getReservoirTemplate(data.reservoirTypeId);
            if (template != null)
            {
                deposit.Name = template.name;
            }
            deposit.Remaining = $"{data.contentLeft.toLiter()} left";
            ApplyLiveBox(deposit, ToBox(chunkOrigin + data.aabbPos, data.aabbSize));
        }

        private static void ApplyLiveBox(Deposit deposit, BlockBox live)
        {
            BlockBox marker = deposit.Box;
            bool isUsed = deposit.TryUseLiveBox(live);
            Debug.Log($"[DepositDigger] {deposit.Name}: marker box {marker}, live box {live}, "
                + (isUsed ? "using live box" : "using marker box"));
        }

        private static BlockBox ToBox(Vector3Int min, Vector3Int size) =>
            BlockBox.FromSize(new BlockPos(min.x, min.y, min.z), size.x, size.y, size.z);
    }
}
