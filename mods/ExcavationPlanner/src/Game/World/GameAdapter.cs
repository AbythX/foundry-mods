using System.Collections.Generic;

using ExcavationPlanner.Core.Shared;
using ExcavationPlanner.Core.Terrain;
using ExcavationPlanner.Game.Deletion;

using UnityEngine;

namespace ExcavationPlanner.Game.World;

internal sealed class GameAdapter : IGame
{
    public ITerrain Terrain { get; } = new TerrainAdapter();

    public bool IsResearchUnlocked => ExcavationResearch.IsUnlocked();

    public WorkProgress SetMiningAreas(IReadOnlyList<BlockBox> boxes, bool mark)
    {
        Debug.Log($"[ExcavationPlanner] {(mark ? "Mark" : "Unmark")} {boxes.Count} boxes, starting with {boxes[0]}");
        return MarkQueue.Get().Add(boxes, mark);
    }

    public bool IsWorking => MarkQueue.Get().IsMarking || HarvestQueue.Get().IsHarvesting || DeletionScheduler.Get().IsDeleting;

    public void CancelWork()
    {
        Debug.Log("[ExcavationPlanner] Cancel marking, harvesting and deleting");
        MarkQueue.Get().CancelMarks();
        HarvestQueue.Get().Cancel();
        DeletionScheduler.Get().Cancel();
    }

    public int PlayerGroundY
    {
        get
        {
            RenderCharacter player = GameRoot.getClientRenderCharacter();
            if (player == null)
            {
                return 0;
            }

            // The position is at the feet. A bit higher, like the game does it, because they can sink in slightly.
            Vector3 feet = WorldOriginRebasingSystem.UnityToNative(player.transform.position);
            return Mathf.FloorToInt(feet.y + 0.25f) - 1;
        }
    }

    public bool HasBuildings(BlockBox box) => EntityQuery.HasBuildings(box);

    public IReadOnlyList<ulong> FindTreesAndRocks(BlockBox box) => EntityQuery.FindDecor(box);

    public WorkProgress Harvest(IReadOnlyList<ulong> treesAndRocks)
    {
        Debug.Log($"[ExcavationPlanner] Harvest {treesAndRocks.Count} trees and rocks");
        return HarvestQueue.Get().Add(treesAndRocks);
    }

    public WorkProgress DeleteTerrain(IReadOnlyList<BlockBox> boxes, IReadOnlyList<ulong> treesAndRocks)
    {
        Debug.Log($"[ExcavationPlanner] Delete {boxes.Count} boxes{(boxes.Count > 0 ? $", starting with {boxes[0]}" : "")}, "
            + $"and {treesAndRocks.Count} trees and rocks");
        return DeletionScheduler.Get().Delete(Terrain, boxes, treesAndRocks);
    }

    public void DeleteLiquids(BlockBox box, bool buildWalls)
    {
        Debug.Log($"[ExcavationPlanner] Delete liquids {box}{(buildWalls ? " with walls" : "")}");
        DeletionRpcs.SendDeleteLiquids(box, buildWalls);
    }

    public void DeleteLiquids(IReadOnlyList<ChunkPos> chunks, int minY, bool buildWalls)
    {
        Debug.Log($"[ExcavationPlanner] Delete liquids in {chunks.Count} chunks from height {minY}"
            + (buildWalls ? " with walls" : ""));
        DeletionRpcs.SendDeleteLiquids(chunks, minY, buildWalls);
    }
}
