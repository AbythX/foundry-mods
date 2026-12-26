using System.Collections.Generic;

using ExcavationPlanner.Core.Areas;
using ExcavationPlanner.Core.Shared;
using ExcavationPlanner.Core.Terrain;
using ExcavationPlanner.Core.UseCases;

namespace ExcavationPlanner.Core.Dialogs;

/// <summary>
/// State and behavior of the area selection, without any UI: levels the selected chunks down to a baseline height.
/// The view shows <see cref="Content"/>.
/// </summary>
internal sealed class AreaDialog
{
    /// <summary>What the view shows.</summary>
    public struct ViewContent
    {
        /// <summary>The highest layer that stays. Everything above it is dug.</summary>
        public int BaselineY;
        public string Summary;
        public IReadOnlyList<ChunkPos> SelectedChunks;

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

        public string HarvestLabel;

        /// <summary>Same for harvesting, except after it stopped because the inventory is full.</summary>
        public bool CanHarvest;

        /// <summary>True while anything is being marked, harvested or deleted, also if it was started elsewhere.</summary>
        public bool ShowCancel;
    }

    private readonly IGame _game;
    private readonly ISettings _settings;
    private readonly ChunkSelection _selection = new ChunkSelection();
    private readonly SelectArea _selectArea;
    private readonly PlanArea _planArea;
    private readonly MarkArea _markArea;
    private readonly UnmarkArea _unmarkArea;
    private readonly HarvestArea _harvestArea;
    private readonly DeleteArea _deleteArea;

    private readonly ActionButtons _buttons = new ActionButtons();

    /// <summary>The summary without any status.</summary>
    private string _plainSummary;

    /// <summary>The answer to what the player did last, or null.</summary>
    private string _status;

    public AreaDialog(IGame game, ISettings settings)
    {
        _game = game;
        _settings = settings;
        _selectArea = new SelectArea(settings);
        _planArea = new PlanArea(game, settings);
        _markArea = new MarkArea(game, _planArea);
        _unmarkArea = new UnmarkArea(game);
        _harvestArea = new HarvestArea(game, _planArea);
        _deleteArea = new DeleteArea(game, settings, _planArea);
        Open();
    }

    public ViewContent Content { get; private set; }

    /// <summary>
    /// Reads the terrain again, because it may have changed or been loaded since. Without a selection, the baseline
    /// is the ground below the player. Still shows the progress of work that is not finished.
    /// </summary>
    public void Open()
    {
        if (_selection.Count == 0)
        {
            _planArea.SetBaselineToPlayer();
        }

        UpdateContent(null, _planArea.ExecuteAgain(_selection));
    }

    public void Add(ChunkPos from, ChunkPos to)
    {
        if (_selectArea.Execute(_selection, from, to, out int limit))
        {
            UpdateContent(null);
            return;
        }

        string hint = limit < ChunkSelection.HighestLimit ? " The mod settings can raise this." : "";
        UpdateContent(DialogText.Warning($"That is too much. You can select up to {limit:N0} chunks.{hint}"));
    }

    public void Remove(ChunkPos from, ChunkPos to)
    {
        _selection.Remove(from, to);
        UpdateContent(null);
    }

    /// <summary>Adds the chunk, or removes it if it is already selected.</summary>
    public void Toggle(ChunkPos chunk)
    {
        if (_selection.Contains(chunk))
        {
            Remove(chunk, chunk);
        }
        else
        {
            Add(chunk, chunk);
        }
    }

    public void Clear()
    {
        _selection.Clear();
        UpdateContent(null, _planArea.ExecuteAgain(_selection));
    }

    public void ChangeBaseline(int delta)
    {
        _planArea.ChangeBaseline(delta);
        UpdateContent(null);
    }

    public void ToggleDeleteLiquids()
    {
        _settings.DeleteLiquids = !_settings.DeleteLiquids;

        // Liquids are only counted if they are deleted.
        UpdateContent(null, _planArea.ExecuteAgain(_selection));
    }

    public void ToggleLiquidWalls()
    {
        _settings.BuildLiquidWalls = !_settings.BuildLiquidWalls;
        UpdateContent(null);
    }

    /// <summary>More calls do nothing while <see cref="ViewContent.CanMark"/> is false.</summary>
    public void Mark()
    {
        if (!Content.CanMark)
        {
            return;
        }

        WorkProgress progress = _markArea.Execute(_selection, out AreaScan.Totals totals);
        if (progress == null)
        {
            UpdateContent(DialogText.Warning("Nothing to mark here."), totals);
            return;
        }

        string chunks = DialogText.FormatChunks(totals.BoxesToDig.Count);
        UpdateContent(null, totals, LastAction.Mark(
            progress, $"Marking {chunks}, one after another.", $"Marked {chunks} for excavation."));
    }

    public void Unmark() => UpdateContent(_unmarkArea.Execute(_selection)
        ? DialogText.Success($"Removing all marks from {DialogText.FormatChunks(_selection.Count)}.")
        : DialogText.Warning("Nothing is selected."));

    /// <summary>
    /// Shows how far marking, harvesting or deleting is. Returns true if the buttons or the summary changed.
    /// </summary>
    public bool UpdateProgress()
    {
        ViewContent content = Content;
        content.MarkLabel = _buttons.MarkLabel;
        content.CanMark = _buttons.CanMark;
        content.HarvestLabel = _buttons.HarvestLabel;
        content.CanHarvest = _buttons.CanHarvest;
        content.DeleteLabel = _buttons.DeleteLabel;
        content.CanDelete = _buttons.CanDelete;
        content.ShowCancel = _game.IsWorking;
        bool hasNewLabel = content.MarkLabel != Content.MarkLabel || content.HarvestLabel != Content.HarvestLabel
            || content.DeleteLabel != Content.DeleteLabel;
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
        UpdateContent(DialogText.Cancelled, _planArea.ExecuteAgain(_selection));
    }

    /// <summary>The first call asks for confirmation, the second one harvests. More calls do nothing.</summary>
    public void Harvest()
    {
        if (!Content.CanHarvest)
        {
            return;
        }

        bool isConfirmed = _buttons.IsLast(LastAction.AskedToHarvest);

        // Right away, for the same reason as in Delete.
        _buttons.Update(LastAction.None);
        HarvestOutcome outcome = _harvestArea.Execute(
            _selection, isConfirmed, out AreaScan.Totals totals, out WorkProgress progress);
        string status = outcome switch
        {
            HarvestOutcome.NothingToHarvest => DialogText.Warning("No trees or rocks to harvest here."),
            HarvestOutcome.NeedsConfirmation => DialogText.ConfirmHarvest(totals.TreesAndRocks.Count),
            _ => null,
        };
        string found = DialogText.FormatTreesAndRocks(totals.TreesAndRocks.Count);
        LastAction action = outcome switch
        {
            HarvestOutcome.NeedsConfirmation => LastAction.AskedToHarvest,
            HarvestOutcome.Started => LastAction.Harvest(progress, $"Harvesting {found}.", $"Harvested {found}."),
            _ => LastAction.None,
        };
        UpdateContent(status, totals, action);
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
        DeleteOutcome outcome = _deleteArea.Execute(_selection, isConfirmed, out AreaScan.Totals totals, out WorkProgress progress);
        string status = outcome switch
        {
            DeleteOutcome.NothingToDelete => DialogText.Warning("Nothing to delete here."),
            DeleteOutcome.NeedsConfirmation => DialogText.ConfirmDeleteArea(
                totals.DeletableBlocks, totals.TreesAndRocks.Count, totals.LiquidBlocks, totals.WallBlocks),
            _ => null,
        };
        LastAction action = outcome switch
        {
            DeleteOutcome.NeedsConfirmation => LastAction.AskedToDelete,
            DeleteOutcome.Started => LastAction.Delete(
                progress,
                "Deleting, chunk by chunk. This can take several minutes and stops if you leave the world.",
                "Finished deleting."),
            _ => LastAction.None,
        };
        UpdateContent(status, totals, action);
    }

    private void UpdateContent(string status) => UpdateContent(status, _planArea.Execute(_selection));

    private void UpdateContent(string status, AreaScan.Totals totals, LastAction action = null)
    {
        _buttons.Update(action ?? LastAction.None);
        _status = status;
        _plainSummary = _selection.Count == 0
            ? "Drag over the map to select chunks, or click single ones."
                + "\nCtrl + drag removes them. Drag with the right mouse button to move the map."
            : FormatSummary(totals);

        Content = new ViewContent
        {
            BaselineY = _planArea.BaselineY,
            Summary = _buttons.AddStatus(_plainSummary, _status),
            SelectedChunks = _selection.Chunks,
            ShowDelete = _settings.AllowDelete,
            DeleteLiquids = _planArea.DeletesLiquids,
            BuildLiquidWalls = _planArea.BuildsWalls,
            HarvestLabel = _buttons.HarvestLabel,
            CanHarvest = _buttons.CanHarvest,
            DeleteLabel = _buttons.DeleteLabel,
            CanDelete = _buttons.CanDelete,
            MarkLabel = _buttons.MarkLabel,
            CanMark = _buttons.CanMark,
            ShowCancel = _game.IsWorking,
        };
    }

    private string FormatSummary(AreaScan.Totals totals)
    {
        string text = $"Selected: {DialogText.FormatChunks(_selection.Count)}\nBlocks to dig: {totals.DiggableBlocks:N0}"
            + DialogText.DescribeObstacles(
                totals.TooHardBlocks, totals.LiquidBlocks, totals.WallBlocks, _planArea.BuildsWalls, "area");

        if (totals.TreesAndRocks.Count > 0)
        {
            text += $"\nTrees and rocks above the baseline: {totals.TreesAndRocks.Count:N0}";
        }

        if (totals.ChunksWithBuildings > 0)
        {
            text += "\n" + DialogText.Warning($"{DialogText.FormatChunks(totals.ChunksWithBuildings)} with buildings above the "
                + "baseline. The buildings stay, but the ground below them is dug.");
        }

        if (totals.UnloadedChunks > 0)
        {
            text += "\n" + DialogText.Warning(
                DialogText.FormatChunks(totals.UnloadedChunks) + (totals.UnloadedChunks == 1 ? " is" : " are")
                + " not loaded and will be skipped. Move closer first.");
        }

        return text + DialogText.DescribeEdge(totals.EdgeChunks, _settings.AllowDelete);
    }
}
