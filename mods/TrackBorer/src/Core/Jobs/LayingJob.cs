using System;

using TrackBorer.Core.UseCases;

namespace TrackBorer.Core.Jobs;

/// <summary>What the train should do now.</summary>
internal readonly struct JobStep(bool shouldDrive, int piecesToLay)
{
    public readonly bool ShouldDrive = shouldDrive;

    /// <summary>0 if no track is needed now.</summary>
    public readonly int PiecesToLay = piecesToLay;
}

/// <summary>
/// Keeps some track in front of the train while it drives, until the distance is reached or something is in the way.
/// Call <see cref="Next"/> regularly, and <see cref="OnResult"/> every time it asked for pieces.
/// </summary>
internal sealed class LayingJob(int pieces, WorkingSpeed speed)
{
    /// <summary>Steps per second that the caller should make.</summary>
    public const int StepsPerSecond = 10;

    /// <summary>Full speed needs 12 pieces per second, and the answer takes some steps. More would be a lot of work for one tick.</summary>
    public const int MostPiecesAtOnce = 10;

    /// <summary>Length of the straight track of the game.</summary>
    public const int MetersPerPiece = 4;

    private const int PatienceForPower = 3 * StepsPerSecond;
    private const int PatienceForTerrain = 30 * StepsPerSecond;

    private bool _isWaitingForResult;
    private int _stepsWithoutPower;
    private int _stepsWithoutTerrain;

    public int Remaining { get; private set; } = Math.Max(0, pieces);

    /// <summary><see cref="Jobs.StopReason.None"/> while the job runs.</summary>
    public StopReason StopReason { get; private set; }

    public bool IsRunning => StopReason == StopReason.None;

    /// <param name="metersOfTrack">Free track between the front of the train and the end of the track.</param>
    /// <param name="currentSpeed">In meters per second.</param>
    /// <param name="hasPower">New track may need a moment to get power, so a short time without it is fine.</param>
    public JobStep Next(double metersOfTrack, double currentSpeed, bool hasPower)
    {
        if (!IsRunning)
        {
            return default;
        }

        _stepsWithoutPower = hasPower ? 0 : _stepsWithoutPower + 1;
        if (_stepsWithoutPower > PatienceForPower)
        {
            Stop(StopReason.NoPower);
            return default;
        }

        bool canDrive = metersOfTrack > speed.GetMinimumMeters(currentSpeed);
        if (Remaining == 0 && !canDrive)
        {
            Stop(StopReason.Finished);
            return default;
        }

        double missing = speed.GetWantedMeters(currentSpeed) - metersOfTrack;
        if (_isWaitingForResult || Remaining == 0 || missing <= 0)
        {
            return new JobStep(canDrive, 0);
        }

        _isWaitingForResult = true;
        return new JobStep(canDrive, Math.Min(Math.Min(Remaining, MostPiecesAtOnce), (int)Math.Ceiling(missing / MetersPerPiece)));
    }

    /// <param name="laid">Pieces that were laid.</param>
    /// <param name="result">Of the last piece that was tried.</param>
    public void OnResult(int laid, LayResult result)
    {
        _isWaitingForResult = false;
        Remaining -= laid; // Also after a stop, because the last order can still be on its way then.
        if (!IsRunning)
        {
            return;
        }

        if (laid > 0)
        {
            _stepsWithoutTerrain = 0;
        }

        if (result == LayResult.Laid)
        {
            return;
        }

        if (result != LayResult.NotLoaded)
        {
            Stop(ToStopReason(result));
        }
        else if (++_stepsWithoutTerrain > PatienceForTerrain)
        {
            Stop(StopReason.TerrainNotLoaded);
        }
    }

    /// <summary>Keeps the first reason.</summary>
    public void Stop(StopReason reason)
    {
        if (IsRunning)
        {
            StopReason = reason;
        }
    }

    private static StopReason ToStopReason(LayResult result) => result switch
    {
        LayResult.NoTracks => StopReason.NoTracks,
        LayResult.LiquidNearby => StopReason.LiquidNearby,
        LayResult.Blocked => StopReason.Blocked,
        LayResult.WagonsFull => StopReason.WagonsFull,
        _ => StopReason.Failed,
    };
}
