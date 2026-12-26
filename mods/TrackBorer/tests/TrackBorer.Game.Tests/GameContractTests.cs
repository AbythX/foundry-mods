using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;

using C3.ModKit;

using TrackBorer.Game.Laying;
using TrackBorer.Game.World;

using Xunit;

namespace TrackBorer.Game.Tests;

/// <summary>Checks what the compiler cannot: things the mod finds by name. Runs without Unity.</summary>
public class GameContractTests
{
    private static readonly Assembly Mod = typeof(TrackSite).Assembly;

    public static IEnumerable<object[]> PatchClasses() => PatchChecks.FindPatchClasses(Mod);

    [Fact]
    public void AllPatchesAreFound() => Assert.Single(PatchClasses());

    [Theory]
    [MemberData(nameof(PatchClasses))]
    public void PatchFitsTheGame(string patchClass) => PatchChecks.AssertFitsTheGame(Mod, patchClass);

    [Theory]
    [InlineData(TerrainLoader.SingletonField, typeof(ChunkManager), true)]
    [InlineData(TerrainLoader.PushedChunksField, typeof(HashSet<ulong>), false)]
    public void PrivateFieldExists(string name, Type expected, bool isStatic) => Assert.Equal(expected, typeof(ChunkManager)
        .GetField(name, BindingFlags.NonPublic | (isStatic ? BindingFlags.Static : BindingFlags.Instance))?.FieldType);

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
        FieldInfo speed = Assert.Single(typeof(BorerSettings).GetFields());

        Assert.Equal("BorerSettings", nameof(BorerSettings));
        Assert.Equal("speed", speed.GetCustomAttribute<ModSettingIdentifierAttribute>().identifier);
        Assert.False(string.IsNullOrEmpty(speed.GetCustomAttribute<ModSettingTitleAttribute>()?.title));
        Assert.False(string.IsNullOrEmpty(speed.GetCustomAttribute<ModSettingDescriptionAttribute>()?.description));
        Assert.NotNull(speed.GetCustomAttribute<ModSettingRangeAttribute>());
    }

    [Fact]
    public void IdentifiersAreUnchanged()
    {
        Assert.Equal("abythx_TrackBorer", ModIdentifier.Read());
        Assert.Equal("AbythXTrackBorerRpcs", nameof(AbythXTrackBorerRpcs));
    }
}
