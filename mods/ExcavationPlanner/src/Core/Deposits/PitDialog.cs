using System;
using System.Collections.Generic;
using System.Linq;

using ExcavationPlanner.Core.Shared;
using ExcavationPlanner.Core.Terrain;

namespace ExcavationPlanner.Core.Deposits;

/// <summary>State and behavior of the popup, without any UI. The view shows <see cref="Content"/>.</summary>
internal sealed class PitDialog
{
    public const string ResearchName = "Excavation Planning";

    /// <summary>What the view shows. The setting values are only valid if the controls are shown.</summary>
    public struct ViewContent
    {
        /// <summary>The name of the deposit.</summary>
        public string Title;

        /// <summary>Size and contents of the deposit, or null.</summary>
        public string Details;
        public string Summary;
        public bool ShowControls;
        public int Margin;
        public int ExtraDepth;
        public string TopLabel;
        public bool ShowHeight;

        /// <summary>World height of the highest layer to dig.</summary>
        public int TopY;

        /// <summary>Shows everything about deleting: the button and its checkboxes.</summary>
        public bool ShowDelete;
        public bool DeleteLiquids;

        /// <summary>Only shown if <see cref="DeleteLiquids"/> is set.</summary>
        public bool BuildLiquidWalls;
        public string DeleteLabel;
    }

    private readonly IGame _game;
    private readonly ISettings _settings;
    private readonly MarkMemory _memory;
    private readonly Deposit _deposit;
    private PitPlan _plan;

    /// <summary>True after the first click on "Delete". Everything except a second one resets it.</summary>
    private bool _isDeletePending;

    public ViewContent Content { get; private set; }

    public PitDialog(IGame game, ISettings settings, MarkMemory memory, Deposit deposit)
    {
        _game = game;
        _settings = settings;
        _memory = memory;
        _deposit = deposit;
        InitializeTop();
        Refresh();
    }

    private PitOptions Options => PitOptions.From(_settings, _deposit.Kind);

    public void ChangeMargin(int delta)
    {
        _settings.Margin = Math.Clamp(Options.Margin + delta, 0, PitOptions.MaxMargin);
        Refresh();
    }

    public void ChangeExtraDepth(int delta)
    {
        int depth = PitOptions.ClampExtraDepth(Options.ExtraDepth + delta, _deposit.Kind);
        switch (_deposit.Kind)
        {
            case DepositKind.Reservoir:
                _settings.ReservoirExtraDepth = depth;
                break;
            case DepositKind.OreVein:
                _settings.OreVeinExtraDepth = depth;
                break;
            default:
                _settings.OrePatchExtraDepth = depth;
                break;
        }

        Refresh();
    }

    public void ToggleDigToSurface()
    {
        _settings.DigToSurface = !_settings.DigToSurface;
        InitializeTop();
        Refresh();
    }

    public void SetTop(int y)
    {
        StoreTop(y);
        Refresh();
    }

    public void ChangeTop(int delta) => SetTop(Options.TopY + delta);

    public void SetTopToPlayer() => SetTop(_game.PlayerY);

    public void ToggleDeleteLiquids()
    {
        _settings.DeleteLiquids = !_settings.DeleteLiquids;
        Refresh();
    }

    public void ToggleLiquidWalls()
    {
        _settings.BuildLiquidWalls = !_settings.BuildLiquidWalls;
        Refresh();
    }

    public void Mark()
    {
        // The terrain may have changed since the last refresh.
        UpdatePlan();
        if (_plan == null || _plan.Terrain.DiggableBlocks == 0)
        {
            UpdateContent(DialogText.Warning("Nothing to mark here."));
            return;
        }

        _game.SetMiningAreas(new[] { _plan.Box }, true);
        _memory.Remember(_deposit.Id, _plan.Box);
        UpdateContent(DialogText.Success("Marked for excavation."));
    }

    public void Unmark()
    {
        UpdatePlan();
        if (_plan != null)
        {
            _game.SetMiningAreas(GetEarlierMarks().Prepend(_plan.FullBox).ToList(), false);
            _memory.Forget(_deposit.Id);
        }

        UpdateContent(DialogText.Success("Marks removed from this area."));
    }

    /// <summary>The first call asks for confirmation, the second one deletes.</summary>
    public void Delete()
    {
        bool isConfirmed = _isDeletePending;

        // Right away, so that an error below cannot leave the next click confirmed.
        _isDeletePending = false;
        UpdatePlan();

        // The setting may have changed while the popup was open.
        if (!_settings.AllowDelete)
        {
            UpdateContent(null);
            return;
        }

        if (_plan == null || (_plan.Terrain.DiggableBlocks == 0 && _plan.Terrain.LiquidBlocks == 0))
        {
            UpdateContent(DialogText.Warning("Nothing to delete here."));
            return;
        }

        if (!isConfirmed)
        {
            string question = DialogText.ConfirmDelete(
                _plan.Terrain.DiggableBlocks, _plan.Terrain.LiquidBlocks, _plan.WallBlocks, "pit");
            UpdateContent(question, isDeletePending: true);
            return;
        }

        // First, so that they do not flow into the new pit.
        if (_plan.Terrain.LiquidBlocks > 0 || _plan.WallBlocks > 0)
        {
            _game.DeleteLiquids(_plan.FullBox, buildWalls: _plan.WallBlocks > 0);
        }

        if (_plan.Terrain.DiggableBlocks > 0)
        {
            _game.DeleteTerrain(new[] { _plan.Box });
        }

        UpdateContent(DialogText.Success("Deleting. This can take a while."));
    }

    /// <summary>The first fixed height is the one of the player. After that, only the player changes it.</summary>
    private void InitializeTop()
    {
        if (!_settings.DigToSurface && _settings.TopY < PitOptions.MinTopY)
        {
            StoreTop(_game.PlayerY);
        }
    }

    private void StoreTop(int y) => _settings.TopY = Math.Clamp(y, PitOptions.MinTopY, _game.Terrain.Height - 1);

    /// <summary>Remembered boxes that the current settings do not fully cover, for example after reducing the margin.</summary>
    private List<BlockBox> GetEarlierMarks() => _memory.Get(_deposit.Id)
        .Where(box => !_plan.FullBox.Contains(box, tolerance: 0)).ToList();

    private void Refresh()
    {
        UpdatePlan();
        UpdateContent(null);
    }

    private void UpdatePlan()
    {
        _plan = GetHint() == null ? PitPlan.Create(_deposit, Options, _game.Terrain) : null;
    }

    /// <summary>The status is only shown if the deposit can be excavated.</summary>
    private void UpdateContent(string status, bool isDeletePending = false)
    {
        _isDeletePending = isDeletePending;
        if (_plan == null)
        {
            Content = new ViewContent { Title = _deposit.Name, Summary = GetHint() };
            return;
        }

        PitOptions options = Options;
        Content = new ViewContent
        {
            Title = _deposit.Name,
            Details = FormatDetails(),
            Summary = FormatSummary(status),
            ShowControls = true,
            Margin = options.Margin,
            ExtraDepth = options.ExtraDepth,
            TopLabel = options.DigToSurface ? "Dig: up to the surface" : "Dig: fixed height",
            ShowHeight = !options.DigToSurface,
            TopY = options.TopY,
            ShowDelete = _settings.AllowDelete,
            DeleteLiquids = options.DeleteLiquids,
            BuildLiquidWalls = options.BuildLiquidWalls,
            DeleteLabel = DialogText.GetDeleteLabel(isDeletePending),
        };
    }

    /// <summary>Explains why the deposit cannot be excavated, or returns null if it can.</summary>
    private string GetHint()
    {
        if (!_deposit.IsReachable)
        {
            return $"This deposit is out of reach.\nMining force required: {_deposit.RequiredMiningLevel}";
        }

        if (!_game.IsResearchUnlocked)
        {
            return $"Research <b>{ResearchName}</b> to mark the terrain around ore patches, reservoirs and ore veins for excavation.";
        }

        return null;
    }

    private string FormatDetails()
    {
        BlockBox box = _deposit.Box;
        return $"Size: {box.SizeX} x {box.SizeZ}, "
            + $"height {box.Min.Y} to {box.Max.Y}"
            + (_deposit.Contents != null ? $", {_deposit.Contents}" : "");
    }

    private string FormatSummary(string status)
    {
        BlockBox box = _plan.Box;
        TerrainScan.Result terrain = _plan.Terrain;
        string text = $"Pit: {box.SizeX} x {box.SizeZ}, height {box.Min.Y} to {box.Max.Y} ({box.SizeY} layers)"
            + $"\nBlocks to dig: {terrain.DiggableBlocks:N0}";
        if (_deposit.Kind == DepositKind.OreVein)
        {
            text += $"\nExtra depth 0 is the bottom of the world. The highest drill points are at height {_deposit.FirstDrillRowY}.";
        }

        PitOptions options = Options;
        if (!options.DigToSurface && options.TopY < box.Min.Y)
        {
            text += "\n" + DialogText.Warning(
                $"Height {options.TopY} is below the pit floor, so only the floor layer at {box.Min.Y} is dug.");
        }

        text += DialogText.DescribeObstacles(
            terrain.TooHardBlocks, terrain.LiquidBlocks, _plan.WallBlocks, options.BuildLiquidWalls, "pit");

        if (terrain.LoadedChunks < terrain.TotalChunks)
        {
            text += "\n" + DialogText.Warning(
                $"Only {terrain.LoadedChunks} of {terrain.TotalChunks} chunks are loaded. "
                + "The rest will be skipped, so move closer first.");
        }

        if (GetEarlierMarks().Count > 0)
        {
            text += "\nUnmark also clears the larger area you marked before.";
        }

        if (status != null)
        {
            text += "\n" + status;
        }

        return text;
    }
}
