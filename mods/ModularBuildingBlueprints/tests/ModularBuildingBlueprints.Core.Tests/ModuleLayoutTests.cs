using System.Linq;

using ModularBuildingBlueprints.Core.Modules;

using Xunit;

namespace ModularBuildingBlueprints.Core.Tests;

public class ModuleLayoutTests
{
    private const ulong Base = 100, Tower = 200, Intake = 300;

    private readonly FakeCatalog _catalog = new() { Fitting = { (Base, 0, Tower), (Base, 1, Intake), (Tower, 0, Intake) } };

    private static ModuleLayout Furnace => Layout(new(Base, 0, 0), new(Tower, 1, 0), new(Intake, 1, 1), new(Intake, 2, 0));

    [Fact]
    public void SurvivesStoring() =>
        Assert.Equal(Furnace.Modules, ModuleLayout.FromBytes(Furnace.ToBytes()).Modules);

    /// <summary>Blueprints of the players contain these bytes.</summary>
    [Fact]
    public void StoredFormatIsUnchanged() => Assert.Equal(
        "01-02-00-64-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-C8-00-00-00-00-00-00-00-01-00-00-00-05-00-00-00",
        System.BitConverter.ToString(Layout(new(Base, 0, 0), new(Tower, 1, 5)).ToBytes()));

    [Fact]
    public void DamagedDataIsIgnored()
    {
        byte[] data = Furnace.ToBytes();

        Assert.Null(ModuleLayout.FromBytes(null));
        Assert.All(Enumerable.Range(0, data.Length), length => Assert.Null(ModuleLayout.FromBytes(data.Take(length).ToArray())));
        Assert.Null(ModuleLayout.FromBytes(data.Append((byte)0).ToArray()));
        data[0]++;
        Assert.Null(ModuleLayout.FromBytes(data));
    }

    [Fact]
    public void OnlyTheBaseHasNoModules()
    {
        Assert.False(Layout(new Module(Base, 0, 0)).HasModules);
        Assert.True(Furnace.HasModules);
    }

    [Fact]
    public void FittingLayoutIsOk() => Assert.Equal(LayoutCheck.Ok, Furnace.CheckFor(Base, _catalog));

    [Fact]
    public void ReportsMissingResearch()
    {
        _catalog.Locked.Add(Intake);

        Assert.Equal(LayoutCheck.NotUnlocked, Furnace.CheckFor(Base, _catalog));
    }

    [Fact]
    public void RejectsLayoutsThatDoNotFit() => Assert.All(
        new[]
        {
            Layout(),
            Layout(new(Tower, 0, 0), new(Intake, 1, 0)), // Other base.
            Layout(new(Base, 0, 0), new(Tower, 1, 1)), // Wrong attachment point.
            Layout(new(Base, 0, 0), new(Tower, 0, 0)), // No parent.
            Layout(new(Base, 0, 0), new(Tower, 2, 0)), // Attached to itself.
            Layout(new(Base, 0, 0), new(Intake, 3, 0), new(Tower, 1, 0)), // Parent comes later.
            Layout(new(Base, 0, 0), new(Tower, uint.MaxValue, 0)),
            Layout(new(Base, 0, 0), new(Tower, 1, 0), new(Tower, 1, 0)), // Same place twice.
        },
        layout => Assert.Equal(LayoutCheck.DoesNotFit, layout.CheckFor(Base, _catalog)));

    private static ModuleLayout Layout(params Module[] modules) => new(modules);
}
