using System;
using C3.ModKit;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DepositDigger
{
    /// <summary>Popup hosted inside the map frame, so it disappears together with the map.</summary>
    internal static class DepositPopup
    {
        // The map skips zooming and context menus while the cursor is over objects with this tag.
        private const string MapBlockerTag = "UI_MAP_TILE_BLOCKER";

        private const float Width = 540f;
        private const float RowHeight = 38f;

        private static readonly Color PanelColor = new Color(0.08f, 0.09f, 0.11f, 0.97f);
        private static readonly Color ButtonColor = new Color(0.25f, 0.29f, 0.35f, 1f);
        private static readonly Color MarkColor = new Color(0.16f, 0.45f, 0.27f, 1f);

        private static GameObject root;
        private static GameObject controls;
        private static GameObject heightRow;
        private static TextMeshProUGUI header;
        private static TextMeshProUGUI marginValue;
        private static TextMeshProUGUI depthValue;
        private static TextMeshProUGUI topValue;
        private static TextMeshProUGUI heightValue;
        private static TextMeshProUGUI summary;
        private static TMP_FontAsset font;

        private static DepositInfo deposit;
        private static PitPlan plan;
        private static int hiddenInFrame = -1;

        public static void Show(DepositInfo info)
        {
            if (root == null)
            {
                Create(MapFrame.getInstance());
            }
            deposit = info;
            Refresh();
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

        /// <summary>True if a click at the cursor belongs to the popup, not to the map below it.</summary>
        public static bool IsBlockingPointer()
        {
            // The click on "Close" hides the popup before the map handles the same click.
            if (hiddenInFrame == Time.frameCount)
            {
                return true;
            }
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

        private static void Refresh(string status = null)
        {
            string hint = null;
            if (!deposit.IsReachable)
            {
                hint = $"This deposit is out of reach.\nMining force required: {deposit.RequiredMiningLevel}";
            }
            else if (!ExcavationResearch.IsUnlocked())
            {
                hint = $"Research <b>{ExcavationResearch.DisplayName}</b> to mark the terrain around ore patches and reservoirs for excavation.";
            }

            controls.SetActive(hint == null);
            if (hint != null)
            {
                plan = null;
                header.text = $"<b>{deposit.Name}</b>";
                summary.text = hint;
                return;
            }

            plan = PitPlan.Create(deposit);

            header.text = $"<b>{deposit.Name}</b>\n<size=80%>Size: {deposit.Size.x} x {deposit.Size.z}, "
                + $"height {deposit.Min.y} to {deposit.Max.y}"
                + (deposit.Remaining != null ? $", {deposit.Remaining}" : "") + "</size>";

            marginValue.text = PitSettings.Margin.ToString();
            depthValue.text = PitSettings.ExtraDepth(deposit).ToString();
            heightValue.text = PitSettings.HeightAboveOre.ToString();
            topValue.text = PitSettings.digToSurface.value ? "Up to the surface" : "Fixed height";
            heightRow.SetActive(!PitSettings.digToSurface.value);

            Vector3Int size = plan.Size;
            string text = $"Pit: {size.x} x {size.z}, height {plan.Min.y} to {plan.Max.y} ({size.y} layers)"
                + $"\nBlocks to dig: {plan.Terrain.DiggableBlocks:N0}";
            if (plan.Terrain.LoadedChunks < plan.Terrain.TotalChunks)
            {
                text += $"\n<color=#FFB347>Only {plan.Terrain.LoadedChunks} of {plan.Terrain.TotalChunks} chunks are loaded. "
                    + "The rest will be skipped, so move closer first.</color>";
            }
            if (status != null)
            {
                text += $"\n<color=#7CDB8A>{status}</color>";
            }
            summary.text = text;
        }

        private static void Send(bool mark)
        {
            if (plan == null)
            {
                return;
            }
            plan.Send(mark);
            Refresh(mark ? "Marked for excavation." : "Marks removed from this area.");
        }

        private static void Change(ModSetting<int> setting, int current, int delta, int min, int max)
        {
            setting.value = Mathf.Clamp(current + delta, min, max);
            Refresh();
        }

        private static void Create(MapFrame map)
        {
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

            marginValue = CreateStepper(settings, "Blocks around the deposit", delta =>
                Change(PitSettings.margin, PitSettings.Margin, delta, 0, PitSettings.MaxMargin));
            depthValue = CreateStepper(settings, "Extra depth", delta =>
                Change(PitSettings.ExtraDepthSetting(deposit), PitSettings.ExtraDepth(deposit), delta,
                    PitSettings.MinExtraDepth, PitSettings.MaxExtraDepth));

            RectTransform topRow = CreateRow(settings, "Dig");
            topValue = CreateButton(topRow, "", 216f, ButtonColor, () =>
            {
                PitSettings.digToSurface.value = !PitSettings.digToSurface.value;
                Refresh();
            });

            heightValue = CreateStepper(settings, "Height above the deposit", delta =>
                Change(PitSettings.heightAboveOre, PitSettings.HeightAboveOre, delta, 0, PitSettings.MaxHeightAboveOre));
            heightRow = heightValue.transform.parent.gameObject;

            RectTransform actions = CreateRow(settings, null);
            CreateButton(actions, "Mark", 150f, MarkColor, () => Send(true));
            CreateButton(actions, "Unmark", 150f, ButtonColor, () => Send(false));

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
