using C3.ModKit;
using ExcavationPlanner.Core;

namespace ExcavationPlanner.Game
{
    /// <summary>
    /// Last used pit settings. Changed in the popup and stored per player by the game.
    /// The game stores them by class and field name, so renaming either one resets them.
    /// </summary>
    [ModSettingGroup]
    [ModSettingTitle("Pit defaults")]
    public static class PitSettings
    {
        [ModSettingTitle("Blocks around the deposit")]
        [ModSettingRange(0, PitOptions.MaxMargin)]
        public static ModSetting<int> margin = 5;

        [ModSettingTitle("Ore patches: extra depth below the patch")]
        [ModSettingRange(PitOptions.MinExtraDepth, PitOptions.MaxExtraDepth)]
        public static ModSetting<int> extraDepth = 0;

        [ModSettingTitle("Reservoirs: extra depth below the reservoir's top")]
        [ModSettingRange(PitOptions.MinExtraDepth, PitOptions.MaxExtraDepth)]
        public static ModSetting<int> reservoirExtraDepth = 0;

        [ModSettingTitle("Ore veins: extra depth (0 is the bottom of the world)")]
        [ModSettingRange(PitOptions.MinVeinExtraDepth, PitOptions.MaxVeinExtraDepth)]
        public static ModSetting<int> veinExtraDepth = 0;

        [ModSettingTitle("Dig up to the surface")]
        public static ModSetting<bool> digToSurface = true;

        [ModSettingTitle("Height above the deposit (if not up to the surface)")]
        [ModSettingRange(0, PitOptions.MaxHeightAboveDeposit)]
        public static ModSetting<int> heightAboveOre = 5;

        [ModSettingTitle("Select area: maximum number of chunks (32 x 32 chunks are 1024, each marked chunk needs 256 KB)")]
        [ModSettingRange(ChunkSelection.LowestLimit, ChunkSelection.HighestLimit)]
        public static ModSetting<int> maxAreaChunks = ChunkSelection.DefaultLimit;

        [ModSettingTitle("Allow deleting (shows the Delete button and its options, gives no items)")]
        public static ModSetting<bool> allowDelete = false;

        [ModSettingTitle("Delete also removes liquids")]
        public static ModSetting<bool> deleteLiquids = false;

        [ModSettingTitle("Keep liquids out with walls (if liquids are removed)")]
        public static ModSetting<bool> liquidWalls = false;
    }

    /// <summary>Gives the core access to <see cref="PitSettings"/>.</summary>
    internal sealed class PitSettingsAdapter : IPitSettings
    {
        public int Margin
        {
            get => PitSettings.margin.value;
            set => PitSettings.margin.value = value;
        }

        public int OrePatchExtraDepth
        {
            get => PitSettings.extraDepth.value;
            set => PitSettings.extraDepth.value = value;
        }

        public int ReservoirExtraDepth
        {
            get => PitSettings.reservoirExtraDepth.value;
            set => PitSettings.reservoirExtraDepth.value = value;
        }

        public int OreVeinExtraDepth
        {
            get => PitSettings.veinExtraDepth.value;
            set => PitSettings.veinExtraDepth.value = value;
        }

        public bool DigToSurface
        {
            get => PitSettings.digToSurface.value;
            set => PitSettings.digToSurface.value = value;
        }

        public int HeightAboveDeposit
        {
            get => PitSettings.heightAboveOre.value;
            set => PitSettings.heightAboveOre.value = value;
        }

        public int MaxAreaChunks => PitSettings.maxAreaChunks.value;

        public bool AllowDelete => PitSettings.allowDelete.value;

        public bool DeleteLiquids
        {
            get => PitSettings.deleteLiquids.value;
            set => PitSettings.deleteLiquids.value = value;
        }

        public bool BuildLiquidWalls
        {
            get => PitSettings.liquidWalls.value;
            set => PitSettings.liquidWalls.value = value;
        }
    }
}
