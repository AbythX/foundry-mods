using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

using C3.ModKit;

using ExcavationPlanner.Game.Deletion;
using ExcavationPlanner.Game.Ui;
using ExcavationPlanner.Game.World;

using Xunit;

namespace ExcavationPlanner.Game.Tests;

/// <summary>
/// Checks what the compiler cannot: things the mod finds by name, and assumptions about the game's data.
/// Runs without Unity, so native calls do not work here.
/// </summary>
public class GameContractTests
{
    private const BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static IEnumerable<object[]> PatchClasses() => PatchChecks.FindPatchClasses(typeof(DepositReader).Assembly);

    [Fact]
    public void NoMethodHasANameOfUnityByAccident() => UnityMessageChecks.AssertNamesAreFree(typeof(DepositReader).Assembly);

    [Fact]
    public void AllPatchesAreFound() => Assert.Equal(4, PatchClasses().Count());

    [Theory]
    [MemberData(nameof(PatchClasses))]
    public void PatchFitsTheGame(string patchClass) =>
        PatchChecks.AssertFitsTheGame(typeof(DepositReader).Assembly, patchClass);

    [Theory]
    [InlineData(typeof(FastMapMarkers.MarkerEntry), "_bufferIndex", typeof(int))]
    [InlineData(typeof(MapMarkerSystem), "scannablesByMarkerBufferIndex", typeof(Dictionary<int, Scannable>))]
    [InlineData(typeof(MapMarkerSystem), "registeredTypes",
        typeof(Dictionary<string, MapMarkerSystem.MarkerTypeRegistration>))]
    public void PrivateFieldExists(Type owner, string name, Type expectedType) =>
        Assert.Equal(expectedType, owner.GetField(name, AnyInstance)?.FieldType);

    /// <summary>The game stores the paths of everything that can be loaded by name in this file, in lower case.</summary>
    [Theory]
    [InlineData(UiBuilder.ButtonPrefab)]
    [InlineData(UiBuilder.CheckboxPrefab)]
    [InlineData(UiBuilder.HeaderBarPrefab)]
    [InlineData(UiBuilder.InputPrefab)]
    [InlineData(UiBuilder.TextPrefab)]
    public void UiPrefabExists(string path)
    {
        byte[] resources = File.ReadAllBytes(Path.Combine(GameAssemblies.Folder, "..", "globalgamemanagers"));

        // The length in front of the path makes sure that it is not only the start of a longer one.
        byte[] name = Encoding.ASCII.GetBytes(path.ToLowerInvariant());
        byte[] entry = [.. BitConverter.GetBytes(name.Length), .. name];
        Assert.True(resources.AsSpan().IndexOf(entry) >= 0);
    }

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

        cache.ProcessAssembly(typeof(AbythXDeletionRpcs).Assembly, typeof(AbythXDeletionRpcs).Assembly.GetTypes());

        Assert.Equal(
            ["DeleteAreaLiquidsRpc", "DeleteBlocksRpc", "DeleteDecorRpc", "DeleteLiquidsRpc"],
            cache.GetRPCMethodToIdDict().Keys.Select(method => method.Name).OrderBy(name => name, StringComparer.Ordinal));
    }

    /// <summary>Savegames contain these. The author in front keeps them apart from other mods.</summary>
    [Fact]
    public void IdentifiersAreUnchanged()
    {
        Assert.Equal("abythx_ExcavationPlanner", ModIdentifier.Read());
        Assert.Equal("abythx_excavation_planning", ExcavationResearch.Identifier);
        Assert.Equal("abythx_excavationplanner_help", ExcavationHelp.Identifier);
        Assert.Equal("AbythXDeletionRpcs", nameof(AbythXDeletionRpcs));
    }

    [Theory]
    [InlineData("InfoDatabaseCategoryTemplate", HelpPage.Category)]
    [InlineData("InfoDatabaseTemplate", ExcavationHelp.IconPage)]
    public void HelpTemplateExists(string type, string identifier) => TemplateChecks.AssertExists(type, identifier);

    /// <summary>Saved settings are found by the class name and these identifiers.</summary>
    [Fact]
    public void SettingNamesAreUnchanged()
    {
        Assert.Equal("PitSettings", nameof(PitSettings));
        Assert.Equal(
            ["allowDelete", "deleteLiquids", "digToSurface", "extraDepth", "liquidWalls", "margin", "maxAreaChunks", "reservoirExtraDepth", "topHeight", "veinExtraDepth"],
            typeof(PitSettings).GetFields()
                .Select(field => field.GetCustomAttribute<ModSettingIdentifierAttribute>().identifier).OrderBy(name => name, StringComparer.Ordinal));
    }

    /// <summary>The game shows the description as a tooltip.</summary>
    [Fact]
    public void SettingsAreExplained() =>
        Assert.All(typeof(PitSettings).GetFields(), field =>
        {
            Assert.False(string.IsNullOrEmpty(field.GetCustomAttribute<ModSettingTitleAttribute>()?.title));
            Assert.False(string.IsNullOrEmpty(field.GetCustomAttribute<ModSettingDescriptionAttribute>()?.description));
        });

    [Fact]
    public void NumberSettingsHaveARange() =>
        Assert.All(
            typeof(PitSettings).GetFields().Where(field => field.FieldType == typeof(ModSetting<int>)),
            field => Assert.NotNull(field.GetCustomAttribute<ModSettingRangeAttribute>()));
}
