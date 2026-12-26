using ExcavationPlanner.Core.Deposits;
using ExcavationPlanner.Core.Dialogs;

using TMPro;

using UnityEngine;
using UnityEngine.UI;

namespace ExcavationPlanner.Game.Ui;

/// <summary>View of the <see cref="PitDialog"/>, hosted inside the map frame, so it disappears together with the map.</summary>
internal sealed class DepositPopup
{
    private MapSidebar _sidebar;
    private GameObject _controls;
    private UIText _details;
    private UIText _marginValue;
    private UIText _depthValue;
    private UIButton _topButton;
    private UIButton _playerHeightButton;
    private TMP_InputField _heightInput;
    private UIButton _markButton;
    private UIButton _deleteButton;
    private UIButton _cancelButton;
    private Toggle _liquidsCheckbox;
    private Toggle _wallsCheckbox;
    private UIText _summary;

    private readonly MarkMemory _memory;
    private PitDialog _dialog;
    private int _hiddenInFrame = -1;

    public DepositPopup(MapFrame map, MarkMemory memory)
    {
        _memory = memory;
        try
        {
            Create(map);
        }
        catch
        {
            UiBuilder.DestroyIfCreated(_sidebar != null ? _sidebar.gameObject : null);
            throw;
        }
    }

    public void Show(Deposit deposit)
    {
        _dialog = new PitDialog(ModServices.Game, ModServices.Settings, _memory, deposit);

        // First, because Unity initializes the controls when they are shown.
        _sidebar.Open();
        Render();
    }

    public void Hide()
    {
        if (_sidebar != null && _sidebar.IsOpen)
        {
            _sidebar.Close();
            _hiddenInFrame = Time.frameCount;
        }
    }

    /// <summary>True if a click at the cursor belongs to the popup, including the click on the close icon that hides it.</summary>
    public bool IsBlockingPointer() => _hiddenInFrame == Time.frameCount || IsOverPopup();

    private bool IsOverPopup()
    {
        if (_sidebar == null || !_sidebar.gameObject.activeInHierarchy)
        {
            return false;
        }

        Canvas canvas = _sidebar.GetComponentInParent<Canvas>();
        Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;
        return RectTransformUtility.RectangleContainsScreenPoint(
            (RectTransform)_sidebar.transform, Input.mousePosition, camera);
    }

    private void Render()
    {
        PitDialog.ViewContent content = _dialog.Content;
        _sidebar.Title = content.Title;
        _details.setText(content.Details ?? "");
        _details.gameObject.SetActive(content.Details != null);
        _summary.setText(content.Summary);
        _controls.SetActive(content.ShowControls);
        if (content.ShowControls)
        {
            _marginValue.setText(content.Margin.ToString());
            _depthValue.setText(content.ExtraDepth.ToString());
            UiBuilder.SetRowTooltip(_depthValue, content.ExtraDepthHelp);
            _topButton.tmp_text.text = content.TopLabel;
            _playerHeightButton.gameObject.SetActive(content.ShowHeight);
            _heightInput.transform.parent.gameObject.SetActive(content.ShowHeight);
            if (content.ShowHeight)
            {
                _heightInput.SetTextWithoutNotify(content.TopY.ToString());
            }

            _deleteButton.gameObject.SetActive(content.ShowDelete);
            RenderActions();
            ShowCheckbox(_liquidsCheckbox, content.ShowDelete, content.DeleteLiquids);
            ShowCheckbox(_wallsCheckbox, content.ShowDelete && content.DeleteLiquids, content.BuildLiquidWalls);
        }
    }

    private void UpdateProgress()
    {
        if (_dialog != null && _dialog.UpdateProgress())
        {
            RenderActions();
        }
    }

    /// <summary>Only what changes while marking or deleting runs, so that it does not disturb typing a height.</summary>
    private void RenderActions()
    {
        PitDialog.ViewContent content = _dialog.Content;
        _summary.setText(content.Summary);
        _markButton.tmp_text.text = content.MarkLabel;
        _markButton.button.interactable = content.CanMark;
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
        _sidebar = MapSidebar.Create("ExcavationPlannerPopup", map, "", Hide, UpdateProgress);
        _details = UiBuilder.CreateDetails(_sidebar.transform);

        RectTransform settings = UiBuilder.CreateRect("Settings", _sidebar.transform);
        UiBuilder.AddVerticalLayout(settings, 5f);
        _controls = settings.gameObject;

        _marginValue = ui.CreateStepper(settings, "Blocks around it", HelpText.Margin, delta => _dialog.ChangeMargin(delta));
        _depthValue = ui.CreateStepper(settings, "Extra depth", "", delta => _dialog.ChangeExtraDepth(delta));

        RectTransform topRow = ui.CreateRow(settings);
        _topButton = ui.CreateButton(topRow, "", HelpText.DigToSurface, () => _dialog.ToggleDigToSurface());
        _playerHeightButton = ui.CreateButton(topRow, "Use my height", HelpText.PlayerHeight, () => _dialog.SetTopToPlayer());
        _heightInput = ui.CreateInputStepper(
            settings, "Dig up to height", HelpText.TopHeight, delta => _dialog.ChangeTop(delta), y => _dialog.SetTop(y));

        _liquidsCheckbox = ui.CreateCheckbox(
            settings, "Delete also removes liquids", HelpText.DeleteLiquids, () => _dialog.ToggleDeleteLiquids());
        _wallsCheckbox = ui.CreateCheckbox(
            settings, "Keep liquids out with walls", HelpText.LiquidWalls, () => _dialog.ToggleLiquidWalls());

        RectTransform actions = ui.CreateRow(settings);
        _markButton = ui.CreateButton(actions, "Mark", HelpText.Mark, () => _dialog.Mark());
        ui.CreateButton(actions, "Unmark", HelpText.UnmarkPit, () => _dialog.Unmark());
        _deleteButton = ui.CreateConfirmButton(actions, HelpText.Delete, () => _dialog.Delete());
        _cancelButton = ui.CreateButton(ui.CreateRow(settings), "Cancel", HelpText.Cancel, () => _dialog.Cancel());

        _summary = UiBuilder.CreateSummary(_sidebar.transform);
    }
}
