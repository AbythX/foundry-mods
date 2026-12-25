using System.Collections.Generic;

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

    private readonly Queue<(BlockBox Box, bool Mark)> _boxes = new Queue<(BlockBox, bool)>();
    private float _nextTime;

    public static MarkQueue Get()
    {
        GameObject owner = GameRoot.getSingleton().gameObject;
        return owner.TryGetComponent(out MarkQueue queue) ? queue : owner.AddComponent<MarkQueue>();
    }

    public void Add(IEnumerable<BlockBox> boxes, bool mark)
    {
        enabled = true;
        foreach (BlockBox box in boxes)
        {
            _boxes.Enqueue((box, mark));
        }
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
        (BlockBox box, bool mark) = _boxes.Dequeue();
        Safely.Run("Marking", () => Send(box, mark));
    }

    /// <summary>Uses the same event as the vanilla drone controller, so it is synced and saved by the game.</summary>
    private static void Send(BlockBox box, bool mark)
    {
        var area = new AABB3D(box.Min.X, box.Min.Y, box.Min.Z, box.SizeX, box.SizeY, box.SizeZ);
        GameRoot.addLockstepEvent(new GameRoot.SetMiningAreaEvent(area, mark));
    }
}
