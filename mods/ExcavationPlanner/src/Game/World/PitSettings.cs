using C3.ModKit;

using ExcavationPlanner.Core.Areas;
using ExcavationPlanner.Core.Deposits;

namespace ExcavationPlanner.Game.World;

/// <summary>
/// Last used pit settings. Changed in the popup and stored per player by the game.
/// The game stores them by class name and identifier, so changing either one resets them.
/// </summary>
[ModSettingGroup]
[ModSettingTitle("Pit defaults")]
public static class PitSettings
{
    [ModSettingTitle("Blocks around the deposit")]
    [ModSettingRange(0, PitOptions.MaxMargin)]
    [ModSettingIdentifier("margin")]
    public static ModSetting<int> Margin = 5;

    [ModSettingTitle("Ore patches: extra depth below the patch")]
    [ModSettingRange(PitOptions.MinExtraDepth, PitOptions.MaxExtraDepth)]
    [ModSettingIdentifier("extraDepth")]
    public static ModSetting<int> ExtraDepth = 0;

    [ModSettingTitle("Reservoirs: extra depth below the reservoir's top")]
    [ModSettingRange(PitOptions.MinExtraDepth, PitOptions.MaxExtraDepth)]
    [ModSettingIdentifier("reservoirExtraDepth")]
    public static ModSetting<int> ReservoirExtraDepth = 0;

    [ModSettingTitle("Ore veins: extra depth (0 is the bottom of the world)")]
    [ModSettingRange(PitOptions.MinVeinExtraDepth, PitOptions.MaxVeinExtraDepth)]
    [ModSettingIdentifier("veinExtraDepth")]
    public static ModSetting<int> VeinExtraDepth = 0;

    [ModSettingTitle("Dig up to the surface")]
    [ModSettingIdentifier("digToSurface")]
    public static ModSetting<bool> DigToSurface = true;

    [ModSettingTitle("Dig up to this height, as shown by the compass (if not up to the surface, 0 starts at your height)")]
    [ModSettingRange(0, Chunk.CHUNKSIZE_Y - 1)]
    [ModSettingIdentifier("topHeight")]
    public static ModSetting<int> TopHeight = 0;

    [ModSettingTitle("Select area: maximum number of chunks (32 x 32 chunks are 1024, each marked chunk needs 256 KB)")]
    [ModSettingRange(ChunkSelection.LowestLimit, ChunkSelection.HighestLimit)]
    [ModSettingIdentifier("maxAreaChunks")]
    public static ModSetting<int> MaxAreaChunks = ChunkSelection.DefaultLimit;

    [ModSettingTitle("Allow deleting (shows the Delete button and its options, gives no items)")]
    [ModSettingIdentifier("allowDelete")]
    public static ModSetting<bool> AllowDelete = false;

    [ModSettingTitle("Delete also removes liquids")]
    [ModSettingIdentifier("deleteLiquids")]
    public static ModSetting<bool> DeleteLiquids = false;

    [ModSettingTitle("Keep liquids out with walls (if liquids are removed)")]
    [ModSettingIdentifier("liquidWalls")]
    public static ModSetting<bool> LiquidWalls = false;
}
