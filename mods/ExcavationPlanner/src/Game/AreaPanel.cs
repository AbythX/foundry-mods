using ExcavationPlanner.Core;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ExcavationPlanner.Game
{
    /// <summary>
    /// View of the <see cref="AreaDialog"/>: a button at the bottom of the map that opens a panel. While the panel is
    /// open, the mouse selects chunks.
    /// </summary>
    internal static class AreaPanel
    {
        private const float Width = 540f;
        private const float Offset = 12f;
        private const float ButtonWidth = 92f;

        private static readonly IGame Game = new GameAdapter();
        private static readonly IPitSettings Settings = new PitSettingsAdapter();

        private static GameObject openButton;
        private static GameObject panel;
        private static TextMeshProUGUI baselineValue;
        private static TextMeshProUGUI summary;
        private static TextMeshProUGUI deleteLabel;
        private static GameObject liquidsCheck;
        private static GameObject wallsCheck;
        private static ChunkHighlight highlight;
        private static AreaInput input;
        private static AreaDialog dialog;

        private static int closedInFrame = -1;

        public static bool IsOpen => panel != null && panel.activeSelf;

        /// <summary>True if clicks must not open deposits, including the click on "Close" itself.</summary>
        public static bool IsBlockingClicks => IsOpen || closedInFrame == Time.frameCount;

        /// <summary>The selection stays, so that the player can move closer to unloaded chunks.</summary>
        public static void OnMapOpening()
        {
            // The game creates a new map for every loaded world.
            if (panel == null)
            {
                Create(MapFrame.getInstance());
            }
            Close();
        }

        public static void Close()
        {
            if (IsOpen)
            {
                closedInFrame = Time.frameCount;
            }
            panel.SetActive(false);
            input.SetActive(false);
            openButton.SetActive(Game.IsResearchUnlocked);
        }

        public static void OnDragged(ChunkPos from, ChunkPos to, bool isRemoving)
        {
            if (isRemoving)
            {
                dialog.Remove(from, to);
            }
            else
            {
                dialog.Add(from, to);
            }
            Render();
        }

        public static void OnClicked(ChunkPos chunk)
        {
            dialog.Toggle(chunk);
            Render();
        }

        private static void Open()
        {
            DepositPopup.Hide();
            if (dialog == null)
            {
                dialog = new AreaDialog(Game, Settings);
            }
            else
            {
                dialog.Open();
            }
            openButton.SetActive(false);
            panel.transform.SetAsLastSibling();
            panel.SetActive(true);
            input.SetActive(true);
        }

        /// <summary>Runs after every click on a button.</summary>
        private static void Render()
        {
            if (dialog == null)
            {
                return;
            }
            baselineValue.text = dialog.BaselineY.ToString();
            summary.text = dialog.Summary;
            deleteLabel.text = dialog.DeleteLabel;
            deleteLabel.transform.parent.gameObject.SetActive(dialog.ShowDelete);
            ShowCheckbox(liquidsCheck, dialog.ShowDelete, dialog.DeleteLiquids);
            ShowCheckbox(wallsCheck, dialog.DeleteLiquids, dialog.BuildLiquidWalls);
            highlight.SetSelected(dialog.SelectedChunks);
        }

        private static void ShowCheckbox(GameObject check, bool isVisible, bool isChecked)
        {
            check.SetActive(isChecked);
            check.transform.parent.parent.gameObject.SetActive(isVisible);
        }

        private static void Create(MapFrame map)
        {
            // The selection belongs to the previous world.
            dialog = null;
            var ui = new UiBuilder(map, Render);
            var bottomCenter = new Vector2(0.5f, 0f);

            var button = (RectTransform)ui.CreateButton(map.transform, "Select area", 150f, UiBuilder.ButtonColor, Open)
                .transform.parent;
            button.anchorMin = button.anchorMax = button.pivot = bottomCenter;
            button.sizeDelta = new Vector2(150f, 38f);
            button.anchoredPosition = new Vector2(0f, Offset);
            openButton = button.gameObject;
            openButton.GetComponent<LayoutElement>().ignoreLayout = true;

            RectTransform root = UiBuilder.CreatePanel("ExcavationPlannerArea", map, Width, bottomCenter);
            root.anchoredPosition = new Vector2(0f, Offset);
            baselineValue = ui.CreateStepper(root, "Baseline height (stays, all above is dug)", delta => dialog.ChangeBaseline(delta));
            liquidsCheck = ui.CreateCheckbox(root, "Delete also removes liquids", () => dialog.ToggleDeleteLiquids());
            wallsCheck = ui.CreateCheckbox(root, "Keep liquids out with walls", () => dialog.ToggleLiquidWalls());
            summary = ui.CreateText("Summary", root, 17f, TextAlignmentOptions.TopLeft);
            RectTransform actions = ui.CreateRow(root, null);
            ui.CreateButton(actions, "Mark", ButtonWidth, UiBuilder.MarkColor, () => dialog.Mark());
            ui.CreateButton(actions, "Unmark", ButtonWidth, UiBuilder.ButtonColor, () => dialog.Unmark());
            deleteLabel = ui.CreateDeleteButton(actions, 130f, () => dialog.Delete());
            ui.CreateButton(actions, "Clear", ButtonWidth, UiBuilder.ButtonColor, () => dialog.Clear());
            ui.CreateButton(actions, "Close", ButtonWidth, UiBuilder.ButtonColor, Close);

            highlight = ChunkHighlight.Create(map);
            input = AreaInput.Create(map.mapScrollManager, highlight);
            // Last, because it tells that everything was created.
            panel = root.gameObject;
        }
    }

    /// <summary>Otherwise, moving the map with the right mouse button opens the waypoint menu every time.</summary>
    [HarmonyPatch(typeof(RightClickContextMenu), nameof(RightClickContextMenu.PresentContextMenu))]
    internal static class MapContextMenuPatch
    {
        private static bool Prefix(GameObject relatedGameobject)
        {
            MapFrame map = MapFrame.getInstance();
            return !AreaPanel.IsOpen || map == null || relatedGameobject != map.gameObject;
        }
    }
}
