using System;

using ExcavationPlanner.Core.Deposits;
using ExcavationPlanner.Core.Shared;
using ExcavationPlanner.Core.Terrain;
using ExcavationPlanner.Core.UseCases;

namespace ExcavationPlanner.Core.Dialogs;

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

        /// <summary>What the extra depth means for this kind of deposit.</summary>
        public string ExtraDepthHelp;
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

        /// <summary>False after a deletion has started, until it is done and the player did something else in the panel.</summary>
        public bool CanDelete;
        public string MarkLabel;

        /// <summary>Same for marking.</summary>
        public bool CanMark;

        /// <summary>True while anything is being marked, harvested or deleted, also if it was started elsewhere.</summary>
        public bool ShowCancel;
    }

    private readonly IGame _game;
    private readonly ISettings _settings;
    private readonly MarkMemory _memory;
    private readonly Deposit _deposit;
    private readonly PlanPit _planPit;
    private readonly MarkPit _markPit;
    private readonly UnmarkPit _unmarkPit;
    private readonly DeletePit _deletePit;
    private PitPlan _plan;

    private readonly ActionButtons _buttons = new ActionButtons();

    /// <summary>The summary without any status.</summary>
    private string _plainSummary;

    /// <summary>The answer to what the player did last, or null.</summary>
    private string _status;

    public ViewContent Content { get; private set; }

    public PitDialog(IGame game, ISettings settings, MarkMemory memory, Deposit deposit)
    {
        _game = game;
        _settings = settings;
        _memory = memory;
        _deposit = deposit;
        _planPit = new PlanPit(game, settings);
        _markPit = new MarkPit(game, memory, _planPit);
        _unmarkPit = new UnmarkPit(game, memory, _planPit);
        _deletePit = new DeletePit(game, settings, _planPit);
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

    /// <summary>More calls do nothing while <see cref="ViewContent.CanMark"/> is false.</summary>
    public void Mark()
    {
        if (!Content.CanMark)
        {
            return;
        }

        WorkProgress progress = _markPit.Execute(_deposit, out _plan);
        if (progress == null)
        {
            UpdateContent(DialogText.Warning("Nothing to mark here."));
            return;
        }

        UpdateContent(null, LastAction.Mark(
            progress, "Marking. Waits for other marks that are still being added.", "Marked for excavation."));
    }

    public void Unmark()
    {
        _unmarkPit.Execute(_deposit, out _plan);
        UpdateContent(DialogText.Success("Removing all marks from this pit."));
    }

    /// <summary>
    /// Shows how far marking or deleting is. Returns true if the buttons or the summary changed.
    /// </summary>
    public bool UpdateProgress()
    {
        ViewContent content = Content;
        if (!content.ShowControls)
        {
            return false;
        }

        content.MarkLabel = _buttons.MarkLabel;
        content.CanMark = _buttons.CanMark;
        content.DeleteLabel = _buttons.DeleteLabel;
        content.CanDelete = _buttons.CanDelete;
        content.ShowCancel = _game.IsWorking;
        bool hasNewLabel = content.MarkLabel != Content.MarkLabel || content.DeleteLabel != Content.DeleteLabel;
        if (!hasNewLabel && content.ShowCancel == Content.ShowCancel)
        {
            return false;
        }

        if (hasNewLabel)
        {
            content.Summary = _buttons.AddStatus(_plainSummary, _status);
        }

        Content = content;
        return true;
    }

    /// <summary>Stops everything that is being marked, harvested or deleted, not only what was started here.</summary>
    public void Cancel()
    {
        _game.CancelWork();
        _plan = _planPit.Execute(_deposit);
        UpdateContent(DialogText.Cancelled);
    }

    /// <summary>The first call asks for confirmation, the second one deletes. More calls do nothing.</summary>
    public void Delete()
    {
        if (!Content.CanDelete)
        {
            return;
        }

        bool isConfirmed = _buttons.IsLast(LastAction.AskedToDelete);

        // Right away, so that an error below cannot leave the next click confirmed.
        _buttons.Update(LastAction.None);
        DeleteOutcome outcome = _deletePit.Execute(_deposit, isConfirmed, out _plan, out WorkProgress progress);
        string status = outcome switch
        {
            DeleteOutcome.NothingToDelete => DialogText.Warning("Nothing to delete here."),
            DeleteOutcome.NeedsConfirmation => DialogText.ConfirmDelete(
                _plan.Terrain.DeletableBlocks, _plan.Terrain.LiquidBlocks, _plan.WallBlocks, "pit"),
            _ => null,
        };
        LastAction action = outcome switch
        {
            DeleteOutcome.NeedsConfirmation => LastAction.AskedToDelete,
            DeleteOutcome.Started => LastAction.Delete(
                progress, "Deleting. This can take a while and stops if you leave the world.", "Finished deleting."),
            _ => LastAction.None,
        };
        UpdateContent(status, action);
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

    private void Refresh()
    {
        _plan = _planPit.Execute(_deposit);
        UpdateContent(null);
    }

    /// <summary>The status is only shown if the deposit can be excavated.</summary>
    private void UpdateContent(string status, LastAction action = null)
    {
        _buttons.Update(action ?? LastAction.None);
        _status = status;
        if (_plan == null)
        {
            Content = new ViewContent { Title = _deposit.Name, Summary = GetHint() };
            return;
        }

        _plainSummary = FormatSummary();
        PitOptions options = Options;
        Content = new ViewContent
        {
            Title = _deposit.Name,
            Details = FormatDetails(),
            Summary = _buttons.AddStatus(_plainSummary, _status),
            ShowControls = true,
            Margin = options.Margin,
            ExtraDepth = options.ExtraDepth,
            ExtraDepthHelp = HelpText.GetExtraDepth(_deposit.Kind),
            TopLabel = options.DigToSurface ? "Dig: up to the surface" : "Dig: fixed height",
            ShowHeight = !options.DigToSurface,
            TopY = options.TopY,
            ShowDelete = _settings.AllowDelete,
            DeleteLiquids = options.DeleteLiquids,
            BuildLiquidWalls = options.BuildLiquidWalls,
            DeleteLabel = _buttons.DeleteLabel,
            CanDelete = _buttons.CanDelete,
            MarkLabel = _buttons.MarkLabel,
            CanMark = _buttons.CanMark,
            ShowCancel = _game.IsWorking,
        };
    }

    /// <summary>Explains why the deposit cannot be excavated, or returns null if it can.</summary>
    private string GetHint() => _planPit.GetBlocker(_deposit) switch
    {
        PlanPit.Blocker.OutOfReach =>
            $"This deposit is out of reach.\nMining force required: {_deposit.RequiredMiningLevel}",
        PlanPit.Blocker.ResearchMissing =>
            $"Research <b>{ResearchName}</b> to plan excavations around ore patches, reservoirs and ore veins, and to level whole areas.",
        _ => null,
    };

    private string FormatDetails()
    {
        BlockBox box = _deposit.Box;
        return $"Size: {box.SizeX} x {box.SizeZ}, "
            + $"height {box.Min.Y} to {box.Max.Y}"
            + (_deposit.Contents != null ? $", {_deposit.Contents}" : "");
    }

    private string FormatSummary()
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

        text += DialogText.DescribeEdge(terrain.EdgeChunks, _settings.AllowDelete);

        if (_memory.GetOutside(_deposit.Id, _plan.FullBox).Count > 0)
        {
            text += "\nUnmark also clears the larger area you marked before.";
        }

        return text;
    }
}
