using System.Collections.Generic;

using ExcavationPlanner.Core.Shared;
using ExcavationPlanner.Core.Terrain;

using UnityEngine;

namespace ExcavationPlanner.Game.World;

/// <summary>
/// Marks boxes one after another, also while the map is closed. Every mark goes through this single queue, so that Unmark
/// also works while marks are still being added. Lives as long as the loaded world.
/// </summary>
internal sealed class MarkQueue : MonoBehaviour
{
    private const float SecondsBetweenBoxes = 0.1f;

    private readonly Queue<(BlockBox Box, bool Mark, WorkProgress Progress)> _boxes =
        new Queue<(BlockBox, bool, WorkProgress)>();
    private float _nextTime;
    private int _waitingMarks;

    /// <summary>False if only marks are being removed.</summary>
    public bool IsMarking => _waitingMarks > 0;

    public static MarkQueue Get()
    {
        GameObject owner = GameRoot.getSingleton().gameObject;
        return owner.TryGetComponent(out MarkQueue queue) ? queue : owner.AddComponent<MarkQueue>();
    }

    public WorkProgress Add(IReadOnlyList<BlockBox> boxes, bool mark)
    {
        enabled = true;
        var progress = new WorkProgress(boxes.Count);
        foreach (BlockBox box in boxes)
        {
            _boxes.Enqueue((box, mark, progress));
        }

        if (mark)
        {
            _waitingMarks += boxes.Count;
        }

        return progress;
    }

    /// <summary>Keeps what removes marks.</summary>
    public void CancelMarks()
    {
        for (int i = _boxes.Count; i > 0; i--)
        {
            (BlockBox Box, bool Mark, WorkProgress Progress) next = _boxes.Dequeue();
            if (next.Mark)
            {
                next.Progress.Finish();
            }
            else
            {
                _boxes.Enqueue(next);
            }
        }

        _waitingMarks = 0;
    }

    private void Update()
    {
        if (_boxes.Count == 0)
        {
            // Unity does not call this again until something is added.
            enabled = false;
            return;
        }

        if (Time.unscaledTime < _nextTime)
        {
            return;
        }

        _nextTime = Time.unscaledTime + SecondsBetweenBoxes;
        (BlockBox box, bool mark, WorkProgress progress) = _boxes.Dequeue();
        if (mark)
        {
            _waitingMarks--;
        }

        if (!Safely.Run("Marking", () => Send(box, mark)))
        {
            progress.Fail();
        }

        progress.Advance();
    }

    /// <summary>Uses the same event as the vanilla drone controller, so it is synced and saved by the game.</summary>
    private static void Send(BlockBox box, bool mark)
    {
        var area = new AABB3D(box.Min.X, box.Min.Y, box.Min.Z, box.SizeX, box.SizeY, box.SizeZ);
        GameRoot.addLockstepEvent(new GameRoot.SetMiningAreaEvent(area, mark));
    }
}
