using System;
using System.Collections.Generic;
using System.Linq;

using ExcavationPlanner.Core.Shared;
using ExcavationPlanner.Core.Terrain;

namespace ExcavationPlanner.Core.Areas;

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

    private readonly IGame _game;
    private readonly ISettings _settings;
    private readonly ChunkSelection _selection = new ChunkSelection();
    private readonly AreaScan _scan;

    /// <summary>True after the first click on "Delete". Everything except a second one resets it.</summary>
    private bool _isDeletePending;

    public AreaDialog(IGame game, ISettings settings)
    {
        _game = game;
        _settings = settings;
        _scan = new AreaScan(game);
        Open();
    }

    public ViewContent Content { get; private set; }

    private bool DeletesLiquids => _settings.AllowDelete && _settings.DeleteLiquids;

    private bool BuildsWalls => DeletesLiquids && _settings.BuildLiquidWalls;

    /// <summary>
    /// Reads the terrain again, because it may have changed or been loaded since. Without a selection, the baseline
    /// is the ground below the player.
    /// </summary>
    public void Open()
    {
        if (_selection.Count == 0)
        {
            _scan.SetBaseline(_game.PlayerGroundY);
        }

        Rescan();
        UpdateContent(null);
    }

    public void Add(ChunkPos from, ChunkPos to)
    {
        int limit = Math.Clamp(_settings.MaxAreaChunks, ChunkSelection.LowestLimit, ChunkSelection.HighestLimit);
        if (_selection.TryAdd(from, to, limit))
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
        Rescan();
        UpdateContent(null);
    }

    public void ChangeBaseline(int delta)
    {
        _scan.SetBaseline(_scan.BaselineY + delta);
        UpdateContent(null);
    }

    public void ToggleDeleteLiquids()
    {
        _settings.DeleteLiquids = !_settings.DeleteLiquids;

        // Liquids are only counted if they are deleted.
        Rescan();
        UpdateContent(null);
    }

    public void ToggleLiquidWalls()
    {
        _settings.BuildLiquidWalls = !_settings.BuildLiquidWalls;
        UpdateContent(null);
    }

    public void Mark()
    {
        // The terrain may have changed since the last scan.
        Rescan();
        AreaScan.Totals totals = GetTotals();
        if (totals.BoxesToDig.Count == 0)
        {
            UpdateContent(DialogText.Warning("Nothing to mark here."), totals);
            return;
        }

        _game.SetMiningAreas(totals.BoxesToDig, true);
        string chunks = FormatChunks(totals.BoxesToDig.Count);
        UpdateContent(DialogText.Success($"Marking {chunks}, one after another."), totals);
    }

    /// <summary>At any height, because the baseline may have been lower when the marks were made.</summary>
    public void Unmark()
    {
        if (_selection.Count == 0)
        {
            UpdateContent(DialogText.Warning("Nothing is selected."));
            return;
        }

        ITerrain terrain = _game.Terrain;
        _game.SetMiningAreas(
            _selection.Chunks.Select(chunk => chunk.GetBox(terrain, 0, terrain.Height - 1)).ToList(), false);
        UpdateContent(DialogText.Success($"Removing all marks from {FormatChunks(_selection.Count)}."));
    }

    /// <summary>The first call asks for confirmation, the second one deletes.</summary>
    public void Delete()
    {
        bool isConfirmed = _isDeletePending;

        // Right away, so that an error below cannot leave the next click confirmed.
        _isDeletePending = false;

        // The terrain and the setting may have changed since the last scan.
        Rescan();
        AreaScan.Totals totals = GetTotals();
        if (!_settings.AllowDelete)
        {
            UpdateContent(null, totals);
            return;
        }

        if (totals.BoxesToDig.Count == 0 && totals.LiquidBlocks == 0)
        {
            UpdateContent(DialogText.Warning("Nothing to delete here."), totals);
            return;
        }

        if (!isConfirmed)
        {
            string question = DialogText.ConfirmDelete(
                totals.DiggableBlocks, totals.LiquidBlocks, totals.WallBlocks, "area");
            UpdateContent(question, totals, isDeletePending: true);
            return;
        }

        // First, so that they do not flow into the new pit.
        if (totals.LiquidBlocks > 0 || totals.WallBlocks > 0)
        {
            _game.DeleteLiquids(totals.LoadedChunks, _scan.BaselineY + 1, buildWalls: totals.WallBlocks > 0);
        }

        if (totals.BoxesToDig.Count > 0)
        {
            _game.DeleteTerrain(totals.BoxesToDig);
        }

        UpdateContent(
            DialogText.Success("Deleting, chunk by chunk. This can take several minutes and stops if you leave the world."),
            totals);
    }

    private void Rescan() => _scan.Reset(countLiquids: DeletesLiquids);

    private AreaScan.Totals GetTotals() => _scan.GetTotals(_selection.Chunks, BuildsWalls);

    private void UpdateContent(string status) => UpdateContent(status, GetTotals());

    private void UpdateContent(string status, AreaScan.Totals totals, bool isDeletePending = false)
    {
        _isDeletePending = isDeletePending;
        string summary = _selection.Count == 0
            ? "Drag over the map to select chunks, or click single ones."
                + "\nCtrl + drag removes them. Drag with the right mouse button to move the map."
            : FormatSummary(totals);

        Content = new ViewContent
        {
            BaselineY = _scan.BaselineY,
            Summary = status == null ? summary : summary + "\n" + status,
            SelectedChunks = _selection.Chunks,
            ShowDelete = _settings.AllowDelete,
            DeleteLiquids = DeletesLiquids,
            BuildLiquidWalls = BuildsWalls,
            DeleteLabel = DialogText.GetDeleteLabel(isDeletePending),
        };
    }

    private string FormatSummary(AreaScan.Totals totals)
    {
        string text = $"Selected: {FormatChunks(_selection.Count)}\nBlocks to dig: {totals.DiggableBlocks:N0}"
            + DialogText.DescribeObstacles(
                totals.TooHardBlocks, totals.LiquidBlocks, totals.WallBlocks, BuildsWalls, "area");

        if (totals.ChunksWithBuildings > 0)
        {
            text += "\n" + DialogText.Warning($"{FormatChunks(totals.ChunksWithBuildings)} with buildings above the "
                + "baseline. The buildings stay, but the ground below them is dug.");
        }

        if (totals.UnloadedChunks > 0)
        {
            text += "\n" + DialogText.Warning(
                $"{FormatChunks(totals.UnloadedChunks)} not loaded and will be skipped. Move closer first.");
        }

        return text;
    }

    private static string FormatChunks(int count) => count == 1 ? "1 chunk" : $"{count:N0} chunks";
}
