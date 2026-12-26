using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

using ModularBuildingBlueprints.Game.Patches;
using ModularBuildingBlueprints.Game.World;

using Xunit;

namespace ModularBuildingBlueprints.Game.Tests;

/// <summary>
/// Checks what the compiler cannot: things the mod finds by name, and assumptions about the game's data.
/// Runs without Unity. Only native functions that do not need a loaded world work here.
/// </summary>
public class GameContractTests
{
    public static IEnumerable<object[]> PatchClasses() => PatchChecks.FindPatchClasses(typeof(SelectModularBasesPatch).Assembly);

    [Fact]
    public void AllPatchesAreFound() => Assert.Equal(7, PatchClasses().Count());

    [Theory]
    [MemberData(nameof(PatchClasses))]
    public void PatchFitsTheGame(string patchClass) =>
        PatchChecks.AssertFitsTheGame(typeof(SelectModularBasesPatch).Assembly, patchClass);

    /// <summary>Savegames and blueprints contain these. The author in front keeps them apart from other mods.</summary>
    [Fact]
    public void IdentifiersAreUnchanged()
    {
        Assert.Equal("abythx_ModularBuildingBlueprints", ModIdentifier.Read());
        Assert.Equal("abythx_modularbuildingblueprints.layout", BlueprintLayouts.Label);
        Assert.Equal("abythx_modularbuildingblueprints_help", ContentPatch.HelpPageIdentifier);
    }

    [Fact]
    public void HelpCategoryExists() => TemplateChecks.AssertExists("InfoDatabaseCategoryTemplate", HelpPage.Category);

    /// <summary>The description promises all modular buildings, but the game can exclude single ones.</summary>
    [Fact]
    public void AllModularBasesCanBeCopied()
    {
        string folder = Path.Combine(GameAssemblies.Folder, "..", "StreamingAssets", "Templates", "BuildableObjectTemplate");
        List<string[]> bases = [.. Directory.GetFiles(folder, "*.yaml")
            .Select(file => File.ReadAllLines(file).Select(line => line.Trim()).ToArray())
            .Where(lines => lines.Contains("isModularBuilding: True") && lines.Contains("modularBuildingType: Base"))];

        Assert.NotEmpty(bases);
        Assert.All(bases, lines => Assert.Contains("canBeCopiedByBlueprintController: True", lines));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(500_000)]
    public void CompressionOfTheGameWorks(int size)
    {
        byte[] data = [.. Enumerable.Range(0, size).Select(index => (byte)(index * index % 251))];
        var compression = new GameCompression();

        byte[] compressed = compression.Compress(data);

        Assert.Equal(data, compression.Decompress(compressed, size));
        Assert.Throws<InvalidDataException>(() => compression.Decompress(compressed, size + 1));
    }

    /// <summary>The native code stores the label with its own hash, and rejects names over 64 bytes.</summary>
    [Fact]
    public void NativeCodeUsesTheSameLabelId()
    {
        byte[] name = Encoding.UTF8.GetBytes(BlueprintLayouts.Label);

        Assert.InRange(name.Length, 1, 64);
        Assert.Equal(
            BlueprintSystem.blueprintSystem_getLabelId(name, (uint)name.Length),
            GameRoot.generateStringHash64(BlueprintLayouts.Label));
    }
}
