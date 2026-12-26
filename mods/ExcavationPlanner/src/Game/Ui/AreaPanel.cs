using System;

using ExcavationPlanner.Core.Dialogs;
using ExcavationPlanner.Core.Terrain;

using UnityEngine;
using UnityEngine.UI;

namespace ExcavationPlanner.Game.Ui;

/// <summary>
/// View of the <see cref="AreaDialog"/>: a button at the bottom right of the map that opens a panel. While the panel
/// is open, the mouse selects chunks.
/// </summary>
internal sealed class AreaPanel
{
    private UIButton _openButton;
    private MapSidebar _sidebar;
    private UIText _baselineValue;
    private UIText _summary;
    private UIButton _markButton;
    private UIButton _harvestButton;
    private UIButton _deleteButton;
    private UIButton _cancelButton;
    private Toggle _liquidsCheckbox;
    private Toggle _wallsCheckbox;
    private ChunkHighlight _highlight;
    private AreaInput _input;
    private AreaDialog _dialog;

    private readonly Action _onOpening;
    private int _closedInFrame = -1;

    /// <summary>Also asked after the game has destroyed the map together with the panel.</summary>
    public bool IsOpen => _sidebar != null && _sidebar.IsOpen;

    /// <summary>True if clicks must not open deposits, including the click that closes the panel.</summary>
    public bool IsBlockingClicks => IsOpen || _closedInFrame == Time.frameCount;

    /// <param name="onOpening">Runs before the panel opens.</param>
    public AreaPanel(MapFrame map, Action onOpening)
    {
        _onOpening = onOpening;
        try
        {
            Create(map);
        }
        catch
        {
            // Otherwise, every opening of the map would add another button.
            UiBuilder.DestroyIfCreated(_openButton != null ? _openButton.gameObject : null);
            UiBuilder.DestroyIfCreated(_sidebar != null ? _sidebar.gameObject : null);
            UiBuilder.DestroyIfCreated(_highlight != null ? _highlight.gameObject : null);
            UiBuilder.DestroyIfCreated(_input);
            throw;
        }
    }

    /// <summary>The selection stays, so that the player can move closer to unloaded chunks.</summary>
    public void Close()
    {
        if (IsOpen)
        {
            _closedInFrame = Time.frameCount;
        }

        _sidebar.Close();
        _input.SetActive(false);
        _openButton.gameObject.SetActive(ModServices.Game.IsResearchUnlocked);
    }

    public void OnDragged(ChunkPos from, ChunkPos to, bool isRemoving)
    {
        if (isRemoving)
        {
            _dialog.Remove(from, to);
        }
        else
        {
            _dialog.Add(from, to);
        }

        Render();
    }

    public void OnClicked(ChunkPos chunk)
    {
        _dialog.Toggle(chunk);
        Render();
    }

    private void OpenOrClose()
    {
        if (IsOpen)
        {
            _sidebar.CloseByPlayer();
            return;
        }

        _onOpening();
        if (_dialog == null)
        {
            _dialog = new AreaDialog(ModServices.Game, ModServices.Settings);
        }
        else
        {
            _dialog.Open();
        }

        _sidebar.Open();
        _input.SetActive(true);
    }

    /// <summary>Runs after every click on a button.</summary>
    private void Render()
    {
        if (_dialog == null)
        {
            return;
        }

        AreaDialog.ViewContent content = _dialog.Content;
        _baselineValue.setText(content.BaselineY.ToString());
        RenderActions();
        _deleteButton.gameObject.SetActive(content.ShowDelete);
        ShowCheckbox(_liquidsCheckbox, content.ShowDelete, content.DeleteLiquids);
        ShowCheckbox(_wallsCheckbox, content.DeleteLiquids, content.BuildLiquidWalls);
        _highlight.SetSelected(content.SelectedChunks);
    }

    private void UpdateProgress()
    {
        if (_dialog != null && _dialog.UpdateProgress())
        {
            RenderActions();
        }
    }

    /// <summary>Only what changes while marking, harvesting or deleting runs.</summary>
    private void RenderActions()
    {
        AreaDialog.ViewContent content = _dialog.Content;
        _summary.setText(content.Summary);
        _markButton.tmp_text.text = content.MarkLabel;
        _markButton.button.interactable = content.CanMark;
        _harvestButton.tmp_text.text = content.HarvestLabel;
        _harvestButton.button.interactable = content.CanHarvest;
        _deleteButton.tmp_text.text = content.DeleteLabel;
        _deleteButton.button.interactable = content.CanDelete;
        _cancelButton.transform.parent.gameObject.SetActive(content.ShowCancel);
    }

    private static void ShowCheckbox(Toggle checkbox, bool isVisible, bool isChecked)
    {
        checkbox.SetIsOnWithoutNotify(isChecked);
        checkbox.transform.parent.gameObject.SetActive(isVisible);
    }

    private void Create(MapFrame map)
    {
        var ui = new UiBuilder(Render);
        _openButton = ui.CreateMapButton(map, "Select area", HelpText.SelectArea, OpenOrClose);

        _sidebar = MapSidebar.Create("ExcavationPlannerArea", map, "Select Area", Close, UpdateProgress);
        Transform root = _sidebar.transform;
        _baselineValue = ui.CreateStepper(root, "Baseline height", HelpText.Baseline, delta => _dialog.ChangeBaseline(delta));
        _liquidsCheckbox = ui.CreateCheckbox(
            root, "Delete also removes liquids", HelpText.DeleteLiquids, () => _dialog.ToggleDeleteLiquids());
        _wallsCheckbox = ui.CreateCheckbox(
            root, "Keep liquids out with walls", HelpText.LiquidWalls, () => _dialog.ToggleLiquidWalls());
        RectTransform actions = ui.CreateRow(root);
        _markButton = ui.CreateButton(actions, "Mark", HelpText.Mark, () => _dialog.Mark());
        ui.CreateButton(actions, "Unmark", HelpText.UnmarkArea, () => _dialog.Unmark());
        _deleteButton = ui.CreateConfirmButton(actions, HelpText.Delete, () => _dialog.Delete());
        ui.CreateButton(actions, "Clear", HelpText.Clear, () => _dialog.Clear());
        _harvestButton = ui.CreateConfirmButton(ui.CreateRow(root), HelpText.Harvest, () => _dialog.Harvest());
        _cancelButton = ui.CreateButton(ui.CreateRow(root), "Cancel", HelpText.Cancel, () => _dialog.Cancel());
        _summary = UiBuilder.CreateSummary(root);

        _highlight = ChunkHighlight.Create(map);
        _input = AreaInput.Create(map.mapScrollManager, _highlight, this);
    }
}
