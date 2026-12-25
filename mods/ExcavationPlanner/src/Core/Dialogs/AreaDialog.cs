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
    }

    private readonly ISettings _settings;
    private readonly ChunkSelection _selection = new ChunkSelection();
    private readonly SelectArea _selectArea;
    private readonly PlanArea _planArea;
    private readonly MarkArea _markArea;
    private readonly UnmarkArea _unmarkArea;
    private readonly DeleteArea _deleteArea;

    /// <summary>True after the first click on "Delete". Everything except a second one resets it.</summary>
    private bool _isDeletePending;

    public AreaDialog(IGame game, ISettings settings)
    {
        _settings = settings;
        _selectArea = new SelectArea(settings);
        _planArea = new PlanArea(game, settings);
        _markArea = new MarkArea(game, _planArea);
        _unmarkArea = new UnmarkArea(game);
        _deleteArea = new DeleteArea(game, settings, _planArea);
        Open();
    }

    public ViewContent Content { get; private set; }

    /// <summary>
    /// Reads the terrain again, because it may have changed or been loaded since. Without a selection, the baseline
    /// is the ground below the player.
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

    public void Mark()
    {
        bool isMarked = _markArea.Execute(_selection, out AreaScan.Totals totals);
        string status = isMarked
            ? DialogText.Success($"Marking {DialogText.FormatChunks(totals.BoxesToDig.Count)}, one after another.")
            : DialogText.Warning("Nothing to mark here.");
        UpdateContent(status, totals);
    }

    public void Unmark() => UpdateContent(_unmarkArea.Execute(_selection)
        ? DialogText.Success($"Removing all marks from {DialogText.FormatChunks(_selection.Count)}.")
        : DialogText.Warning("Nothing is selected."));

    /// <summary>The first call asks for confirmation, the second one deletes.</summary>
    public void Delete()
    {
        bool isConfirmed = _isDeletePending;

        // Right away, so that an error below cannot leave the next click confirmed.
        _isDeletePending = false;
        DeleteOutcome outcome = _deleteArea.Execute(_selection, isConfirmed, out AreaScan.Totals totals);
        string status = outcome switch
        {
            DeleteOutcome.NothingToDelete => DialogText.Warning("Nothing to delete here."),
            DeleteOutcome.NeedsConfirmation => DialogText.ConfirmDelete(
                totals.DeletableBlocks, totals.LiquidBlocks, totals.WallBlocks, "area"),
            DeleteOutcome.Started => DialogText.Success(
                "Deleting, chunk by chunk. This can take several minutes and stops if you leave the world."),
            _ => null,
        };
        UpdateContent(status, totals, isDeletePending: outcome == DeleteOutcome.NeedsConfirmation);
    }

    private void UpdateContent(string status) => UpdateContent(status, _planArea.Execute(_selection));

    private void UpdateContent(string status, AreaScan.Totals totals, bool isDeletePending = false)
    {
        _isDeletePending = isDeletePending;
        string summary = _selection.Count == 0
            ? "Drag over the map to select chunks, or click single ones."
                + "\nCtrl + drag removes them. Drag with the right mouse button to move the map."
            : FormatSummary(totals);

        Content = new ViewContent
        {
            BaselineY = _planArea.BaselineY,
            Summary = status == null ? summary : summary + "\n" + status,
            SelectedChunks = _selection.Chunks,
            ShowDelete = _settings.AllowDelete,
            DeleteLiquids = _planArea.DeletesLiquids,
            BuildLiquidWalls = _planArea.BuildsWalls,
            DeleteLabel = DialogText.GetDeleteLabel(isDeletePending),
        };
    }

    private string FormatSummary(AreaScan.Totals totals)
    {
        string text = $"Selected: {DialogText.FormatChunks(_selection.Count)}\nBlocks to dig: {totals.DiggableBlocks:N0}"
            + DialogText.DescribeObstacles(
                totals.TooHardBlocks, totals.LiquidBlocks, totals.WallBlocks, _planArea.BuildsWalls, "area");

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
