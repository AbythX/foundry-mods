using System;

using ExcavationPlanner.Core;

using TMPro;

using UnityEngine;
using UnityEngine.UI;

namespace ExcavationPlanner.Game;

/// <summary>View of the <see cref="PitDialog"/>, hosted inside the map frame, so it disappears together with the map.</summary>
internal sealed class DepositPopup
{
    private const float Width = 540f;

    private GameObject _root;
    private GameObject _controls;
    private GameObject _heightRow;
    private TextMeshProUGUI _header;
    private TextMeshProUGUI _marginValue;
    private TextMeshProUGUI _depthValue;
    private TextMeshProUGUI _topValue;
    private TextMeshProUGUI _heightValue;
    private TextMeshProUGUI _deleteLabel;
    private GameObject _deleteButton;
    private GameObject _liquidsCheck;
    private GameObject _liquidsRow;
    private GameObject _wallsCheck;
    private GameObject _wallsRow;
    private TextMeshProUGUI _summary;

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
            UiBuilder.DestroyIfCreated(_root);
            throw;
        }
    }

    public void Show(Deposit deposit)
    {
        _dialog = new PitDialog(ModServices.Game, ModServices.Settings, _memory, deposit);
        Render();
        _root.transform.SetAsLastSibling();
        _root.SetActive(true);
    }

    public void Hide()
    {
        if (_root != null && _root.activeSelf)
        {
            _root.SetActive(false);
            _hiddenInFrame = Time.frameCount;
        }
    }

    /// <summary>True if a click at the cursor belongs to the popup, including the click on "Close" that hides it.</summary>
    public bool IsBlockingPointer() => _hiddenInFrame == Time.frameCount || IsOverPopup();

    private bool IsOverPopup()
    {
        if (_root == null || !_root.activeInHierarchy)
        {
            return false;
        }

        Canvas canvas = _root.GetComponentInParent<Canvas>();
        Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;
        return RectTransformUtility.RectangleContainsScreenPoint(
            (RectTransform)_root.transform, Input.mousePosition, camera);
    }

    private void Render()
    {
        PitDialog.ViewContent content = _dialog.Content;
        _header.text = content.Header;
        _summary.text = content.Summary;
        _controls.SetActive(content.ShowControls);
        if (content.ShowControls)
        {
            _marginValue.text = content.Margin.ToString();
            _depthValue.text = content.ExtraDepth.ToString();
            _topValue.text = content.TopLabel;
            _heightValue.text = content.HeightAboveDeposit.ToString();
            _heightRow.SetActive(content.ShowHeight);
            _liquidsCheck.SetActive(content.DeleteLiquids);
            _deleteButton.SetActive(content.ShowDelete);
            _liquidsRow.SetActive(content.ShowDelete);
            _wallsRow.SetActive(content.ShowDelete && content.DeleteLiquids);
            _wallsCheck.SetActive(content.BuildLiquidWalls);
            _deleteLabel.text = content.DeleteLabel;
        }
    }

    private void Create(MapFrame map)
    {
        var ui = new UiBuilder(map, Render);
        RectTransform panel = UiBuilder.CreatePanel("ExcavationPlannerPopup", map, Width, new Vector2(0.5f, 0.5f));
        _root = panel.gameObject;

        _header = ui.CreateText("Header", panel, 20f, TextAlignmentOptions.TopLeft);

        RectTransform settings = UiBuilder.CreateRect("Settings", panel);
        UiBuilder.AddVerticalLayout(settings, 0, 6f);
        _controls = settings.gameObject;

        _marginValue = ui.CreateStepper(settings, "Blocks around the deposit", delta => _dialog.ChangeMargin(delta));
        _depthValue = ui.CreateStepper(settings, "Extra depth", delta => _dialog.ChangeExtraDepth(delta));

        RectTransform topRow = ui.CreateRow(settings, "Dig");
        _topValue = ui.CreateButton(topRow, "", 216f, UiBuilder.ButtonColor, () => _dialog.ToggleDigToSurface());

        _heightValue = ui.CreateStepper(settings, "Height above the deposit", delta => _dialog.ChangeHeightAboveDeposit(delta));
        _heightRow = _heightValue.transform.parent.gameObject;

        _liquidsCheck = ui.CreateCheckbox(settings, "Delete also removes liquids", () => _dialog.ToggleDeleteLiquids());
        _liquidsRow = _liquidsCheck.transform.parent.parent.gameObject;
        _wallsCheck = ui.CreateCheckbox(settings, "Keep liquids out with walls", () => _dialog.ToggleLiquidWalls());
        _wallsRow = _wallsCheck.transform.parent.parent.gameObject;

        RectTransform actions = ui.CreateRow(settings, null);
        ui.CreateButton(actions, "Mark", 150f, UiBuilder.MarkColor, () => _dialog.Mark());
        ui.CreateButton(actions, "Unmark", 150f, UiBuilder.ButtonColor, () => _dialog.Unmark());
        _deleteLabel = ui.CreateDeleteButton(actions, 150f, () => _dialog.Delete());
        _deleteButton = _deleteLabel.transform.parent.gameObject;

        _summary = ui.CreateText("Summary", panel, 17f, TextAlignmentOptions.TopLeft);

        RectTransform footer = ui.CreateRow(panel, null);
        ui.CreateButton(footer, "Close", 150f, UiBuilder.ButtonColor, Hide);

        _root.SetActive(false);
    }
}
