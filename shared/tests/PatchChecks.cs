using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

using HarmonyLib;

using Xunit;

namespace FoundryMods.Shared.Tests;

/// <summary>Checks that the Harmony patches of a mod still fit the installed game.</summary>
internal static class PatchChecks
{
    private const BindingFlags AnyMethod = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public
        | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    /// <summary>The names of all patch classes, as data for a theory.</summary>
    public static IEnumerable<object[]> FindPatchClasses(Assembly mod) =>
        mod.GetTypes()
            .Where(type => type.GetCustomAttributes<HarmonyPatch>().Any())
            .Select(type => new object[] { type.Name });

    /// <summary>Harmony finds the method by its name, and passes parameters and private fields by their names.</summary>
    public static void AssertFitsTheGame(Assembly mod, string patchClass)
    {
        Type patch = mod.GetTypes().Single(type => type.Name == patchClass);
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
}
