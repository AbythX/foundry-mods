using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using C3.ModKit;
using ExcavationPlanner.Core;
using HarmonyLib;
using Xunit;

namespace ExcavationPlanner.Game.Tests
{
    /// <summary>
    /// Checks what the compiler cannot: things the mod finds by name, and assumptions about the game's data.
    /// Runs without Unity, so native calls do not work here.
    /// </summary>
    public class GameContractTests
    {
        private const BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        public static IEnumerable<object[]> PatchClasses() =>
            typeof(DepositReader).Assembly.GetTypes()
                .Where(type => type.GetCustomAttributes<HarmonyPatch>().Any())
                .Select(type => new object[] { type.Name });

        [Fact]
        public void AllPatchesAreFound() => Assert.Equal(4, PatchClasses().Count());

        [Theory]
        [MemberData(nameof(PatchClasses))]
        public void PatchedMethodExistsOnce(string patchClass)
        {
            HarmonyMethod target = typeof(DepositReader).Assembly.GetTypes().Single(type => type.Name == patchClass)
                .GetCustomAttribute<HarmonyPatch>().info;

            Assert.Single(target.declaringType.GetMethods(AnyInstance | BindingFlags.Static | BindingFlags.DeclaredOnly),
                method => method.Name == target.methodName);
        }

        [Theory]
        [InlineData(typeof(FastMapMarkers.MarkerEntry), "_bufferIndex", typeof(int))]
        [InlineData(typeof(MapMarkerSystem), "scannablesByMarkerBufferIndex", typeof(Dictionary<int, Scannable>))]
        [InlineData(typeof(MapMarkerSystem), "registeredTypes",
            typeof(Dictionary<string, MapMarkerSystem.MarkerTypeRegistration>))]
        public void PrivateFieldExists(Type owner, string name, Type expectedType) =>
            Assert.Equal(expectedType, owner.GetField(name, AnyInstance)?.FieldType);

        /// <summary>The core expects blocks ordered by x, then z, then y.</summary>
        [Fact]
        public void ChunkLayoutMatchesTheCore()
        {
            var terrain = new TerrainAdapter();
            int size = terrain.ChunkSize;

            Assert.Equal((uint)(3 + 4 * size + 5 * size * size), Chunk.getTerrainArrayIdx(3, 5, 4));
            Assert.Equal(Chunk.TERRAIN_ARRAY_SIZE, size * size * terrain.Height);
        }

        [Theory]
        [InlineData(0, 0)]
        [InlineData(31, 0)]
        [InlineData(32, 1)]
        [InlineData(-1, -1)]
        [InlineData(-32, -1)]
        [InlineData(-33, -2)]
        public void ChunkCoordinatesRoundDown(int world, int expectedChunk)
        {
            ChunkManager.getChunkCoordsFromWorldCoords(world, world, out int chunkX, out int chunkZ);

            Assert.Equal((expectedChunk, expectedChunk), (chunkX, chunkZ));
        }

        [Fact]
        public void MiningAreaExcludesItsUpperCorner() => Assert.Equal(7, new AABB3D(0, 3, 0, 1, 4, 1).y1);

        [Fact]
        public void BuildingBlocksStartAfterTerrainBlocks()
        {
            var terrain = new TerrainAdapter();

            Assert.False(terrain.IsBuilding(GameRoot.MAX_TERRAIN_COUNT));
            Assert.True(terrain.IsBuilding(GameRoot.MAX_TERRAIN_COUNT + 1));
        }

        /// <summary>The game only finds RPCs if class and method have the attribute and at most four parameters.</summary>
        [Fact]
        public void GameAcceptsTheRpcs()
        {
            var cache = new RPCMethodCache();

            cache.ProcessAssembly(typeof(TerrainDeleter).Assembly, typeof(TerrainDeleter).Assembly.GetTypes());

            Assert.Equal(
                new[] { "DeleteAreaLiquidsRpc", "DeleteBlocksRpc", "DeleteDecorRpc", "DeleteLiquidsRpc" },
                cache.GetRPCMethodToIdDict().Keys.Select(method => method.Name).OrderBy(name => name, StringComparer.Ordinal));
        }

        /// <summary>Saved settings are found by these names.</summary>
        [Fact]
        public void SettingNamesAreUnchanged()
        {
            Assert.Equal("PitSettings", typeof(PitSettings).Name);
            Assert.Equal(
                new[] { "allowDelete", "deleteLiquids", "digToSurface", "extraDepth", "heightAboveOre", "liquidWalls", "margin", "maxAreaChunks", "reservoirExtraDepth", "veinExtraDepth" },
                typeof(PitSettings).GetFields().Select(field => field.Name).OrderBy(name => name, StringComparer.Ordinal));
        }

        [Fact]
        public void NumberSettingsHaveARange() =>
            Assert.All(
                typeof(PitSettings).GetFields().Where(field => field.FieldType == typeof(ModSetting<int>)),
                field => Assert.NotNull(field.GetCustomAttribute<ModSettingRangeAttribute>()));
    }
}
