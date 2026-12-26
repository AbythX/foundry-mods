using System;
using System.Collections.Generic;
using System.Linq;

namespace ExcavationPlanner.Core.Dialogs;

/// <summary>
/// What the buttons for marking, harvesting and deleting show. Work that is still running keeps its button locked and its
/// progress visible, whatever else the player does in the panel.
/// </summary>
internal sealed class ActionButtons
{
    /// <summary>What still runs, and at the end the last action of the player.</summary>
    private readonly List<LastAction> _actions = new List<LastAction>();

    public bool CanMark => _actions.All(action => action.CanMark);

    public bool CanHarvest => _actions.All(action => action.CanHarvest);

    public bool CanDelete => _actions.All(action => action.CanDelete);

    public string MarkLabel => GetLabel(action => action.MarkLabel);

    public string HarvestLabel => GetLabel(action => action.HarvestLabel);

    public string DeleteLabel => GetLabel(action => action.DeleteLabel);

    /// <summary>True if this is what the player did last.</summary>
    public bool IsLast(LastAction action) => _actions.Count > 0 && _actions[_actions.Count - 1] == action;

    /// <summary>The player did something. Forgets everything before it that does not run anymore.</summary>
    /// <param name="action"><see cref="LastAction.None"/> for everything except these buttons.</param>
    public void Update(LastAction action)
    {
        _actions.RemoveAll(earlier => !earlier.IsRunning);
        foreach (LastAction running in _actions)
        {
            running.UnlockWhenDone();
        }

        if (action != LastAction.None)
        {
            _actions.Add(action);
        }
    }

    /// <summary>Adds the status, which can be null, and a line for each action to the summary.</summary>
    public string AddStatus(string summary, string status) => string.Join("\n", _actions
        .Select(action => action.Status)
        .Prepend(status)
        .Prepend(summary)
        .Where(line => line != null));

    private string GetLabel(Func<LastAction, string> getLabel)
    {
        string normal = getLabel(LastAction.None);
        return _actions.Select(getLabel).FirstOrDefault(label => label != normal) ?? normal;
    }
}
