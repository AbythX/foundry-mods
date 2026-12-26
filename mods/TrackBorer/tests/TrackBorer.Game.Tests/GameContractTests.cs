using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;

using C3.ModKit;

using TrackBorer.Game.Laying;
using TrackBorer.Game.Ui;
using TrackBorer.Game.World;

using UnityEngine;

using Xunit;

namespace TrackBorer.Game.Tests;

/// <summary>Checks what the compiler cannot: things the mod finds by name. Runs without Unity.</summary>
public class GameContractTests
{
    private static readonly Assembly Mod = typeof(TrackSite).Assembly;

    public static IEnumerable<object[]> PatchClasses() => PatchChecks.FindPatchClasses(Mod);

    [Fact]
    public void AllPatchesAreFound() => Assert.Equal(6, PatchClasses().Count());

    [Theory]
    [MemberData(nameof(PatchClasses))]
    public void PatchFitsTheGame(string patchClass) => PatchChecks.AssertFitsTheGame(Mod, patchClass);

    [Theory]
    [InlineData(TerrainLoader.SingletonField, typeof(ChunkManager), true)]
    [InlineData(TerrainLoader.PushedChunksField, typeof(HashSet<ulong>), false)]
    public void PrivateFieldExists(string name, Type expected, bool isStatic) => Assert.Equal(expected, typeof(ChunkManager)
        .GetField(name, BindingFlags.NonPublic | (isStatic ? BindingFlags.Static : BindingFlags.Instance))?.FieldType);

    [Fact]
    public void NoMethodHasANameOfUnityByAccident() => UnityMessageChecks.AssertNamesAreFree(Mod);

    [Fact]
    public void IconListExists() => Assert.Equal(typeof(Dictionary<int, Dictionary<ulong, Sprite>>), typeof(ResourceDB)
        .GetField(BorerIcon.IconsField, BindingFlags.NonPublic | BindingFlags.Static)?.FieldType);

    [Theory]
    [InlineData("TrainVehicleTemplate", BorerEngine.OriginalVehicle)]
    [InlineData("ItemTemplate", BorerEngine.OriginalItem)]
    [InlineData("ItemTemplate", BorerEngine.DrillShip)]
    [InlineData("ItemTemplate", BorerEngine.SteelBeams)]
    [InlineData("ItemTemplate", BorerEngine.Components)]
    [InlineData("ItemTemplate", LayingPage.Rubble)]
    [InlineData("CraftingRecipe", BorerEngine.OriginalRecipe)]
    [InlineData("ResearchTemplate", BorerContent.ParentResearch)]
    [InlineData("InfoDatabaseTemplate", BorerContent.IconPage)]
    [InlineData("InfoDatabaseCategoryTemplate", HelpPage.Category)]
    public void TemplateExists(string type, string identifier) => TemplateChecks.AssertExists(type, identifier);

    /// <summary>The game writes the jobs into the savegame, but only the mod reads them.</summary>
    [Fact]
    public void ASavegameBringsTheJobsBack()
    {
        const string jobs = "1|7;1.5;2;3;1";
        BorerSettings.SetJobs(jobs);
        SaveFileReader savegame = CreateSavegame(new() { [BorerSettings.Jobs.id] = BorerSettings.Jobs.save() });
        BorerSettings.SetJobs("jobs of another world");

        BorerSettings.LoadJobs(savegame);
        Assert.Equal(jobs, BorerSettings.Jobs.value);

        BorerSettings.LoadJobs(null);
        Assert.Equal("", BorerSettings.Jobs.value);

        BorerSettings.SetJobs("jobs of another world");
        BorerSettings.LoadJobs(CreateSavegame([]));
        Assert.Equal("", BorerSettings.Jobs.value);
    }

    /// <summary>The game only finds RPCs if class and method have the attribute and at most four parameters.</summary>
    [Fact]
    public void GameAcceptsTheRpc()
    {
        var cache = new RPCMethodCache();

        cache.ProcessAssembly(Mod, Mod.GetTypes());

        Assert.Equal("LayTrackRpc", Assert.Single(cache.GetRPCMethodToIdDict().Keys).Name);
    }

    /// <summary>Laying several pieces replaces a piece with its next one, so the result must not overwrite it too early.</summary>
    [Fact]
    public void APieceCanBeReplacedWithItsNextOne()
    {
        // Templates need Unity to be created in the normal way.
        var straight = (TrainTrackTemplate)RuntimeHelpers.GetUninitializedObject(typeof(TrainTrackTemplate));
        straight.orientationVariants = new TrainTrackTemplate.OrientationVariant[1];
        straight.orientationVariants[0].connectionPoint01.automaticTemplateSet =
            (TrainTrackAutomaticTemplateSet)RuntimeHelpers.GetUninitializedObject(typeof(TrainTrackAutomaticTemplateSet));
        straight.orientationVariants[0].connectionPoint01.automaticTemplateSetData.trackPathStepData = new()
        {
            ['S'] = new() { trackTemplate = straight, anchoredPos = new v3i(4, 0, 0), isConnectedFront = false },
        };
        var piece = new TrackPiece(straight, new v3i(100, 50, 7), 0, leavesAtFront: true);

        Assert.True(piece.TryGetNext(out piece));
        Assert.True(piece.TryGetNext(out piece));

        Assert.Equal((108, 50, 7, true), (piece.Anchor.x, piece.Anchor.y, piece.Anchor.z, piece.LeavesAtFront));
    }

    /// <summary>Saved settings are found by the class name and these identifiers.</summary>
    [Fact]
    public void SettingsAreUnchangedAndComplete()
    {
        FieldInfo[] settings = typeof(BorerSettings).GetFields();

        Assert.Equal("BorerSettings", nameof(BorerSettings));
        Assert.Equal(["speed", "distance", "jobs"],
            settings.Select(setting => setting.GetCustomAttribute<ModSettingIdentifierAttribute>().identifier));
        Assert.All(settings, setting =>
        {
            Assert.False(string.IsNullOrEmpty(setting.GetCustomAttribute<ModSettingTitleAttribute>()?.title));
            Assert.False(string.IsNullOrEmpty(setting.GetCustomAttribute<ModSettingDescriptionAttribute>()?.description));
        });
        Assert.All(settings.SkipLast(1), setting => Assert.NotNull(setting.GetCustomAttribute<ModSettingRangeAttribute>()));

        // Otherwise the game would show the jobs to the player, or not write them into savegames.
        Assert.NotNull(settings[2].GetCustomAttribute<ModSettingHiddenAttribute>());
        Assert.NotNull(settings[2].GetCustomAttribute<ModSettingSaveLockedAttribute>());
    }

    [Fact]
    public void IdentifiersAreUnchanged()
    {
        Assert.Equal("abythx_TrackBorer", ModIdentifier.Read());
        Assert.Equal("AbythXTrackBorerRpcs", nameof(AbythXTrackBorerRpcs));
        Assert.Equal("abythx_track_borer", BorerEngine.Identifier);
        Assert.Equal("abythx_trackborer_help", BorerContent.HelpIdentifier);
    }

    /// <summary>A file with only the entry for mods. Its content comes from the method that the game uses.</summary>
    private static SaveFileReader CreateSavegame(Dictionary<ulong, string> settings)
    {
        using var data = new MemoryStream();
        typeof(ModDataSerialization).GetMethod("serializeModData", BindingFlags.NonPublic | BindingFlags.Static)
            .Invoke(null, [new List<Mod>(), settings, data]);
        var file = new MemoryStream();
        var writer = new BinaryWriter(file);
        writer.Write("FOUNDRY"u8);
        writer.Write(new byte[1 + (4 * 4) + 1 + (2 * 4) + 31]); // Versions, autosave, native data and reserved bytes.
        writer.Write(1); // Number of entries.
        writer.Write(5);
        writer.Write((int)file.Position + 8);
        writer.Write((int)data.Length);
        writer.Write(data.ToArray());
        file.Position = 0;
        Assert.True(SaveFileReader.TryLoadSaveFileFromStream("test", new BinaryReader(file), out SaveFileReader reader));
        return reader;
    }
}
