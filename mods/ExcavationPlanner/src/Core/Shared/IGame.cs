using System.Collections.Generic;

using ExcavationPlanner.Core.Terrain;

namespace ExcavationPlanner.Core.Shared;

/// <summary>Everything else the core needs from the game.</summary>
internal interface IGame
{
    ITerrain Terrain { get; }
    bool IsResearchUnlocked { get; }

    /// <summary>
    /// Adds or removes excavation marks in the boxes, in the order of all calls. Spreads them over time, because the game
    /// checks every block of a box at once.
    /// </summary>
    WorkProgress SetMiningAreas(IReadOnlyList<BlockBox> boxes, bool mark);

    /// <summary>True while marks are still being added, or anything is still being harvested or deleted.</summary>
    bool IsWorking { get; }

    /// <summary>
    /// Stops all marking, harvesting and deleting. What is already done stays. Unmarking goes on, because it is what the player wanted
    /// after the marks.
    /// </summary>
    void CancelWork();

    /// <summary>Height of the block the player stands on.</summary>
    int PlayerGroundY { get; }

    /// <summary>Height of the player's feet, which is what the compass of the game shows.</summary>
    int PlayerY => PlayerGroundY + 1;

    /// <summary>True if a building touches the box. Trees and rocks do not count.</summary>
    bool HasBuildings(BlockBox box);

    /// <summary>The IDs of all trees and rocks that touch the box, also if they stand below it.</summary>
    IReadOnlyList<ulong> FindTreesAndRocks(BlockBox box);

    /// <summary>
    /// Starts to harvest trees and rocks, as if the player did it by hand. The player gets the items. Stops when the
    /// inventory is full.
    /// </summary>
    WorkProgress Harvest(IReadOnlyList<ulong> treesAndRocks);

    /// <summary>
    /// Starts to delete everything diggable in the boxes, one after another, and trees and rocks on it. Gives no items.
    /// </summary>
    /// <param name="treesAndRocks">Deleted first, in addition to those in the boxes.</param>
    WorkProgress DeleteTerrain(IReadOnlyList<BlockBox> boxes, IReadOnlyList<ulong> treesAndRocks);

    /// <summary>
    /// Deletes all liquids in the box at once. The walls of <see cref="Liquids.LiquidWalls"/> keep the others out.
    /// </summary>
    void DeleteLiquids(BlockBox box, bool buildWalls);

    /// <summary>Same for whole chunks, from the given height up to the top of the world.</summary>
    void DeleteLiquids(IReadOnlyList<ChunkPos> chunks, int minY, bool buildWalls);
}
