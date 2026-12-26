using System.Linq;
using System.Reflection;

using UnityEngine;

using Xunit;

namespace FoundryMods.Shared.Tests;

/// <summary>
/// Unity calls some methods by their name. If one of them has parameters, it logs an error as soon as the component is created,
/// and the game sends that to its developers together with the savegame.
/// </summary>
internal static class UnityMessageChecks
{
    private static readonly string[] WithoutParameters =
    [
        "Awake", "Start", "Update", "LateUpdate", "FixedUpdate", "OnEnable", "OnDisable", "OnDestroy", "OnGUI", "Reset",
        "OnBecameVisible", "OnBecameInvisible", "OnTransformChildrenChanged", "OnTransformParentChanged", "OnApplicationQuit",
    ];

    public static void AssertNamesAreFree(Assembly mod) => Assert.Empty(mod.GetTypes()
        .Where(type => typeof(MonoBehaviour).IsAssignableFrom(type))
        .SelectMany(type => type.GetMethods(
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
        .Where(method => WithoutParameters.Contains(method.Name) && method.GetParameters().Length > 0)
        .Select(method => method.DeclaringType.Name + "." + method.Name));
}
