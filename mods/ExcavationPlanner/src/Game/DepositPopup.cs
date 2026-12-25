using System;
using ExcavationPlanner.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ExcavationPlanner.Game
{
    /// <summary>View of the <see cref="PitDialog"/>, hosted inside the map frame, so it disappears together with the map.</summary>
    internal static class DepositPopup
    {
        private const float Width = 540f;

        /// <summary>An accidental double click must not confirm the deletion.</summary>
        private const float MinSecondsToConfirm = 0.5f;

        private static readonly Color DeleteColor = new Color(0.55f, 0.18f, 0.15f, 1f);

        private static GameObject root;
        private static GameObject controls;
        private static GameObject heightRow;
        private static TextMeshProUGUI header;
        private static TextMeshProUGUI marginValue;
        private static TextMeshProUGUI depthValue;
        private static TextMeshProUGUI topValue;
        private static TextMeshProUGUI heightValue;
        private static TextMeshProUGUI deleteLabel;
        private static GameObject liquidsCheck;
        private static GameObject wallsCheck;
        private static GameObject wallsRow;
        private static TextMeshProUGUI summary;

        private static readonly IGame Game = new GameAdapter();
        private static readonly IPitSettings Settings = new PitSettingsAdapter();
        private static MarkMemory memory;
        private static PitDialog dialog;
        private static int hiddenInFrame = -1;
        private static float lastDeleteClick = float.MinValue;

        public static void Show(Deposit deposit)
        {
            if (root == null)
            {
                Create(MapFrame.getInstance());
            }
            dialog = new PitDialog(Game, Settings, memory, deposit);
            Render();
            root.transform.SetAsLastSibling();
            root.SetActive(true);
        }

        public static void Hide()
        {
            if (root != null && root.activeSelf)
            {
                root.SetActive(false);
                hiddenInFrame = Time.frameCount;
            }
        }

        /// <summary>True if a click at the cursor belongs to the popup or other UI, not to the map below it.</summary>
        public static bool IsBlockingPointer()
        {
            // The click on "Close" hides the popup before the map handles the same click.
            if (hiddenInFrame == Time.frameCount || AreaPanel.IsBlockingClicks)
            {
                return true;
            }
            return IsOverPopup() || UiBuilder.IsOverMapBlocker(Input.mousePosition);
        }

        private static bool IsOverPopup()
        {
            if (root == null || !root.activeInHierarchy)
            {
                return false;
            }
            Canvas canvas = root.GetComponentInParent<Canvas>();
            Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? canvas.worldCamera
                : null;
            return RectTransformUtility.RectangleContainsScreenPoint(
                (RectTransform)root.transform, Input.mousePosition, camera);
        }

        private static void Render()
        {
            PitDialog.ViewContent content = dialog.Content;
            header.text = content.Header;
            summary.text = content.Summary;
            controls.SetActive(content.ShowControls);
            if (content.ShowControls)
            {
                marginValue.text = content.Margin.ToString();
                depthValue.text = content.ExtraDepth.ToString();
                topValue.text = content.TopLabel;
                heightValue.text = content.HeightAboveDeposit.ToString();
                heightRow.SetActive(content.ShowHeight);
                liquidsCheck.SetActive(content.DeleteLiquids);
                wallsRow.SetActive(content.DeleteLiquids);
                wallsCheck.SetActive(content.BuildLiquidWalls);
                deleteLabel.text = content.DeleteLabel;
            }
        }

        private static void OnDeleteClicked()
        {
            bool isDoubleClick = Time.unscaledTime - lastDeleteClick < MinSecondsToConfirm;
            lastDeleteClick = Time.unscaledTime;
            if (!isDoubleClick)
            {
                dialog.Delete();
            }
        }

        private static void Create(MapFrame map)
        {
            // The game creates a new map for every loaded world. Marks of the previous one may not exist in it.
            memory = new MarkMemory();

            var ui = new UiBuilder(map, Render);
            RectTransform panel = UiBuilder.CreatePanel("ExcavationPlannerPopup", map, Width, new Vector2(0.5f, 0.5f));

            header = ui.CreateText("Header", panel, 20f, TextAlignmentOptions.TopLeft);

            RectTransform settings = UiBuilder.CreateRect("Settings", panel);
            UiBuilder.AddVerticalLayout(settings, 0, 6f);
            controls = settings.gameObject;

            marginValue = ui.CreateStepper(settings, "Blocks around the deposit", delta => dialog.ChangeMargin(delta));
            depthValue = ui.CreateStepper(settings, "Extra depth", delta => dialog.ChangeExtraDepth(delta));

            RectTransform topRow = ui.CreateRow(settings, "Dig");
            topValue = ui.CreateButton(topRow, "", 216f, UiBuilder.ButtonColor, () => dialog.ToggleDigToSurface());

            heightValue = ui.CreateStepper(settings, "Height above the deposit", delta => dialog.ChangeHeightAboveDeposit(delta));
            heightRow = heightValue.transform.parent.gameObject;

            liquidsCheck = ui.CreateCheckbox(settings, "Delete also removes liquids", () => dialog.ToggleDeleteLiquids());
            wallsCheck = ui.CreateCheckbox(settings, "Keep liquids out with walls", () => dialog.ToggleLiquidWalls());
            wallsRow = wallsCheck.transform.parent.parent.gameObject;

            RectTransform actions = ui.CreateRow(settings, null);
            ui.CreateButton(actions, "Mark", 150f, UiBuilder.MarkColor, () => dialog.Mark());
            ui.CreateButton(actions, "Unmark", 150f, UiBuilder.ButtonColor, () => dialog.Unmark());
            deleteLabel = ui.CreateButton(actions, "", 150f, DeleteColor, OnDeleteClicked);

            summary = ui.CreateText("Summary", panel, 17f, TextAlignmentOptions.TopLeft);

            RectTransform footer = ui.CreateRow(panel, null);
            ui.CreateButton(footer, "Close", 150f, UiBuilder.ButtonColor, Hide);

            root = panel.gameObject;
            root.SetActive(false);
        }
    }
}
