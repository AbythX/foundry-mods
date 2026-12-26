using ExcavationPlanner.Core.Shared;

namespace ExcavationPlanner.Core.Dialogs;

/// <summary>
/// The last click on "Mark", "Harvest" or "Delete", and what these buttons show because of it. The clicked button stays locked until
/// the work is done and the player did something else in the panel, see <see cref="ActionButtons"/>.
/// </summary>
internal sealed class LastAction
{
    private enum Kind
    {
        None,
        AskedToDelete,
        AskedToHarvest,
        Mark,
        Harvest,
        Delete,
    }

    /// <summary>The player did something else since.</summary>
    public static readonly LastAction None = new LastAction(Kind.None, null, null, null);

    /// <summary>The next click on "Delete" confirms.</summary>
    public static readonly LastAction AskedToDelete = new LastAction(Kind.AskedToDelete, null, null, null);

    /// <summary>The next click on "Harvest" confirms.</summary>
    public static readonly LastAction AskedToHarvest = new LastAction(Kind.AskedToHarvest, null, null, null);

    private readonly Kind _kind;
    private readonly WorkProgress _progress;
    private readonly string _runningText;
    private readonly string _doneText;
    private bool _unlocksWhenDone;

    private LastAction(Kind kind, WorkProgress progress, string runningText, string doneText)
    {
        _kind = kind;
        _progress = progress;
        _runningText = runningText;
        _doneText = doneText;
    }

    public bool IsRunning => _progress != null && !_progress.IsDone;

    public bool CanMark => _kind != Kind.Mark || IsUnlocked;

    /// <summary>With a full inventory, the player can go on after making room.</summary>
    public bool CanHarvest => _kind != Kind.Harvest || IsUnlocked || _progress.IsInventoryFull;

    public bool CanDelete => _kind != Kind.Delete || IsUnlocked;

    public string MarkLabel => CanMark ? "Mark" : FormatProgress("Marking", "Marked");

    public string HarvestLabel => _kind switch
    {
        Kind.AskedToHarvest => "Really harvest?",
        Kind.Harvest when !CanHarvest => FormatProgress("Harvesting", "Harvested"),
        _ => "Harvest trees and rocks",
    };

    public string DeleteLabel => _kind switch
    {
        Kind.AskedToDelete => "Really delete?",
        Kind.Delete when !CanDelete => FormatProgress("Deleting", "Deleted"),
        _ => "Delete",
    };

    private bool IsUnlocked => _unlocksWhenDone && !IsRunning;

    /// <summary>A sentence about the work, or null if there is none.</summary>
    public string Status
    {
        get
        {
            if (_progress == null)
            {
                return null;
            }

            if (_progress.IsInventoryFull)
            {
                return DialogText.Warning("Stopped, because your inventory is full. Make room and harvest again.");
            }

            if (_progress.HasFailed)
            {
                return DialogText.Warning("Something went wrong, so a part may be missing. The log of the game has the details.");
            }

            return DialogText.Success(_progress.IsDone ? _doneText : _runningText);
        }
    }

    public static LastAction Mark(WorkProgress progress, string runningText, string doneText) =>
        new LastAction(Kind.Mark, progress, runningText, doneText);

    public static LastAction Harvest(WorkProgress progress, string runningText, string doneText) =>
        new LastAction(Kind.Harvest, progress, runningText, doneText);

    public static LastAction Delete(WorkProgress progress, string runningText, string doneText) =>
        new LastAction(Kind.Delete, progress, runningText, doneText);

    /// <summary>The player already did something else, so the button must not wait for that after the work.</summary>
    public void UnlockWhenDone() => _unlocksWhenDone = true;

    private string FormatProgress(string running, string done) =>
        _progress.IsDone ? done : $"{running} {_progress.Percent}%";
}
