using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

using ModularBuildingBlueprints.Game.Patches;
using ModularBuildingBlueprints.Game.World;

using HarmonyLib;

using Xunit;

namespace ModularBuildingBlueprints.Game.Tests;

/// <summary>
/// Checks what the compiler cannot: things the mod finds by name, and assumptions about the game's data.
/// Runs without Unity. Only native functions that do not need a loaded world work here.
/// </summary>
public class GameContractTests
{
    private const BindingFlags AnyMethod = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public
        | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    public static IEnumerable<object[]> PatchClasses() =>
        typeof(SelectModularBasesPatch).Assembly.GetTypes()
            .Where(type => type.GetCustomAttributes<HarmonyPatch>().Any())
            .Select(type => new object[] { type.Name });

    [Fact]
    public void AllPatchesAreFound() => Assert.Equal(6, PatchClasses().Count());

    /// <summary>Harmony finds the method by its name, and passes parameters and private fields by their names.</summary>
    [Theory]
    [MemberData(nameof(PatchClasses))]
    public void PatchFitsTheGame(string patchClass)
    {
        Type patch = typeof(SelectModularBasesPatch).Assembly.GetTypes().Single(type => type.Name == patchClass);
        HarmonyMethod target = patch.GetCustomAttribute<HarmonyPatch>().info;
        MethodInfo method = Assert.Single(
            target.declaringType.GetMethods(AnyMethod), candidate => candidate.Name == target.methodName
                && (target.argumentTypes == null
                    || target.argumentTypes.SequenceEqual(candidate.GetParameters().Select(parameter => parameter.ParameterType))));

        foreach (ParameterInfo parameter in patch.GetMethods(AnyMethod)
            .Where(candidate => candidate.Name is "Prefix" or "Postfix" or "Finalizer").SelectMany(candidate => candidate.GetParameters()))
        {
            Type type = parameter.ParameterType.IsByRef ? parameter.ParameterType.GetElementType() : parameter.ParameterType;
            Type expected = parameter.Name switch
            {
                "__state" => type,
                "__instance" => target.declaringType,
                "__result" => method.ReturnType,
                string name when name.StartsWith("___", StringComparison.Ordinal) =>
                    target.declaringType.GetField(name[3..], BindingFlags.Instance | BindingFlags.NonPublic)?.FieldType,
                string name => method.GetParameters().SingleOrDefault(candidate => candidate.Name == name)?.ParameterType,
            };
            Assert.Equal(expected, type);
        }
    }

    /// <summary>The description promises all modular buildings, but the game can exclude single ones.</summary>
    [Fact]
    public void AllModularBasesCanBeCopied()
    {
        string folder = Path.Combine(GameAssemblies.Folder, "..", "StreamingAssets", "Templates", "BuildableObjectTemplate");
        List<string[]> bases = Directory.GetFiles(folder, "*.yaml")
            .Select(file => File.ReadAllLines(file).Select(line => line.Trim()).ToArray())
            .Where(lines => lines.Contains("isModularBuilding: True") && lines.Contains("modularBuildingType: Base"))
            .ToList();

        Assert.NotEmpty(bases);
        Assert.All(bases, lines => Assert.Contains("canBeCopiedByBlueprintController: True", lines));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(500_000)]
    public void CompressionOfTheGameWorks(int size)
    {
        byte[] data = Enumerable.Range(0, size).Select(index => (byte)(index * index % 251)).ToArray();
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
