namespace ExcavationPlanner.Core.Shared;

/// <summary>How far something is that the game does over time. The adapter updates it, the dialogs show it.</summary>
internal sealed class WorkProgress
{
    private readonly int _steps;
    private int _doneSteps;

    /// <param name="steps">0 if there is nothing to wait for.</param>
    public WorkProgress(int steps)
    {
        _steps = steps;
    }

    /// <summary>Rounded down, so it is only 100 after the last step.</summary>
    public int Percent => IsDone ? 100 : (int)(100L * _doneSteps / _steps);

    public bool IsDone => _doneSteps >= _steps;

    /// <summary>True if at least a part of the work did not succeed.</summary>
    public bool HasFailed { get; private set; }

    /// <summary>True if the work stopped early, because the inventory of the player has no room for more.</summary>
    public bool IsInventoryFull { get; private set; }

    public void Advance() => _doneSteps++;

    /// <summary>The current step did not succeed. The others may still follow.</summary>
    public void Fail() => HasFailed = true;

    /// <summary>Nothing more follows, because the inventory of the player has no room.</summary>
    public void StopWithFullInventory()
    {
        IsInventoryFull = true;
        Finish();
    }

    /// <summary>Nothing more follows, also if steps are left.</summary>
    public void Finish() => _doneSteps = _steps;
}
