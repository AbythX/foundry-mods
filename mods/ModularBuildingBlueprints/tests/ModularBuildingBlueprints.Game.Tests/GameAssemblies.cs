using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Loader;

namespace ModularBuildingBlueprints.Game.Tests;

internal static class GameAssemblies
{
    /// <summary>The folder with the assemblies of the installed game.</summary>
    public static string Folder { get; } = typeof(GameAssemblies).Assembly
        .GetCustomAttributes<AssemblyMetadataAttribute>()
        .Single(attribute => attribute.Key == "ManagedDir").Value;

    /// <summary>Loads game assemblies from the installed game instead of copying them.</summary>
    [ModuleInitializer]
    internal static void Resolve()
    {
        AssemblyLoadContext.Default.Resolving += (context, name) =>
        {
            string path = Path.Combine(Folder, name.Name + ".dll");
            return File.Exists(path) ? context.LoadFromAssemblyPath(path) : null;
        };
        AssemblyLoadContext.Default.ResolvingUnmanagedDll += (_, name) =>
        {
            string path = Path.Combine(Folder, "..", "Plugins", "x86_64", name + ".dll");
            return File.Exists(path) ? NativeLibrary.Load(path) : IntPtr.Zero;
        };
    }
}
