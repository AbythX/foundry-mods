using C3.ModKit;

using ExcavationPlanner.Core.Areas;
using ExcavationPlanner.Core.Deposits;
using ExcavationPlanner.Core.Dialogs;

namespace ExcavationPlanner.Game.World;

/// <summary>
/// Settings of both panels. Most are also changed there, so that they remember the last values. Stored per player by the game.
/// The game stores them by class name and identifier, so changing either one resets them.
/// </summary>
[ModSettingGroup]
[ModSettingTitle("Excavation Planner")]
public static class PitSettings
{
    [ModSettingTitle("Blocks around the deposit")]
    [ModSettingDescription(HelpText.Margin)]
    [ModSettingRange(0, PitOptions.MaxMargin)]
    [ModSettingIdentifier("margin")]
    public static ModSetting<int> Margin = 5;

    [ModSettingTitle("Extra depth: ore patches")]
    [ModSettingDescription(HelpText.OrePatchDepth)]
    [ModSettingRange(PitOptions.MinExtraDepth, PitOptions.MaxExtraDepth)]
    [ModSettingIdentifier("extraDepth")]
    public static ModSetting<int> ExtraDepth = 0;

    [ModSettingTitle("Extra depth: reservoirs")]
    [ModSettingDescription(HelpText.ReservoirDepth)]
    [ModSettingRange(PitOptions.MinExtraDepth, PitOptions.MaxExtraDepth)]
    [ModSettingIdentifier("reservoirExtraDepth")]
    public static ModSetting<int> ReservoirExtraDepth = 0;

    [ModSettingTitle("Extra depth: ore veins")]
    [ModSettingDescription(HelpText.OreVeinDepth)]
    [ModSettingRange(PitOptions.MinVeinExtraDepth, PitOptions.MaxVeinExtraDepth)]
    [ModSettingIdentifier("veinExtraDepth")]
    public static ModSetting<int> VeinExtraDepth = 0;

    [ModSettingTitle("Dig up to the surface")]
    [ModSettingDescription("On digs away everything above the deposit. Off only digs up to the fixed height below.")]
    [ModSettingIdentifier("digToSurface")]
    public static ModSetting<bool> DigToSurface = true;

    [ModSettingTitle("Fixed height")]
    [ModSettingDescription(HelpText.TopHeight + " 0 starts at your own height.")]
    [ModSettingRange(0, Chunk.CHUNKSIZE_Y - 1)]
    [ModSettingIdentifier("topHeight")]
    public static ModSetting<int> TopHeight = 0;

    [ModSettingTitle("Select area: maximum number of chunks")]
    [ModSettingDescription(HelpText.MaxAreaChunks)]
    [ModSettingRange(ChunkSelection.LowestLimit, ChunkSelection.HighestLimit)]
    [ModSettingIdentifier("maxAreaChunks")]
    public static ModSetting<int> MaxAreaChunks = ChunkSelection.DefaultLimit;

    [ModSettingTitle("Allow deleting")]
    [ModSettingDescription(HelpText.AllowDelete)]
    [ModSettingIdentifier("allowDelete")]
    public static ModSetting<bool> AllowDelete = false;

    [ModSettingTitle("Delete also removes liquids")]
    [ModSettingDescription(HelpText.DeleteLiquids)]
    [ModSettingIdentifier("deleteLiquids")]
    public static ModSetting<bool> DeleteLiquids = false;

    [ModSettingTitle("Keep liquids out with walls")]
    [ModSettingDescription("Only if Delete also removes liquids. " + HelpText.LiquidWalls)]
    [ModSettingIdentifier("liquidWalls")]
    public static ModSetting<bool> LiquidWalls = false;
}
