using TrackBorer.Core.Dialogs;
using TrackBorer.Core.Jobs;
using TrackBorer.Game.Laying;
using TrackBorer.Game.World;

using UnityEngine;

namespace TrackBorer.Game.Ui;

/// <summary>The page on the screen in the cabin to lay track. Sits on the screen itself.</summary>
internal sealed class LayingPage : MonoBehaviour
{
    /// <summary>A common kind of rubble, only to show how much space there is.</summary>
    public const string Rubble = "_base_stone";

    private const float SecondsBetweenUpdates = 0.25f;

    private const float Left = 60;
    private const float Width = 1800;
    private const float Gap = 20;
    private const float StepWidth = 220;

    private static readonly int[] StepsDown = [-1000, -100, -20];
    private static readonly int[] StepsUp = [20, 100, 1000];

    private GameObject _page;
    private ulong _vehicleId;
    private BorerDialog _dialog;
    private string _problem;
    private float _nextUpdate;
    private bool _hasFailed;

    private UIText _status;
    private UIText _supplies;
    private UIText _distance;
    private UIText _speed;
    private ScreenPanel_TextButton _start;
    private ScreenPanel_TextButton _resume;
    private ScreenPanel_TextButton _station;

    public void Build(SPP_TrainEngine screen, RectTransform page, ulong vehicleId)
    {
        _page = page.gameObject;
        _vehicleId = vehicleId;
        _dialog = new BorerDialog(BorerSettings.Distance.value);

        CabinScreen.CreateHeader(screen, page, BorerDialog.ScreenTitle);
        _status = CabinScreen.CreateText(screen, page, new Rect(Left, 130, Width, 130), 60);
        _supplies = CabinScreen.CreateText(screen, page, new Rect(Left, 270, Width, 130), 48);

        const float rowTop = 430;
        const float rowHeight = 170;
        float x = AddSteps(screen, page, Left, rowTop, rowHeight, StepsDown);
        float valueWidth = Width - ((StepsDown.Length + StepsUp.Length) * (StepWidth + Gap));
        _distance = CabinScreen.CreateText(screen, page, new Rect(x, rowTop, valueWidth, rowHeight), 60);
        AddSteps(screen, page, x + valueWidth + Gap, rowTop, rowHeight, StepsUp);

        const float buttonWidth = (Width - (2 * Gap)) / 3;
        _start = CabinScreen.CreateButton(screen, page, new Rect(Left, 650, buttonWidth, 200), "", StartOrStop);
        _resume = CabinScreen.CreateButton(screen, page, new Rect(Left + buttonWidth + Gap, 650, buttonWidth, 200), "", Resume);
        _station = CabinScreen.CreateButton(
            screen, page, new Rect(Left + (2 * (buttonWidth + Gap)), 650, buttonWidth, 200), BorerDialog.StationLabel, GoToStation);
        _speed = CabinScreen.CreateText(screen, page, new Rect(Left, 890, Width, 70), 40);
    }

    /// <summary>The game calls this through the patch while the screen is visible.</summary>
    public void OnScreenUpdate()
    {
        if (_hasFailed || _page == null || !_page.activeSelf || Time.unscaledTime < _nextUpdate)
        {
            return;
        }

        _nextUpdate = Time.unscaledTime + SecondsBetweenUpdates;
        _hasFailed = !Safely.Run("Updating the screen", Refresh);
    }

    private float AddSteps(SPP_TrainEngine screen, RectTransform page, float x, float top, float height, int[] steps)
    {
        foreach (int step in steps)
        {
            CabinScreen.CreateButton(screen, page, new Rect(x, top, StepWidth, height), step.ToString("+0;-0"), () =>
            {
                _dialog.ChangeDistance(step);
                Refresh();
            });
            x += StepWidth + Gap;
        }

        return x;
    }

    private void StartOrStop()
    {
        if (BorerDialog.IsBusy(BorerJobs.Current.Find(_vehicleId), BorerJobs.Current.FindTrip(_vehicleId)))
        {
            _problem = null;
            BorerJobs.Current.StopJob(_vehicleId);
        }
        else
        {
            BorerSettings.Distance.value = _dialog.Distance;
            _problem = BorerJobs.Current.StartJob(_vehicleId, _dialog.Pieces);
        }

        Refresh();
    }

    private void Resume()
    {
        _problem = BorerJobs.Current.ResumeJob(_vehicleId);
        Refresh();
    }

    private void GoToStation()
    {
        _problem = BorerJobs.Current.GoToStation(_vehicleId);
        Refresh();
    }

    private void Refresh()
    {
        if (BorerJobs.Current == null)
        {
            return; // The world is not running yet.
        }

        LayingJob job = BorerJobs.Current.Find(_vehicleId);
        StationTrip trip = BorerJobs.Current.FindTrip(_vehicleId);
        bool isBusy = BorerDialog.IsBusy(job, trip);
        _status.setText(BorerDialog.GetStatus(job, trip, _problem));
        _supplies.setText(BorerDialog.GetSupplies(
            Locomotive.GetWagons(_vehicleId), BorerEngine.FindTrackItem(), ItemTemplateManager.getItemTemplate(Rubble).id));
        _distance.setText(_dialog.GetDistance());
        _speed.setText(BorerDialog.GetSpeed(BorerSettings.Speed.value));
        _start.textComponent.setText(BorerDialog.GetStartLabel(job, trip));
        _resume.textComponent.setText(BorerDialog.GetResumeLabel(job));
        _resume.buttonComponent.interactable = !isBusy && BorerDialog.CanResume(job);
        _station.buttonComponent.interactable = !isBusy;
    }
}
