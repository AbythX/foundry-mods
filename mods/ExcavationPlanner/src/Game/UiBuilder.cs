using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ExcavationPlanner.Game
{
    /// <summary>Creates the controls for panels on the map.</summary>
    internal sealed class UiBuilder
    {
        /// <summary>The map skips zooming and context menus while the cursor is over objects with this tag.</summary>
        public const string MapBlockerTag = "UI_MAP_TILE_BLOCKER";

        private const float RowHeight = 38f;

        public static readonly Color ButtonColor = new Color(0.25f, 0.29f, 0.35f, 1f);
        public static readonly Color MarkColor = new Color(0.16f, 0.45f, 0.27f, 1f);
        private static readonly Color PanelColor = new Color(0.08f, 0.09f, 0.11f, 0.97f);

        private static readonly Color DeleteColor = new Color(0.55f, 0.18f, 0.15f, 1f);

        /// <summary>An accidental double click must not confirm a deletion.</summary>
        private const float MinSecondsToConfirm = 0.5f;

        private readonly TMP_FontAsset font;
        private readonly Action onClicked;

        /// <param name="onClicked">Runs after every click on a button, to show the new state.</param>
        public UiBuilder(MapFrame map, Action onClicked)
        {
            TextMeshProUGUI mapText = map.GetComponentInChildren<TextMeshProUGUI>(true);
            font = mapText != null ? mapText.font : TMP_Settings.defaultFontAsset;
            this.onClicked = onClicked;
        }

        /// <summary>Creates a panel that grows with its content. The anchor is also the pivot.</summary>
        public static RectTransform CreatePanel(string name, MapFrame map, float width, Vector2 anchor)
        {
            RectTransform panel = CreateRect(name, map.transform);
            panel.anchorMin = panel.anchorMax = panel.pivot = anchor;
            panel.sizeDelta = new Vector2(width, 0f);
            panel.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            panel.gameObject.AddComponent<Image>().color = PanelColor;
            panel.gameObject.tag = MapBlockerTag;
            AddVerticalLayout(panel, 20, 10f);
            panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return panel;
        }

        /// <summary>Same check as the map uses for zooming and its context menu.</summary>
        public static bool IsOverMapBlocker(Vector2 screenPosition)
        {
            EventSystem events = EventSystem.current;
            if (events == null)
            {
                return false;
            }
            var hits = new List<RaycastResult>();
            events.RaycastAll(new PointerEventData(events) { position = screenPosition }, hits);
            return hits.Exists(hit => hit.isValid && hit.gameObject.CompareTag(MapBlockerTag));
        }

        /// <summary>Creates a "label [-5] [-1] value [+1] [+5]" row and returns the value text.</summary>
        public TextMeshProUGUI CreateStepper(Transform parent, string label, Action<int> onStep)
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
        public GameObject CreateCheckbox(Transform parent, string label, Action onClick)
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

        public RectTransform CreateRow(Transform parent, string label)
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

        /// <summary>Creates a button that ignores double clicks, and returns its label.</summary>
        public TextMeshProUGUI CreateDeleteButton(Transform parent, float width, Action onClick)
        {
            float lastClick = float.MinValue;
            return CreateButton(parent, "", width, DeleteColor, () =>
            {
                bool isDoubleClick = Time.unscaledTime - lastClick < MinSecondsToConfirm;
                lastClick = Time.unscaledTime;
                if (!isDoubleClick)
                {
                    onClick();
                }
            });
        }

        /// <summary>Creates a button and returns its label.</summary>
        public TextMeshProUGUI CreateButton(Transform parent, string label, float width, Color color, Action onClick)
        {
            RectTransform rect = CreateRect("Button", parent);
            SetWidth(rect.gameObject, width);
            rect.gameObject.tag = MapBlockerTag;
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => Safely.Run("Button '" + label + "'", () =>
            {
                onClick();
                onClicked();
            }));

            TextMeshProUGUI text = CreateText("Label", rect, 17f, TextAlignmentOptions.Center);
            text.text = label;
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
            return text;
        }

        public static void AddVerticalLayout(RectTransform rect, int padding, float spacing)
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

        public static RectTransform CreateRect(string name, Transform parent)
        {
            var gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.layer = parent.gameObject.layer;
            var rect = (RectTransform)gameObject.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        public TextMeshProUGUI CreateText(string name, Transform parent, float size, TextAlignmentOptions alignment)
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
