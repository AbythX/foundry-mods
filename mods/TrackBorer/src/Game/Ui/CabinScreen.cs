using System;

using TrackBorer.Core.Dialogs;
using TrackBorer.Game.World;

using UnityEngine;
using UnityEngine.UI;

using Object = UnityEngine.Object;

namespace TrackBorer.Game.Ui;

/// <summary>
/// The screen in the cabin of the Track Borer. It shows the page for laying track instead of the controls of the game, and has a
/// button to switch between both instead of the one for the schedule, because a schedule makes no sense for this engine. Everything is copied from the parts of the screen, so it looks
/// and reacts the same. Positions are in the units of the screen: 1920 x 1200, from the top left.
/// </summary>
internal static class CabinScreen
{
    private const string Controls = "MainContainer";
    private const string Header = "MainContainer/UIText_header";
    private const string Text = "MainContainer/ManualModeContainer/SP_UITEXT_status_manual";
    private const string StopButton = "MainContainer/ManualModeContainer/SpeedControlGrid/SP_BTN_SpeedStop";
    private const string ScheduleButton = "SP_BTN_Schedule";

    /// <summary>"Configure or disable auto pilot here:", which points to the button for the schedule.</summary>
    private const string ScheduleHint = "MainContainer/AutomaticModeContainer/SP_UITEXT_status_manual (3)";

    /// <summary>The game creates a screen for every engine that it displays, also for previews, which have no id.</summary>
    public static void SetUp(SPP_TrainEngine screen, TrainVehicleTemplate template, ulong vehicleId)
    {
        if (vehicleId == 0 || !BorerEngine.IsBorer(template))
        {
            return;
        }

        // Looked up before anything changes, so that the screen stays as it is if a part is missing.
        GameObject controls = Find(screen, Controls).gameObject;
        GameObject schedule = Find(screen, ScheduleButton).gameObject;
        GameObject scheduleHint = Find(screen, ScheduleHint).gameObject;
        Find(screen, Header);
        Find(screen, Text);
        Find(screen, StopButton);

        var page = new GameObject("TrackBorerPage", typeof(RectTransform)) { layer = controls.layer };
        try
        {
            page.SetActive(false); // The texts and buttons adapt to their size when they become active.
            var rect = (RectTransform)page.transform;
            rect.SetParent(screen.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            screen.gameObject.AddComponent<LayingPage>().Build(screen, rect, vehicleId);
        }
        catch
        {
            Object.Destroy(page);
            throw;
        }

        TurnIntoSwitch(schedule, page, controls);
        scheduleHint.SetActive(false);
        controls.SetActive(false);
        page.SetActive(true);
    }

    public static UIText CreateHeader(SPP_TrainEngine screen, Transform page, string text)
    {
        UIText header = Object.Instantiate(Find(screen, Header).gameObject, page, false).GetComponent<UIText>();
        SetText(header, text);
        return header;
    }

    public static UIText CreateText(SPP_TrainEngine screen, Transform page, Rect area, int largestFont)
    {
        UIText text = Object.Instantiate(Find(screen, Text).gameObject, page, false).GetComponent<UIText>();
        Place((RectTransform)text.transform, area);
        text.setAutoSize(true, 20, largestFont);
        SetText(text, "");
        return text;
    }

    public static ScreenPanel_TextButton CreateButton(
        SPP_TrainEngine screen, Transform page, Rect area, string label, Action onClick)
    {
        GameObject button = Object.Instantiate(Find(screen, StopButton).gameObject, page, false);
        Place((RectTransform)button.transform, area);
        return SetUpButton(button, label, onClick);
    }

    private static void TurnIntoSwitch(GameObject button, GameObject page, GameObject controls)
    {
        ScreenPanel_TextButton text = null;
        text = SetUpButton(button, BorerDialog.DriveLabel, () =>
        {
            bool showsPage = !page.activeSelf;
            page.SetActive(showsPage);
            controls.SetActive(!showsPage);
            text.textComponent.setText(showsPage ? BorerDialog.DriveLabel : BorerDialog.LayTrackLabel);
        });
    }

    private static ScreenPanel_TextButton SetUpButton(GameObject target, string label, Action onClick)
    {
        ScreenPanel_TextButton button = target.GetComponent<ScreenPanel_TextButton>();
        SetText(button.textComponent, label);
        button.buttonComponent.onClick = new Button.ButtonClickedEvent(); // Also removes what the copied button did.
        button.buttonComponent.onClick.AddListener(() => Safely.Run("Click on '" + label + "'", onClick));
        return button;
    }

    private static void SetText(UIText target, string text)
    {
        target.useStaticPOT = false;
        target.setText(text);
    }

    private static void Place(RectTransform target, Rect area)
    {
        target.anchorMin = target.anchorMax = target.pivot = new Vector2(0, 1);
        target.anchoredPosition = new Vector2(area.x, -area.y);
        target.sizeDelta = area.size;
    }

    private static RectTransform Find(SPP_TrainEngine screen, string path) => screen.transform.Find(path) as RectTransform
        ?? throw new InvalidOperationException("The screen has no '" + path + "'.");
}
