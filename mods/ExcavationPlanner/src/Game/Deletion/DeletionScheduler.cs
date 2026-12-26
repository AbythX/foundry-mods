using System;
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
    private const float SecondsBetweenSteps = 0.1f;
    private const int TreesAndRocksPerStep = 20;

    private readonly List<WorkProgress> _running = new List<WorkProgress>();

    public bool IsDeleting => _running.Count > 0;

    public static DeletionScheduler Get()
    {
        GameObject owner = GameRoot.getSingleton().gameObject;
        return owner.TryGetComponent(out DeletionScheduler scheduler) ? scheduler : owner.AddComponent<DeletionScheduler>();
    }

    /// <summary>First the trees and rocks, then one box after another. Stops when the world is closed.</summary>
    public WorkProgress Delete(ITerrain terrain, IReadOnlyList<BlockBox> boxes, IReadOnlyList<ulong> treesAndRocks)
    {
        int decorSteps = (treesAndRocks.Count + TreesAndRocksPerStep - 1) / TreesAndRocksPerStep;
        var progress = new WorkProgress(decorSteps + boxes.Sum(box => PitSections.Count(terrain, box)));
        _running.Add(progress);
        IEnumerable<Action> steps = SplitDecor(treesAndRocks, progress).Concat(Split(terrain, boxes, progress));
        StartCoroutine(SendSteps(steps.GetEnumerator(), progress));
        return progress;
    }

    /// <summary>Stops all deletions before their next step.</summary>
    public void Cancel()
    {
        foreach (WorkProgress progress in _running)
        {
            progress.Finish();
        }

        _running.Clear();
    }

    private static IEnumerable<Action> SplitDecor(IReadOnlyList<ulong> entityIds, WorkProgress progress)
    {
        for (int start = 0; start < entityIds.Count; start += TreesAndRocksPerStep)
        {
            int first = start;
            yield return () =>
            {
                for (int i = first; i < Math.Min(first + TreesAndRocksPerStep, entityIds.Count); i++)
                {
                    DeletionRpcs.SendDeleteDecor(entityIds[i]);
                }
            };
            progress.Advance();
        }
    }

    private static IEnumerable<Action> Split(ITerrain terrain, IReadOnlyList<BlockBox> boxes, WorkProgress progress)
    {
        foreach (BlockBox box in boxes)
        {
            DeleteDecor(box);
            foreach (BlockBox section in PitSections.Split(terrain, box, progress))
            {
                yield return () => DeletionRpcs.SendDeleteBlocks(section);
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

    private IEnumerator SendSteps(IEnumerator<Action> steps, WorkProgress progress)
    {
        var wait = new WaitForSeconds(SecondsBetweenSteps);
        while (_running.Contains(progress) && TrySendNext(steps, progress))
        {
            yield return wait;
        }

        _running.Remove(progress);
        progress.Finish();
    }

    private static bool TrySendNext(IEnumerator<Action> steps, WorkProgress progress)
    {
        bool isSent = false;
        bool hasSucceeded = Safely.Run("Deleting terrain", () =>
        {
            if (steps.MoveNext())
            {
                steps.Current();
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
