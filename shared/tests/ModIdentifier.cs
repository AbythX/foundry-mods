using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;

namespace FoundryMods.Shared.Tests;

internal static class ModIdentifier
{
    /// <summary>The identifier in <c>modInfo.json</c> of the tested mod.</summary>
    public static string Read()
    {
        string folder = typeof(ModIdentifier).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(attribute => attribute.Key == "ModDir").Value;
        using var modInfo = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "modInfo.json")));
        return modInfo.RootElement.GetProperty("identifier").GetString();
    }
}
