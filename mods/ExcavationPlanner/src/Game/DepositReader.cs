using System.Collections.Generic;
using System.Linq;
using ExcavationPlanner.Core;
using UnityEngine;

namespace ExcavationPlanner.Game
{
    /// <summary>Translates the game's ore patches, reservoirs and ore veins into a <see cref="Deposit"/>.</summary>
    internal static class DepositReader
    {
        public static bool IsSupported(Scannable scannable)
        {
            return scannable.type == ScannableRegistrationSystem.RESOURCE_TYPE_ORE_PATCH
                || scannable.type == ScannableRegistrationSystem.RESOURCE_TYPE_RESERVOIR
                || IsPartOfOreVein(scannable);
        }

        public static Deposit Read(Scannable scannable) =>
            IsPartOfOreVein(scannable) ? ReadOreVein(scannable) : ReadOrePatchOrReservoir(scannable);

        /// <summary>The drill points have their own markers, close to the one of the vein.</summary>
        private static bool IsPartOfOreVein(Scannable scannable)
        {
            return scannable.type == ScannableRegistrationSystem.RESOURCE_TYPE_ORE_VEIN
                || scannable.type == ScannableRegistrationSystem.RESOURCE_TYPE_ORE_VEIN_DRILL_POINT;
        }

        private static Deposit ReadOreVein(Scannable scannable)
        {
            OreVein vein = FindOreVein(scannable.id);
            vein.getOreVeinVisualDetails(out Vector3Int min, out Vector3Int max, out _, out _, out _);
            return new Deposit
            {
                Id = vein.id,
                Name = vein.template.mineableBlockType.name,
                Kind = DepositKind.OreVein,
                Box = new BlockBox(new BlockPos(min.x, min.y, min.z), new BlockPos(max.x, max.y, max.z)),
                IsReachable = true,
                Contents = $"{vein.drillPoints.Length} drill points",
                FirstDrillRowY = vein.drillPoints.Length > 0 ? vein.drillPoints.Max(point => point.position.y) : max.y,
            };
        }

        private static OreVein FindOreVein(ulong veinOrDrillPointId)
        {
            Dictionary<ulong, OreVein> veins = GameRoot.World.Systems.Get<OreVeinSpawningSystem>().GetSpawnedOreVeins();
            return veins.TryGetValue(veinOrDrillPointId, out OreVein vein)
                ? vein
                : veins.Values.First(other => other.scanPoints.Any(point => point.id == veinOrDrillPointId));
        }

        private static Deposit ReadOrePatchOrReservoir(Scannable scannable)
        {
            ChunkManager.getChunkCoordsFromChunkIdx(scannable.chunkId, out var chunkX, out var chunkZ);
            var chunkOrigin = new Vector3Int(chunkX * Chunk.CHUNKSIZE_XZ, 0, chunkZ * Chunk.CHUNKSIZE_XZ);
            bool isReservoir = scannable.type == ScannableRegistrationSystem.RESOURCE_TYPE_RESERVOIR;

            var deposit = new Deposit
            {
                Id = scannable.id,
                Name = scannable.terrainBlockType != null ? scannable.terrainBlockType.name : scannable.indicatorText,
                Kind = isReservoir ? DepositKind.Reservoir : DepositKind.OrePatch,
                Box = ToBox(chunkOrigin + scannable.chunkLocalAABBPos, scannable.aabbSize),
                RequiredMiningLevel = scannable.requiredMiningHardnessLevel,
                IsReachable = scannable.requiredMiningHardnessLevel <= ResearchSystem.getUnlockedMiningHardnessLevel(),
            };

            if (isReservoir)
            {
                ApplyLiveReservoir(deposit, scannable, chunkOrigin);
            }
            else
            {
                ApplyLiveOrePatch(deposit, scannable, chunkOrigin);
            }
            return deposit;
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
                    deposit.Contents = $"{patch.remainingOre:N0} ore left";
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
            deposit.Contents = $"{data.contentLeft.toLiter()} left";
            ApplyLiveBox(deposit, ToBox(chunkOrigin + data.aabbPos, data.aabbSize));
        }

        private static void ApplyLiveBox(Deposit deposit, BlockBox live)
        {
            BlockBox marker = deposit.Box;
            bool isUsed = deposit.TryUseLiveBox(live);
            Debug.Log($"[ExcavationPlanner] {deposit.Name}: marker box {marker}, live box {live}, "
                + (isUsed ? "using live box" : "using marker box"));
        }

        private static BlockBox ToBox(Vector3Int min, Vector3Int size) =>
            BlockBox.FromSize(new BlockPos(min.x, min.y, min.z), size.x, size.y, size.z);
    }
}
