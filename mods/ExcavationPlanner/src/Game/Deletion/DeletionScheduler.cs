using System.Collections;
using System.Collections.Generic;
using System.Linq;

using ExcavationPlanner.Core.Shared;
using ExcavationPlanner.Core.Terrain;
using ExcavationPlanner.Game.World;

using UnityEngine;

namespace ExcavationPlanner.Game.Deletion;

/// <summary>
/// Deletes terrain section by section, because the game has to rebuild what changed. Lives as long as the loaded world.
/// </summary>
internal sealed class DeletionScheduler : MonoBehaviour
{
    private const float SecondsBetweenSections = 0.1f;

    private readonly List<WorkProgress> _running = new List<WorkProgress>();

    public bool IsDeleting => _running.Count > 0;

    public static DeletionScheduler Get()
    {
        GameObject owner = GameRoot.getSingleton().gameObject;
        return owner.TryGetComponent(out DeletionScheduler scheduler) ? scheduler : owner.AddComponent<DeletionScheduler>();
    }

    /// <summary>One box after another. Stops when the world is closed.</summary>
    public WorkProgress Delete(ITerrain terrain, IReadOnlyList<BlockBox> boxes)
    {
        var progress = new WorkProgress(boxes.Sum(box => PitSections.Count(terrain, box)));
        _running.Add(progress);
        StartCoroutine(SendSections(Split(terrain, boxes, progress).GetEnumerator(), progress));
        return progress;
    }

    /// <summary>Stops all deletions before their next section.</summary>
    public void Cancel()
    {
        foreach (WorkProgress progress in _running)
        {
            progress.Finish();
        }

        _running.Clear();
    }

    private static IEnumerable<BlockBox> Split(ITerrain terrain, IReadOnlyList<BlockBox> boxes, WorkProgress progress)
    {
        foreach (BlockBox box in boxes)
        {
            DeleteDecor(box);
            foreach (BlockBox section in PitSections.Split(terrain, box, progress))
            {
                yield return section;
            }
        }
    }

    /// <summary>Trees and rocks would float in the air.</summary>
    private static void DeleteDecor(BlockBox box)
    {
        // One block higher, because they stand on top of the ground.
        var area = BlockBox.FromSize(box.Min, box.SizeX, box.SizeY + 1, box.SizeZ);
        foreach (ulong entityId in EntityQuery.FindDecor(area))
        {
            DeletionRpcs.SendDeleteDecor(entityId);
        }
    }

    private IEnumerator SendSections(IEnumerator<BlockBox> sections, WorkProgress progress)
    {
        var wait = new WaitForSeconds(SecondsBetweenSections);
        while (_running.Contains(progress) && TrySendNext(sections, progress))
        {
            yield return wait;
        }

        _running.Remove(progress);
        progress.Finish();
    }

    private static bool TrySendNext(IEnumerator<BlockBox> sections, WorkProgress progress)
    {
        bool isSent = false;
        bool hasSucceeded = Safely.Run("Deleting terrain", () =>
        {
            if (sections.MoveNext())
            {
                DeletionRpcs.SendDeleteBlocks(sections.Current);
                isSent = true;
            }
        });
        if (!hasSucceeded)
        {
            progress.Fail();
        }

        return isSent;
    }
}
