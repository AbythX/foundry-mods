using System;

using ExcavationPlanner.Core.Areas;
using ExcavationPlanner.Core.Terrain;

using TMPro;

using UnityEngine;
using UnityEngine.UI;

namespace ExcavationPlanner.Game.Ui;

/// <summary>
/// View of the <see cref="AreaDialog"/>: a button at the bottom of the map that opens a panel. While the panel is
/// open, the mouse selects chunks.
/// </summary>
internal sealed class AreaPanel
{
    private const float Width = 540f;
    private const float Offset = 12f;
    private const float ButtonWidth = 92f;

    private GameObject _openButton;
    private GameObject _panel;
    private TextMeshProUGUI _baselineValue;
    private TextMeshProUGUI _summary;
    private TextMeshProUGUI _deleteLabel;
    private GameObject _liquidsCheck;
    private GameObject _wallsCheck;
    private ChunkHighlight _highlight;
    private AreaInput _input;
    private AreaDialog _dialog;

    private readonly Action _onOpening;
    private int _closedInFrame = -1;

    /// <summary>Also asked after the game has destroyed the map together with the panel.</summary>
    public bool IsOpen => _panel != null && _panel.activeSelf;

    /// <summary>True if clicks must not open deposits, including the click on "Close" itself.</summary>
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
            UiBuilder.DestroyIfCreated(_openButton);
            UiBuilder.DestroyIfCreated(_panel);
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

        _panel.SetActive(false);
        _input.SetActive(false);
        _openButton.SetActive(ModServices.Game.IsResearchUnlocked);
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

    private void Open()
    {
        _onOpening();
        if (_dialog == null)
        {
            _dialog = new AreaDialog(ModServices.Game, ModServices.Settings);
        }
        else
        {
            _dialog.Open();
        }

        _openButton.SetActive(false);
        _panel.transform.SetAsLastSibling();
        _panel.SetActive(true);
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
        _baselineValue.text = content.BaselineY.ToString();
        _summary.text = content.Summary;
        _deleteLabel.text = content.DeleteLabel;
        _deleteLabel.transform.parent.gameObject.SetActive(content.ShowDelete);
        ShowCheckbox(_liquidsCheck, content.ShowDelete, content.DeleteLiquids);
        ShowCheckbox(_wallsCheck, content.DeleteLiquids, content.BuildLiquidWalls);
        _highlight.SetSelected(content.SelectedChunks);
    }

    private static void ShowCheckbox(GameObject check, bool isVisible, bool isChecked)
    {
        check.SetActive(isChecked);
        check.transform.parent.parent.gameObject.SetActive(isVisible);
    }

    private void Create(MapFrame map)
    {
        var ui = new UiBuilder(map, Render);
        var bottomCenter = new Vector2(0.5f, 0f);

        var button = (RectTransform)ui.CreateButton(map.transform, "Select area", 150f, UiBuilder.ButtonColor, Open)
            .transform.parent;
        button.anchorMin = button.anchorMax = button.pivot = bottomCenter;
        button.sizeDelta = new Vector2(150f, 38f);
        button.anchoredPosition = new Vector2(0f, Offset);
        _openButton = button.gameObject;
        _openButton.GetComponent<LayoutElement>().ignoreLayout = true;

        RectTransform root = UiBuilder.CreatePanel("ExcavationPlannerArea", map, Width, bottomCenter);
        root.anchoredPosition = new Vector2(0f, Offset);
        _panel = root.gameObject;
        _baselineValue = ui.CreateStepper(root, "Baseline height (stays, all above is dug)", delta => _dialog.ChangeBaseline(delta));
        _liquidsCheck = ui.CreateCheckbox(root, "Delete also removes liquids", () => _dialog.ToggleDeleteLiquids());
        _wallsCheck = ui.CreateCheckbox(root, "Keep liquids out with walls", () => _dialog.ToggleLiquidWalls());
        _summary = ui.CreateText("Summary", root, 17f, TextAlignmentOptions.TopLeft);
        RectTransform actions = ui.CreateRow(root, null);
        ui.CreateButton(actions, "Mark", ButtonWidth, UiBuilder.MarkColor, () => _dialog.Mark());
        ui.CreateButton(actions, "Unmark", ButtonWidth, UiBuilder.ButtonColor, () => _dialog.Unmark());
        _deleteLabel = ui.CreateDeleteButton(actions, 130f, () => _dialog.Delete());
        ui.CreateButton(actions, "Clear", ButtonWidth, UiBuilder.ButtonColor, () => _dialog.Clear());
        ui.CreateButton(actions, "Close", ButtonWidth, UiBuilder.ButtonColor, Close);

        _highlight = ChunkHighlight.Create(map);
        _input = AreaInput.Create(map.mapScrollManager, _highlight, this);
    }
}
