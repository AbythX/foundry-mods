using System;

using ExcavationPlanner.Core;

using TMPro;

using UnityEngine;
using UnityEngine.UI;

namespace ExcavationPlanner.Game;

/// <summary>View of the <see cref="PitDialog"/>, hosted inside the map frame, so it disappears together with the map.</summary>
internal static class DepositPopup
{
    private const float Width = 540f;

    private static GameObject s_root;
    private static GameObject s_controls;
    private static GameObject s_heightRow;
    private static TextMeshProUGUI s_header;
    private static TextMeshProUGUI s_marginValue;
    private static TextMeshProUGUI s_depthValue;
    private static TextMeshProUGUI s_topValue;
    private static TextMeshProUGUI s_heightValue;
    private static TextMeshProUGUI s_deleteLabel;
    private static GameObject s_deleteButton;
    private static GameObject s_liquidsCheck;
    private static GameObject s_liquidsRow;
    private static GameObject s_wallsCheck;
    private static GameObject s_wallsRow;
    private static TextMeshProUGUI s_summary;

    private static readonly IGame Game = new GameAdapter();
    private static readonly IPitSettings Settings = new PitSettingsAdapter();
    private static MarkMemory s_memory;
    private static PitDialog s_dialog;
    private static int s_hiddenInFrame = -1;

    public static void Show(Deposit deposit)
    {
        if (s_root == null)
        {
            Create(MapFrame.getInstance());
        }

        s_dialog = new PitDialog(Game, Settings, s_memory, deposit);
        Render();
        s_root.transform.SetAsLastSibling();
        s_root.SetActive(true);
    }

    public static void Hide()
    {
        if (s_root != null && s_root.activeSelf)
        {
            s_root.SetActive(false);
            s_hiddenInFrame = Time.frameCount;
        }
    }

    /// <summary>True if a click at the cursor belongs to the popup or other UI, not to the map below it.</summary>
    public static bool IsBlockingPointer()
    {
        // The click on "Close" hides the popup before the map handles the same click.
        if (s_hiddenInFrame == Time.frameCount || AreaPanel.IsBlockingClicks)
        {
            return true;
        }

        return IsOverPopup() || UiBuilder.IsOverMapBlocker(Input.mousePosition);
    }

    private static bool IsOverPopup()
    {
        if (s_root == null || !s_root.activeInHierarchy)
        {
            return false;
        }

        Canvas canvas = s_root.GetComponentInParent<Canvas>();
        Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;
        return RectTransformUtility.RectangleContainsScreenPoint(
            (RectTransform)s_root.transform, Input.mousePosition, camera);
    }

    private static void Render()
    {
        PitDialog.ViewContent content = s_dialog.Content;
        s_header.text = content.Header;
        s_summary.text = content.Summary;
        s_controls.SetActive(content.ShowControls);
        if (content.ShowControls)
        {
            s_marginValue.text = content.Margin.ToString();
            s_depthValue.text = content.ExtraDepth.ToString();
            s_topValue.text = content.TopLabel;
            s_heightValue.text = content.HeightAboveDeposit.ToString();
            s_heightRow.SetActive(content.ShowHeight);
            s_liquidsCheck.SetActive(content.DeleteLiquids);
            s_deleteButton.SetActive(content.ShowDelete);
            s_liquidsRow.SetActive(content.ShowDelete);
            s_wallsRow.SetActive(content.ShowDelete && content.DeleteLiquids);
            s_wallsCheck.SetActive(content.BuildLiquidWalls);
            s_deleteLabel.text = content.DeleteLabel;
        }
    }

    private static void Create(MapFrame map)
    {
        // The game creates a new map for every loaded world. Marks of the previous one may not exist in it.
        s_memory = new MarkMemory();

        var ui = new UiBuilder(map, Render);
        RectTransform panel = UiBuilder.CreatePanel("ExcavationPlannerPopup", map, Width, new Vector2(0.5f, 0.5f));

        s_header = ui.CreateText("Header", panel, 20f, TextAlignmentOptions.TopLeft);

        RectTransform settings = UiBuilder.CreateRect("Settings", panel);
        UiBuilder.AddVerticalLayout(settings, 0, 6f);
        s_controls = settings.gameObject;

        s_marginValue = ui.CreateStepper(settings, "Blocks around the deposit", delta => s_dialog.ChangeMargin(delta));
        s_depthValue = ui.CreateStepper(settings, "Extra depth", delta => s_dialog.ChangeExtraDepth(delta));

        RectTransform topRow = ui.CreateRow(settings, "Dig");
        s_topValue = ui.CreateButton(topRow, "", 216f, UiBuilder.ButtonColor, () => s_dialog.ToggleDigToSurface());

        s_heightValue = ui.CreateStepper(settings, "Height above the deposit", delta => s_dialog.ChangeHeightAboveDeposit(delta));
        s_heightRow = s_heightValue.transform.parent.gameObject;

        s_liquidsCheck = ui.CreateCheckbox(settings, "Delete also removes liquids", () => s_dialog.ToggleDeleteLiquids());
        s_liquidsRow = s_liquidsCheck.transform.parent.parent.gameObject;
        s_wallsCheck = ui.CreateCheckbox(settings, "Keep liquids out with walls", () => s_dialog.ToggleLiquidWalls());
        s_wallsRow = s_wallsCheck.transform.parent.parent.gameObject;

        RectTransform actions = ui.CreateRow(settings, null);
        ui.CreateButton(actions, "Mark", 150f, UiBuilder.MarkColor, () => s_dialog.Mark());
        ui.CreateButton(actions, "Unmark", 150f, UiBuilder.ButtonColor, () => s_dialog.Unmark());
        s_deleteLabel = ui.CreateDeleteButton(actions, 150f, () => s_dialog.Delete());
        s_deleteButton = s_deleteLabel.transform.parent.gameObject;

        s_summary = ui.CreateText("Summary", panel, 17f, TextAlignmentOptions.TopLeft);

        RectTransform footer = ui.CreateRow(panel, null);
        ui.CreateButton(footer, "Close", 150f, UiBuilder.ButtonColor, Hide);

        s_root = panel.gameObject;
        s_root.SetActive(false);
    }
}
