using System;
using System.Collections.Generic;

using ExcavationPlanner.Core.Liquids;
using ExcavationPlanner.Core.Terrain;

namespace ExcavationPlanner.Core.Deposits;

/// <summary>The box to excavate around a deposit.</summary>
internal sealed class PitPlan
{
    private const int LowestY = 1;

    public BlockBox Box { get; }

    /// <summary>
    /// The box to remove marks and liquids from. Up to the surface means up to the top of the world here, because
    /// the surface may have been higher, or loaded, when the marks were made, and lakes are above the ground.
    /// </summary>
    public BlockBox FullBox { get; }

    /// <summary>
    /// <see cref="Box"/>, or only its parts that can be deleted if it reaches the edge of the explored terrain.
    /// </summary>
    public IReadOnlyList<BlockBox> BoxesToDelete { get; }

    public TerrainScan.Result Terrain { get; }

    /// <summary>Number of blocks needed to keep liquids out, 0 if that is turned off.</summary>
    public int WallBlocks { get; }

    private PitPlan(BlockBox box, BlockBox fullBox, IReadOnlyList<BlockBox> boxesToDelete, TerrainScan.Result terrain, int wallBlocks)
    {
        Box = box;
        FullBox = fullBox;
        BoxesToDelete = boxesToDelete;
        Terrain = terrain;
        WallBlocks = wallBlocks;
    }

    public static PitPlan Create(Deposit deposit, PitOptions options, ITerrain terrain)
    {
        int highestY = terrain.Height - 1;
        BlockBox ore = deposit.Box;
        int floorY = Math.Clamp(deposit.DefaultFloorY - options.ExtraDepth, LowestY, highestY);
        int topY = options.DigToSurface
            ? highestY
            : Math.Clamp(options.TopY, floorY, highestY);

        var min = new BlockPos(ore.Min.X - options.Margin, floorY, ore.Min.Z - options.Margin);
        var max = new BlockPos(ore.Max.X + options.Margin, topY, ore.Max.Z + options.Margin);
        var fullBox = new BlockBox(min, max);
        TerrainScan.Result scan = TerrainScan.Scan(terrain, fullBox, options.DeleteLiquids);

        if (options.DigToSurface)
        {
            // Without any loaded terrain the surface is unknown, so fall back to the deposit itself.
            int surface = scan.HighestBlock >= 0 ? scan.HighestBlock : ore.Max.Y;
            max = new BlockPos(max.X, Math.Max(floorY, surface), max.Z);
        }

        int wallBlocks = options.BuildLiquidWalls ? LiquidWalls.Find(terrain, fullBox).Count : 0;
        var box = new BlockBox(min, max);
        IReadOnlyList<BlockBox> boxesToDelete = scan.EdgeChunks == 0
            ? new List<BlockBox> { box }
            : WorldEdge.GetInnerChunks(terrain, box).ConvertAll(chunk => ChunkGrid.Clip(box, chunk, terrain));
        return new PitPlan(box, fullBox, boxesToDelete, scan, wallBlocks);
    }
}
