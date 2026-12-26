using System;
using System.Collections.Generic;

using TMPro;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

using Object = UnityEngine.Object;

namespace ExcavationPlanner.Game.Ui;

/// <summary>
/// Creates the controls for panels on the map from the prefabs of the game, so that they look, sound and react the same.
/// </summary>
internal sealed class UiBuilder
{
    public const string ButtonPrefab = "UI/UISystem/UIButton";
    public const string CheckboxPrefab = "UI/UISystem/UIToggle_Checkmark";
    public const string HeaderBarPrefab = "UI/UISystem/HeaderBar";
    public const string InputPrefab = "UI/UISystem/UIInputField";
    public const string TextPrefab = "UI/UISystem/UIText";

    /// <summary>The map skips zooming and context menus while the cursor is over objects with this tag.</summary>
    private const string MapBlockerTag = "UI_MAP_TILE_BLOCKER";

    private const float ControlSpacing = 5f;
    private const float LabelSize = 18f;
    private const float SmallTextSize = 16f;
    private const float SmallestTextSize = 12f;
    private const float StepButtonWidth = 42f;
    private const float ValueWidth = 64f;

    /// <summary>An accidental double click must not confirm anything.</summary>
    private const float MinSecondsToConfirm = 0.5f;

    private readonly Action _onClicked;

    /// <param name="onClicked">Runs after every click on a control and every typed value, to show the new state.</param>
    public UiBuilder(Action onClicked)
    {
        _onClicked = onClicked;
    }

    /// <summary>For cleaning up after an error, so also accepts null.</summary>
    public static void DestroyIfCreated(Object target)
    {
        if (target != null)
        {
            Object.Destroy(target);
        }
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

    /// <summary>The header bar of the game's windows, with the close icon at the right.</summary>
    public static UIHeaderBar CreateHeaderBar(Transform parent, Action onClose)
    {
        UIHeaderBar header = Create<UIHeaderBar>(HeaderBarPrefab, parent);
        header.uiButton_close.onClick = new Button.ButtonClickedEvent();
        header.uiButton_close.onClick.AddListener(() => onClose());
        return header;
    }

    /// <summary>
    /// Adds a button below "Resource Information" and "Train Overview" at the top right of the map, by copying one.
    /// </summary>
    public UIButton CreateMapButton(MapFrame map, string label, string tooltip, Action onClick)
    {
        GameObject original = map.button_whereOre;
        UIButton button = Object.Instantiate(original, original.transform.parent, false).GetComponent<UIButton>();
        button.name = "ExcavationPlannerButton";
        button.useStaticPOT = false;
        button.transform.SetAsLastSibling();
        SetUpButton(button, label, onClick);
        AddTooltip(button.gameObject, tooltip);
        return button;
    }

    /// <summary>Creates a "label [-5] [-1] value [+1] [+5]" row and returns the value text.</summary>
    public UIText CreateStepper(Transform parent, string label, string tooltip, Action<int> onStep)
    {
        RectTransform row = CreateRow(parent, label, tooltip);
        CreateStepButtons(row, onStep, -5, -1);
        UIText value = CreateText("Value", row, LabelSize, TextAlignmentOptions.Center);
        SetWidth(value.gameObject, ValueWidth);
        CreateStepButtons(row, onStep, 1, 5);
        return value;
    }

    /// <summary>Same as <see cref="CreateStepper"/>, but the player can also type the value.</summary>
    public TMP_InputField CreateInputStepper(
        Transform parent, string label, string tooltip, Action<int> onStep, Action<int> onEntered)
    {
        RectTransform row = CreateRow(parent, label, tooltip);
        CreateStepButtons(row, onStep, -5, -1);
        TMP_InputField input = CreateNumberInput(row, onEntered);
        CreateStepButtons(row, onStep, 1, 5);
        return input;
    }

    /// <summary>Creates a "[x] label" row.</summary>
    public Toggle CreateCheckbox(Transform parent, string label, string tooltip, Action onClick)
    {
        RectTransform row = CreateRow(parent, null, tooltip);
        UIToggle checkbox = Create<UIToggle>(CheckboxPrefab, row);
        checkbox.style = UIToggle.UIToggleStyles.TextSize;
        checkbox.applyStyle();
        checkbox.toggle.onValueChanged.AddListener(_ => RunClick(label, onClick));
        CreateLabel(row, label);
        return checkbox.toggle;
    }

    /// <summary>
    /// Creates a row for controls, with an optional label at the left. The tooltip shows for everything in the row.
    /// </summary>
    public RectTransform CreateRow(Transform parent, string label = null, string tooltip = null)
    {
        RectTransform row = CreateRect("Row", parent);
        var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = ControlSpacing;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        if (label != null)
        {
            CreateLabel(row, label);
        }

        if (tooltip != null)
        {
            AddTooltip(row.gameObject, tooltip);
        }

        return row;
    }

    /// <summary>Creates a button that needs a second click to confirm, and ignores double clicks.</summary>
    public UIButton CreateConfirmButton(Transform parent, string tooltip, Action onClick)
    {
        float lastClick = float.MinValue;
        return CreateButton(parent, "", tooltip, () =>
        {
            if (Time.realtimeSinceStartup - lastClick < MinSecondsToConfirm)
            {
                return; // Does not restart the wait, or fast clicks would never get through.
            }

            onClick();

            // Afterwards, because counting the blocks of a large area can take longer than a double click.
            lastClick = Time.realtimeSinceStartup;
        });
    }

    /// <summary>Creates a button. All buttons of a row share the space equally.</summary>
    public UIButton CreateButton(Transform parent, string label, string tooltip, Action onClick)
    {
        UIButton button = CreateButton(parent, label, onClick, width: null);
        AddTooltip(button.gameObject, tooltip);
        return button;
    }

    private UIButton CreateButton(Transform parent, string label, Action onClick, float? width)
    {
        UIButton button = Create<UIButton>(ButtonPrefab, parent);
        button.layoutElement.minWidth = button.layoutElement.preferredWidth = width ?? 0f;
        button.layoutElement.flexibleWidth = width == null ? 1f : 0f;
        SetUpButton(button, label, onClick);
        return button;
    }

    public static UIText CreateText(string name, Transform parent, float size, TextAlignmentOptions alignment)
    {
        UIText text = Create<UIText>(TextPrefab, parent);
        text.name = name;
        text.tmp.fontSize = size;
        text.tmp.alignment = alignment;
        text.setText("");
        text.setRaycastTarget(false);
        return text;
    }

    /// <summary>Creates a small text that is as high as its content.</summary>
    public static UIText CreateDetails(Transform parent) =>
        CreateText("Details", parent, SmallTextSize, TextAlignmentOptions.Top);

    /// <summary>Creates a text that fills the rest of the panel, and shrinks if there are many warnings.</summary>
    public static UIText CreateSummary(Transform parent)
    {
        UIText text = CreateText("Summary", parent, SmallTextSize, TextAlignmentOptions.TopLeft);
        text.tmp.enableAutoSizing = true;
        text.tmp.fontSizeMin = SmallestTextSize;
        text.tmp.fontSizeMax = SmallTextSize;
        var element = text.gameObject.AddComponent<LayoutElement>();
        element.minHeight = element.preferredHeight = 0f;
        element.flexibleHeight = 1f;
        return text;
    }

    public static void AddVerticalLayout(RectTransform rect, float spacing)
    {
        var layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = spacing;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
    }

    public static RectTransform CreateRect(string name, Transform parent)
    {
        var gameObject = new GameObject(name, typeof(RectTransform));
        gameObject.layer = parent.gameObject.layer;
        var rect = (RectTransform)gameObject.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    private static T Create<T>(string prefabPath, Transform parent) where T : Component
    {
        GameObject prefab = Resources.Load<GameObject>(prefabPath);
        if (prefab == null)
        {
            throw new InvalidOperationException("The game has no prefab '" + prefabPath + "'.");
        }

        return Object.Instantiate(prefab, parent, false).GetComponent<T>();
    }

    /// <summary>Changes the tooltip of the row that contains the control.</summary>
    public static void SetRowTooltip(Component control, string tooltip) =>
        control.transform.parent.GetComponent<TooltipTrigger>().modifyTooltipText(tooltip);

    private static void AddTooltip(GameObject target, string tooltip) =>
        target.AddComponent<TooltipTrigger>().tooltipText = tooltip;

    private static UIText CreateLabel(Transform row, string label)
    {
        UIText text = CreateText("Label", row, LabelSize, TextAlignmentOptions.Left);
        text.setText(label);

        // So that the tooltip of the row also shows here.
        text.setRaycastTarget(true);

        // Takes the space that the controls leave, also if the text would need more.
        var element = text.gameObject.AddComponent<LayoutElement>();
        element.minWidth = element.preferredWidth = 0f;
        element.flexibleWidth = 1f;
        return text;
    }

    private void CreateStepButtons(Transform row, Action<int> onStep, params int[] deltas)
    {
        foreach (int delta in deltas)
        {
            CreateButton(row, delta.ToString("+0;-0"), () => onStep(delta), StepButtonWidth);
        }
    }

    /// <summary>
    /// The game ignores its keyboard shortcuts while an input field has the focus, and its <see cref="UIInputField"/>
    /// keeps Enter from opening the chat.
    /// </summary>
    private TMP_InputField CreateNumberInput(Transform parent, Action<int> onEntered)
    {
        UIInputField field = Create<UIInputField>(InputPrefab, parent);
        field.layoutElement.minWidth = field.layoutElement.preferredWidth = ValueWidth;
        field.tmp_placeholder.text = "";

        TMP_InputField input = field.tmp_inputField;
        input.textComponent.alignment = TextAlignmentOptions.Center;
        input.contentType = TMP_InputField.ContentType.IntegerNumber;
        input.characterLimit = 4;
        input.onEndEdit.AddListener(entered => Safely.Run("Input", () =>
        {
            // Also runs while the map closes, when the panel must not be changed.
            if (!input.gameObject.activeInHierarchy)
            {
                return;
            }

            if (int.TryParse(entered, out int value))
            {
                onEntered(value);
            }

            _onClicked();
        }));
        return input;
    }

    private void SetUpButton(UIButton button, string label, Action onClick)
    {
        button.tmp_text.text = label;

        // Also removes what a copied button did.
        button.button.onClick = new Button.ButtonClickedEvent();
        button.button.onClick.AddListener(() => RunClick(label, onClick));
    }

    private void RunClick(string name, Action onClick) => Safely.Run("Click on '" + name + "'", () =>
    {
        onClick();
        _onClicked();
    });

    private static void SetWidth(GameObject target, float width)
    {
        var element = target.AddComponent<LayoutElement>();
        element.minWidth = element.preferredWidth = width;
    }
}
