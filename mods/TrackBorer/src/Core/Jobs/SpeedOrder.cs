namespace TrackBorer.Core.Jobs;

/// <summary>
/// Remembers which speed the train was told to drive, to notice if somebody else changes it: the player at the controls in the
/// cabin, for example. Call <see cref="IsOverruled"/> in every step.
/// </summary>
internal sealed class SpeedOrder
{
    /// <summary>Orders arrive late, so right after a new one the train can still report an older one.</summary>
    private const int StepsUntilStable = 5;

    private long? _ordered;
    private int _stepsAsOrdered;

    /// <param name="current">The speed that the train is told to drive now, not how fast it is.</param>
    public bool IsOverruled(long current)
    {
        if (current == _ordered)
        {
            _stepsAsOrdered++;
            return false;
        }

        if (_stepsAsOrdered >= StepsUntilStable)
        {
            return true;
        }

        _stepsAsOrdered = 0;
        return false;
    }

    /// <summary>Returns false if the train already has this order.</summary>
    public bool Order(long speed, long current)
    {
        if (speed != _ordered)
        {
            _ordered = speed;
            _stepsAsOrdered = 0;
        }

        return speed != current;
    }
}
