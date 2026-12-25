using ExcavationPlanner.Core.Shared;

namespace ExcavationPlanner.Core.Dialogs;

/// <summary>
/// The last click on "Mark" or "Delete", and what both buttons show because of it. The clicked button stays locked until
/// the player does something else in the panel.
/// </summary>
internal sealed class LastAction
{
    private enum Kind
    {
        None,
        AskedToDelete,
        Mark,
        Delete,
    }

    /// <summary>The player did something else since.</summary>
    public static readonly LastAction None = new LastAction(Kind.None, null, null, null);

    /// <summary>The next click on "Delete" confirms.</summary>
    public static readonly LastAction AskedToDelete = new LastAction(Kind.AskedToDelete, null, null, null);

    private readonly Kind _kind;
    private readonly WorkProgress _progress;
    private readonly string _runningText;
    private readonly string _doneText;

    private LastAction(Kind kind, WorkProgress progress, string runningText, string doneText)
    {
        _kind = kind;
        _progress = progress;
        _runningText = runningText;
        _doneText = doneText;
    }

    public bool IsRunning => _progress != null && !_progress.IsDone;

    public bool CanMark => _kind != Kind.Mark;

    public bool CanDelete => _kind != Kind.Delete;

    public string MarkLabel => _kind == Kind.Mark ? FormatProgress("Marking", "Marked") : "Mark";

    public string DeleteLabel => _kind switch
    {
        Kind.AskedToDelete => "Really delete?",
        Kind.Delete => FormatProgress("Deleting", "Deleted"),
        _ => "Delete",
    };

    /// <summary>A sentence about the work, or null if there is none.</summary>
    public string Status
    {
        get
        {
            if (_progress == null)
            {
                return null;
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

    public static LastAction Delete(WorkProgress progress, string runningText, string doneText) =>
        new LastAction(Kind.Delete, progress, runningText, doneText);

    private string FormatProgress(string running, string done) =>
        _progress.IsDone ? done : $"{running} {_progress.Percent}%";
}
