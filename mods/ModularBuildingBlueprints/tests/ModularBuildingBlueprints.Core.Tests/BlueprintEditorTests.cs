using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using ModularBuildingBlueprints.Core.Blueprints;

using Xunit;

namespace ModularBuildingBlueprints.Core.Tests;

public class BlueprintEditorTests
{
    private const string Label = "own.data";

    private static readonly FakeCompression Compression = new();

    private readonly TestBlueprint _blueprint = new()
    {
        Buildings =
        {
            (11, new() { ("recipe", new byte[] { 1, 2 }), ("color", new byte[] { 3 }) }),
            (12, new()),
            (13, new() { ("color", new byte[0]) }),
        },
    };

    [Fact]
    public void AddsDataToTheRightBuildingsAndKeepsTheRest()
    {
        TestBlueprint result = Edit(new() { [12] = new byte[] { 4, 5, 6 }, [13] = new byte[] { 7 } });

        Assert.Equal(
            new[] { "11 recipe=01-02 color=03", "12 own.data=04-05-06", "13 color= own.data=07" },
            result.Buildings.Select(Describe));
        Assert.Equal(_blueprint.Rest, result.Rest);
    }

    [Fact]
    public void WorksWithoutExistingLabels()
    {
        _blueprint.Buildings.RemoveAll(building => building.Data.Count > 0);

        Assert.Equal("12 own.data=01", Describe(Edit(new() { [12] = new byte[] { 1 } }).Buildings.Single()));
    }

    [Fact]
    public void RejectsUnknownBuildings() =>
        Assert.Throws<InvalidDataException>(() => Edit(new() { [99] = new byte[] { 1 } }));

    [Theory]
    [InlineData(3)]
    [InlineData(5)]
    public void RejectsOtherVersions(ushort version) =>
        Assert.Throws<InvalidDataException>(() => Edit(_blueprint.Write(Compression, version), new() { [12] = new byte[1] }));

    /// <summary>The game crashes or reports an error to its developers if it gets a damaged blueprint.</summary>
    [Fact]
    public void RejectsEveryTruncatedBlueprint()
    {
        byte[] complete = _blueprint.Write(Compression);

        // The labels at the end are copied unread, so only check up to there.
        int labelsSize = 4 + (12 + "recipe".Length) + (12 + "color".Length);
        for (int length = 0; length < complete.Length - labelsSize + 4; length++)
        {
            Assert.Throws<InvalidDataException>(() => Edit(complete.Take(length).ToArray(), new() { [12] = new byte[1] }));
        }
    }

    private static string Describe((ulong EntityId, List<(string Label, byte[] Data)> Data) building) =>
        building.EntityId + string.Concat(building.Data.Select(data => " " + data.Label + "=" + BitConverter.ToString(data.Data)));

    private static TestBlueprint Edit(byte[] blueprint, Dictionary<ulong, byte[]> data) => TestBlueprint.Read(
        new BlueprintEditor(Compression).AddData(blueprint, TestBlueprint.Hash(Label), Label, data), Compression);

    private TestBlueprint Edit(Dictionary<ulong, byte[]> data) => Edit(_blueprint.Write(Compression), data);
}
