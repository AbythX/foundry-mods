using TrackBorer.Game.Laying;

using UnityEngine;

namespace TrackBorer.Game.Ui;

/// <summary>Lets the drill of an engine spin while it lays track. Part of the model, so it also exists on previews.</summary>
internal sealed class DrillHead : MonoBehaviour
{
    private Animation _animation;
    private TrainTopGO _engine;
    private bool _hasFailed;

    private void Awake()
    {
        _animation = GetComponent<Animation>();
        _engine = GetComponentInParent<TrainTopGO>();
    }

    private void Update() => _hasFailed = _hasFailed || !Safely.Run("Moving the drill", Refresh);

    private void Refresh()
    {
        TrainVehicleGO vehicle = _engine.parentTrainVehicle;
        bool isWorking = vehicle != null && BorerJobs.IsWorking(vehicle.id);
        if (isWorking != _animation.isPlaying)
        {
            if (isWorking)
            {
                _animation.Play();
            }
            else
            {
                _animation.Stop();
            }
        }
    }
}
