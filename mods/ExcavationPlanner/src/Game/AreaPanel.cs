using ExcavationPlanner.Core;

using HarmonyLib;

using TMPro;

using UnityEngine;
using UnityEngine.UI;

namespace ExcavationPlanner.Game;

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

    private static GameObject s_openButton;
    private static GameObject s_panel;
    private static TextMeshProUGUI s_baselineValue;
    private static TextMeshProUGUI s_summary;
    private static TextMeshProUGUI s_deleteLabel;
    private static GameObject s_liquidsCheck;
    private static GameObject s_wallsCheck;
    private static ChunkHighlight s_highlight;
    private static AreaInput s_input;
    private static AreaDialog s_dialog;

    private static int s_closedInFrame = -1;

    public static bool IsOpen => s_panel != null && s_panel.activeSelf;

    /// <summary>True if clicks must not open deposits, including the click on "Close" itself.</summary>
    public static bool IsBlockingClicks => IsOpen || s_closedInFrame == Time.frameCount;

    /// <summary>The selection stays, so that the player can move closer to unloaded chunks.</summary>
    public static void OnMapOpening()
    {
        // The game creates a new map for every loaded world.
        if (s_panel == null)
        {
            CreateOrCleanUp(MapFrame.getInstance());
        }

        Close();
    }

    public static void Close()
    {
        if (IsOpen)
        {
            s_closedInFrame = Time.frameCount;
        }

        s_panel.SetActive(false);
        s_input.SetActive(false);
        s_openButton.SetActive(Game.IsResearchUnlocked);
    }

    public static void OnDragged(ChunkPos from, ChunkPos to, bool isRemoving)
    {
        if (isRemoving)
        {
            s_dialog.Remove(from, to);
        }
        else
        {
            s_dialog.Add(from, to);
        }

        Render();
    }

    public static void OnClicked(ChunkPos chunk)
    {
        s_dialog.Toggle(chunk);
        Render();
    }

    private static void Open()
    {
        DepositPopup.Hide();
        if (s_dialog == null)
        {
            s_dialog = new AreaDialog(Game, Settings);
        }
        else
        {
            s_dialog.Open();
        }

        s_openButton.SetActive(false);
        s_panel.transform.SetAsLastSibling();
        s_panel.SetActive(true);
        s_input.SetActive(true);
    }

    /// <summary>Runs after every click on a button.</summary>
    private static void Render()
    {
        if (s_dialog == null)
        {
            return;
        }

        s_baselineValue.text = s_dialog.BaselineY.ToString();
        s_summary.text = s_dialog.Summary;
        s_deleteLabel.text = s_dialog.DeleteLabel;
        s_deleteLabel.transform.parent.gameObject.SetActive(s_dialog.ShowDelete);
        ShowCheckbox(s_liquidsCheck, s_dialog.ShowDelete, s_dialog.DeleteLiquids);
        ShowCheckbox(s_wallsCheck, s_dialog.DeleteLiquids, s_dialog.BuildLiquidWalls);
        s_highlight.SetSelected(s_dialog.SelectedChunks);
    }

    private static void ShowCheckbox(GameObject check, bool isVisible, bool isChecked)
    {
        check.SetActive(isChecked);
        check.transform.parent.parent.gameObject.SetActive(isVisible);
    }

    private static void CreateOrCleanUp(MapFrame map)
    {
        try
        {
            Create(map);
        }
        catch
        {
            // Otherwise, every opening of the map would add another button.
            DestroyIfCreated(s_openButton);
            DestroyIfCreated(s_panel);
            DestroyIfCreated(s_highlight != null ? s_highlight.gameObject : null);
            DestroyIfCreated(s_input);
            s_panel = null;
            throw;
        }
    }

    private static void DestroyIfCreated(Object target)
    {
        if (target != null)
        {
            Object.Destroy(target);
        }
    }

    private static void Create(MapFrame map)
    {
        // The selection belongs to the previous world.
        s_dialog = null;
        var ui = new UiBuilder(map, Render);
        var bottomCenter = new Vector2(0.5f, 0f);

        var button = (RectTransform)ui.CreateButton(map.transform, "Select area", 150f, UiBuilder.ButtonColor, Open)
            .transform.parent;
        button.anchorMin = button.anchorMax = button.pivot = bottomCenter;
        button.sizeDelta = new Vector2(150f, 38f);
        button.anchoredPosition = new Vector2(0f, Offset);
        s_openButton = button.gameObject;
        s_openButton.GetComponent<LayoutElement>().ignoreLayout = true;

        RectTransform root = UiBuilder.CreatePanel("ExcavationPlannerArea", map, Width, bottomCenter);
        root.anchoredPosition = new Vector2(0f, Offset);
        s_panel = root.gameObject;
        s_baselineValue = ui.CreateStepper(root, "Baseline height (stays, all above is dug)", delta => s_dialog.ChangeBaseline(delta));
        s_liquidsCheck = ui.CreateCheckbox(root, "Delete also removes liquids", () => s_dialog.ToggleDeleteLiquids());
        s_wallsCheck = ui.CreateCheckbox(root, "Keep liquids out with walls", () => s_dialog.ToggleLiquidWalls());
        s_summary = ui.CreateText("Summary", root, 17f, TextAlignmentOptions.TopLeft);
        RectTransform actions = ui.CreateRow(root, null);
        ui.CreateButton(actions, "Mark", ButtonWidth, UiBuilder.MarkColor, () => s_dialog.Mark());
        ui.CreateButton(actions, "Unmark", ButtonWidth, UiBuilder.ButtonColor, () => s_dialog.Unmark());
        s_deleteLabel = ui.CreateDeleteButton(actions, 130f, () => s_dialog.Delete());
        ui.CreateButton(actions, "Clear", ButtonWidth, UiBuilder.ButtonColor, () => s_dialog.Clear());
        ui.CreateButton(actions, "Close", ButtonWidth, UiBuilder.ButtonColor, Close);

        s_highlight = ChunkHighlight.Create(map);
        s_input = AreaInput.Create(map.mapScrollManager, s_highlight);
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
