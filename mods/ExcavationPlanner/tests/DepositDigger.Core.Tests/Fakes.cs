using System;
using System.Collections.Generic;

namespace DepositDigger.Core.Tests
{
    internal sealed class FakeTerrain : ITerrain
    {
        public const byte Air = 0;
        public const byte Dirt = 1;
        public const byte Ore = 2;
        public const byte Building = 200;

        private readonly Dictionary<(int, int), byte[]> chunks = new();

        public List<byte> DiggableLookups { get; } = new();

        public int ChunkSize => 32;
        public int Height => 256;

        public ReadOnlySpan<byte> GetChunk(int chunkX, int chunkZ) =>
            chunks.TryGetValue((chunkX, chunkZ), out byte[] blocks) ? blocks : default(ReadOnlySpan<byte>);

        public bool IsDiggable(byte block)
        {
            DiggableLookups.Add(block);
            return block == Dirt;
        }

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
        public bool DigToSurface { get; set; } = true;
        public int HeightAboveDeposit { get; set; } = 5;
    }

    internal sealed class FakeGame : IGame
    {
        public FakeTerrain Terrain { get; } = new();
        ITerrain IGame.Terrain => Terrain;
        public bool IsResearchUnlocked { get; set; } = true;
        public List<(BlockBox Box, bool Mark)> Sent { get; } = new();

        public void SetMiningArea(BlockBox box, bool mark) => Sent.Add((box, mark));
    }

    internal static class Make
    {
        public static BlockBox Box(int minX, int minY, int minZ, int maxX, int maxY, int maxZ) =>
            new(new BlockPos(minX, minY, minZ), new BlockPos(maxX, maxY, maxZ));

        /// <summary>10 x 5 x 10 blocks at height 20 to 24.</summary>
        public static Deposit Deposit(bool isReservoir = false) => new()
        {
            Id = 5,
            Name = "Test ore",
            IsReservoir = isReservoir,
            IsReachable = true,
            RequiredMiningLevel = 3,
            Remaining = "7 left",
            Box = Box(0, 20, 0, 9, 24, 9),
        };
    }
}
