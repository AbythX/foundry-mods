using System.IO;

using Xunit;

namespace FoundryMods.Shared.Tests;

/// <summary>Checks that templates of the game that a mod finds by name still exist.</summary>
internal static class TemplateChecks
{
    public static void AssertExists(string type, string identifier) =>
        Assert.True(File.Exists(
            Path.Combine(GameAssemblies.Folder, "..", "StreamingAssets", "Templates", type, identifier + ".yaml")));
}
