using System.Collections;
using System.Collections.Generic;

using ExcavationPlanner.Core.Terrain;
using ExcavationPlanner.Game.World;

using UnityEngine;

namespace ExcavationPlanner.Game.Deletion;

/// <summary>Deletes terrain section by section, because the game has to rebuild what changed.</summary>
internal static class DeletionScheduler
{
    private const float SecondsBetweenSections = 0.1f;

    /// <summary>One box after another. Stops when the world is closed.</summary>
    public static void Start(ITerrain terrain, IReadOnlyList<BlockBox> boxes) =>
        GameRoot.getSingleton().StartCoroutine(SendSections(Split(terrain, boxes).GetEnumerator()));

    private static IEnumerable<BlockBox> Split(ITerrain terrain, IReadOnlyList<BlockBox> boxes)
    {
        foreach (BlockBox box in boxes)
        {
            DeleteDecor(box);
            foreach (BlockBox section in PitSections.Split(terrain, box))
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

    private static IEnumerator SendSections(IEnumerator<BlockBox> sections)
    {
        var wait = new WaitForSeconds(SecondsBetweenSections);
        while (TrySendNext(sections))
        {
            yield return wait;
        }
    }

    private static bool TrySendNext(IEnumerator<BlockBox> sections)
    {
        bool isSent = false;
        Safely.Run("Deleting terrain", () =>
        {
            if (sections.MoveNext())
            {
                DeletionRpcs.SendDeleteBlocks(sections.Current);
                isSent = true;
            }
        });
        return isSent;
    }
}
