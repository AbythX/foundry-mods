using System;
using System.Collections.Generic;

namespace ExcavationPlanner.Core.Tests
{
    internal sealed class FakeTerrain : ITerrain
    {
        public const byte Air = 0;
        public const byte Dirt = 1;
        public const byte Ore = 2;
        public const byte HardRock = 3;
        public const byte Building = 200;

        private readonly Dictionary<(int, int), byte[]> chunks = new();

        private readonly Dictionary<(int, int), byte[]> liquids = new();

        public List<byte> DiggableLookups { get; } = new();

        public int ChunkSize => 32;
        public int Height => 256;

        public ReadOnlySpan<byte> GetChunk(int chunkX, int chunkZ) =>
            chunks.TryGetValue((chunkX, chunkZ), out byte[] blocks) ? blocks : default(ReadOnlySpan<byte>);

        public ReadOnlySpan<byte> GetLiquids(int chunkX, int chunkZ) =>
            liquids.TryGetValue((chunkX, chunkZ), out byte[] amounts) ? amounts : default(ReadOnlySpan<byte>);

        /// <summary>Only for chunk 0, 0.</summary>
        public void SetLiquid(int x, int y, int z, byte amount)
        {
            if (!liquids.TryGetValue((0, 0), out byte[] amounts))
            {
                liquids[(0, 0)] = amounts = new byte[ChunkSize * ChunkSize * Height];
            }
            amounts[x + z * ChunkSize + y * ChunkSize * ChunkSize] = amount;
        }

        public bool IsDiggable(byte block)
        {
            DiggableLookups.Add(block);
            return block == Dirt;
        }

        public bool IsTooHard(byte block) => block == HardRock;

        public bool IsBuilding(byte block) => block == Building;

        /// <summary>Loads a chunk filled with dirt from the bottom up to the surface. -1 loads an empty chunk.</summary>
        public FakeTerrain Load(int chunkX, int chunkZ, int surfaceY)
        {
            var blocks = new byte[ChunkSize * ChunkSize * Height];
            Array.Fill(blocks, Dirt, 0, (surfaceY + 1) * ChunkSize * ChunkSize);
            chunks[(chunkX, chunkZ)] = blocks;
            return this;
        }

        /// <summary>Loads all chunks close to the origin.</summary>
        public FakeTerrain LoadAll(int surfaceY)
        {
            for (int x = -4; x <= 4; x++)
            {
                for (int z = -4; z <= 4; z++)
                {
                    Load(x, z, surfaceY);
                }
            }
            return this;
        }

        public void UnloadAll() => chunks.Clear();

        public void Set(int x, int y, int z, byte block)
        {
            int chunkX = (int)Math.Floor(x / (double)ChunkSize);
            int chunkZ = (int)Math.Floor(z / (double)ChunkSize);
            int index = (x - chunkX * ChunkSize) + (z - chunkZ * ChunkSize) * ChunkSize + y * ChunkSize * ChunkSize;
            chunks[(chunkX, chunkZ)][index] = block;
        }
    }

    internal sealed class FakeSettings : IPitSettings
    {
        public int Margin { get; set; } = 5;
        public int OrePatchExtraDepth { get; set; }
        public int ReservoirExtraDepth { get; set; }
        public int OreVeinExtraDepth { get; set; }
        public bool DigToSurface { get; set; } = true;
        public int HeightAboveDeposit { get; set; } = 5;
        public int MaxAreaChunks { get; set; } = 256;
        public bool AllowDelete { get; set; } = true;
        public bool DeleteLiquids { get; set; }
        public bool BuildLiquidWalls { get; set; }
    }

    internal sealed class FakeGame : IGame
    {
        public FakeTerrain Terrain { get; } = new();
        ITerrain IGame.Terrain => Terrain;
        public bool IsResearchUnlocked { get; set; } = true;
        public List<(BlockBox Box, bool Mark)> Sent { get; } = new();

        public void SetMiningArea(BlockBox box, bool mark) => Sent.Add((box, mark));

        public List<(IReadOnlyList<BlockBox> Boxes, bool Mark)> SentAreas { get; } = new();

        public void SetMiningAreas(IReadOnlyList<BlockBox> boxes, bool mark) => SentAreas.Add((boxes, mark));

        public int PlayerGroundY { get; set; } = 50;

        /// <summary>Position of the only building.</summary>
        public BlockPos? Building { get; set; }

        public bool HasBuildings(BlockBox box) =>
            Building is BlockPos pos && box.Contains(new BlockBox(pos, pos), tolerance: 0);

        public List<BlockBox> Deleted { get; } = new();

        public void DeleteTerrain(IReadOnlyList<BlockBox> boxes) => Deleted.AddRange(boxes);

        public List<(BlockBox Box, bool Walls)> DeletedLiquids { get; } = new();

        public void DeleteLiquids(BlockBox box, bool buildWalls) => DeletedLiquids.Add((box, buildWalls));

        public List<(IReadOnlyList<ChunkPos> Chunks, int MinY, bool Walls)> DeletedAreaLiquids { get; } = new();

        public void DeleteLiquids(IReadOnlyList<ChunkPos> chunks, int minY, bool buildWalls) =>
            DeletedAreaLiquids.Add((chunks, minY, buildWalls));
    }

    internal static class Make
    {
        public static BlockBox Box(int minX, int minY, int minZ, int maxX, int maxY, int maxZ) =>
            new(new BlockPos(minX, minY, minZ), new BlockPos(maxX, maxY, maxZ));

        /// <summary>10 x 5 x 10 blocks at height 20 to 24.</summary>
        public static Deposit Deposit(DepositKind kind = DepositKind.OrePatch) => new()
        {
            Id = 5,
            Name = "Test ore",
            Kind = kind,
            IsReachable = true,
            RequiredMiningLevel = 3,
            Contents = "7 left",
            Box = Box(0, 20, 0, 9, 24, 9),
        };

        /// <summary>From the bottom of the world up to height 100, with the first drill points at height 60.</summary>
        public static Deposit Vein()
        {
            Deposit vein = Deposit(DepositKind.OreVein);
            vein.Box = Box(0, 0, 0, 9, 100, 9);
            vein.FirstDrillRowY = 60;
            return vein;
        }
    }
}
