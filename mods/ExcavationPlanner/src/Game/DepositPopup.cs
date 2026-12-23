using System;
using System.Collections.Generic;
using DepositDigger.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DepositDigger.Game
{
    /// <summary>View of the <see cref="PitDialog"/>, hosted inside the map frame, so it disappears together with the map.</summary>
    internal static class DepositPopup
    {
        // The map skips zooming and context menus while the cursor is over objects with this tag.
        private const string MapBlockerTag = "UI_MAP_TILE_BLOCKER";

        private const float Width = 540f;
        private const float RowHeight = 38f;

        /// <summary>An accidental double click must not confirm the deletion.</summary>
        private const float MinSecondsToConfirm = 0.5f;

        private static readonly Color PanelColor = new Color(0.08f, 0.09f, 0.11f, 0.97f);
        private static readonly Color ButtonColor = new Color(0.25f, 0.29f, 0.35f, 1f);
        private static readonly Color DeleteColor = new Color(0.55f, 0.18f, 0.15f, 1f);
        private static readonly Color MarkColor = new Color(0.16f, 0.45f, 0.27f, 1f);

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
        private static TMP_FontAsset font;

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
            if (hiddenInFrame == Time.frameCount)
            {
                return true;
            }
            return IsOverPopup() || IsOverMapBlocker();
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

        /// <summary>Same check as the map uses for zooming and its context menu.</summary>
        private static bool IsOverMapBlocker()
        {
            EventSystem events = EventSystem.current;
            if (events == null)
            {
                return false;
            }
            var hits = new List<RaycastResult>();
            events.RaycastAll(new PointerEventData(events) { position = Input.mousePosition }, hits);
            return hits.Exists(hit => hit.isValid && hit.gameObject.CompareTag(MapBlockerTag));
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

            TextMeshProUGUI mapText = map.GetComponentInChildren<TextMeshProUGUI>(true);
            font = mapText != null ? mapText.font : TMP_Settings.defaultFontAsset;

            RectTransform panel = CreateRect("DepositDiggerPopup", map.transform);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = new Vector2(Width, 0f);
            panel.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            panel.gameObject.AddComponent<Image>().color = PanelColor;
            panel.gameObject.tag = MapBlockerTag;
            AddVerticalLayout(panel, 20, 10f);
            panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            header = CreateText("Header", panel, 20f, TextAlignmentOptions.TopLeft);

            RectTransform settings = CreateRect("Settings", panel);
            AddVerticalLayout(settings, 0, 6f);
            controls = settings.gameObject;

            marginValue = CreateStepper(settings, "Blocks around the deposit", delta => dialog.ChangeMargin(delta));
            depthValue = CreateStepper(settings, "Extra depth", delta => dialog.ChangeExtraDepth(delta));

            RectTransform topRow = CreateRow(settings, "Dig");
            topValue = CreateButton(topRow, "", 216f, ButtonColor, () => dialog.ToggleDigToSurface());

            heightValue = CreateStepper(settings, "Height above the deposit", delta => dialog.ChangeHeightAboveDeposit(delta));
            heightRow = heightValue.transform.parent.gameObject;

            liquidsCheck = CreateCheckbox(settings, "Delete also removes liquids", () => dialog.ToggleDeleteLiquids());
            wallsCheck = CreateCheckbox(settings, "Keep liquids out with walls", () => dialog.ToggleLiquidWalls());
            wallsRow = wallsCheck.transform.parent.parent.gameObject;

            RectTransform actions = CreateRow(settings, null);
            CreateButton(actions, "Mark", 150f, MarkColor, () => dialog.Mark());
            CreateButton(actions, "Unmark", 150f, ButtonColor, () => dialog.Unmark());
            deleteLabel = CreateButton(actions, "", 150f, DeleteColor, OnDeleteClicked);

            summary = CreateText("Summary", panel, 17f, TextAlignmentOptions.TopLeft);

            RectTransform footer = CreateRow(panel, null);
            CreateButton(footer, "Close", 150f, ButtonColor, Hide);

            root = panel.gameObject;
            root.SetActive(false);
        }

        /// <summary>Creates a "label [-5] [-1] value [+1] [+5]" row and returns the value text.</summary>
        private static TextMeshProUGUI CreateStepper(Transform parent, string label, Action<int> onStep)
        {
            RectTransform row = CreateRow(parent, label);
            CreateButton(row, "-5", 36f, ButtonColor, () => onStep(-5));
            CreateButton(row, "-1", 36f, ButtonColor, () => onStep(-1));
            TextMeshProUGUI value = CreateText("Value", row, 18f, TextAlignmentOptions.Center);
            SetWidth(value.gameObject, 48f);
            CreateButton(row, "+1", 36f, ButtonColor, () => onStep(1));
            CreateButton(row, "+5", 36f, ButtonColor, () => onStep(5));
            return value;
        }

        /// <summary>Creates a "label [x]" row and returns the check mark, which is active if the box is checked.</summary>
        private static GameObject CreateCheckbox(Transform parent, string label, Action onClick)
        {
            RectTransform row = CreateRow(parent, label);
            Transform box = CreateButton(row, "", 36f, ButtonColor, onClick).transform.parent;
            RectTransform check = CreateRect("Check", box);
            check.anchorMin = Vector2.zero;
            check.anchorMax = Vector2.one;
            check.offsetMin = new Vector2(9f, 9f);
            check.offsetMax = new Vector2(-9f, -9f);
            Image image = check.gameObject.AddComponent<Image>();
            image.color = Color.white;
            image.raycastTarget = false;
            return check.gameObject;
        }

        private static RectTransform CreateRow(Transform parent, string label)
        {
            RectTransform row = CreateRect("Row", parent);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            var element = row.gameObject.AddComponent<LayoutElement>();
            element.minHeight = element.preferredHeight = RowHeight;

            if (label != null)
            {
                TextMeshProUGUI text = CreateText("Label", row, 17f, TextAlignmentOptions.Left);
                text.text = label;
                text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            }
            return row;
        }

        /// <summary>Creates a button and returns its label.</summary>
        private static TextMeshProUGUI CreateButton(Transform parent, string label, float width, Color color, Action onClick)
        {
            RectTransform rect = CreateRect("Button", parent);
            SetWidth(rect.gameObject, width);
            rect.gameObject.tag = MapBlockerTag;
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() =>
            {
                try
                {
                    onClick();
                    Render();
                }
                catch (Exception ex)
                {
                    // Not LogError: the game sends logged errors, including the savegame, to its developers.
                    Debug.LogWarning("[DepositDigger] Button '" + label + "' failed: " + ex);
                }
            });

            TextMeshProUGUI text = CreateText("Label", rect, 17f, TextAlignmentOptions.Center);
            text.text = label;
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
            return text;
        }

        private static void AddVerticalLayout(RectTransform rect, int padding, float spacing)
        {
            var layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(padding, padding, padding, padding);
            layout.spacing = spacing;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
        }

        private static void SetWidth(GameObject target, float width)
        {
            var element = target.AddComponent<LayoutElement>();
            element.minWidth = element.preferredWidth = width;
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            var gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.layer = parent.gameObject.layer;
            var rect = (RectTransform)gameObject.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static TextMeshProUGUI CreateText(string name, Transform parent, float size, TextAlignmentOptions alignment)
        {
            TextMeshProUGUI text = CreateRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = size;
            text.color = Color.white;
            text.alignment = alignment;
            text.raycastTarget = false;
            return text;
        }
    }
}
