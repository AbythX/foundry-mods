using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

using HarmonyLib;

using Xunit;

namespace BlueprintModularBases.Game.Tests;

/// <summary>
/// Checks what the compiler cannot: things the mod finds by name, and assumptions about the game's data.
/// Runs without Unity, so native calls do not work here.
/// </summary>
public class GameContractTests
{
    /// <summary>Harmony finds the method by its name, and passes the parameter to the patch by its name.</summary>
    [Fact]
    public void PatchedMethodFitsThePatch()
    {
        HarmonyMethod target = typeof(SelectModularBasesPatch).GetCustomAttribute<HarmonyPatch>().info;

        MethodInfo method = Assert.Single(
            target.declaringType.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public
                | BindingFlags.NonPublic | BindingFlags.DeclaredOnly),
            candidate => candidate.Name == target.methodName);

        Assert.Equal(typeof(bool), method.ReturnType);
        ParameterInfo parameter = Assert.Single(method.GetParameters());
        Assert.Equal(("entityId", typeof(ulong)), (parameter.Name, parameter.ParameterType));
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
}
