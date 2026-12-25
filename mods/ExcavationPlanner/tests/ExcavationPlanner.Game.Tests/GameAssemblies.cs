using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;

namespace ExcavationPlanner.Game.Tests
{
    internal static class GameAssemblies
    {
        /// <summary>Loads game assemblies from the installed game instead of copying them.</summary>
        [ModuleInitializer]
        internal static void Resolve()
        {
            string folder = typeof(GameAssemblies).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
                .Single(attribute => attribute.Key == "ManagedDir").Value;
            AssemblyLoadContext.Default.Resolving += (context, name) =>
            {
                string path = Path.Combine(folder, name.Name + ".dll");
                return File.Exists(path) ? context.LoadFromAssemblyPath(path) : null;
            };
        }
    }
}
