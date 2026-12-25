using System;
using System.Collections.Generic;

using ExcavationPlanner.Core.Terrain;

namespace ExcavationPlanner.Core.Liquids;

/// <summary>
/// Finds the blocks that keep liquids out of a pit: every block with liquid that touches its sides or its top.
/// One layer is enough, because liquids only flow sideways and down, never diagonally.
/// </summary>
internal static class LiquidWalls
{
    /// <summary>Sides of a box.</summary>
    [Flags]
    public enum Sides
    {
        None = 0,
        MinX = 1,
        MaxX = 2,
        MinZ = 4,
        MaxZ = 8,
        All = MinX | MaxX | MinZ | MaxZ,
    }

    public readonly struct WallBlock
    {
        public readonly BlockPos Pos;

        /// <summary>Block type of the ground below.</summary>
        public readonly byte Ground;

        public WallBlock(BlockPos pos, byte ground)
        {
            Pos = pos;
            Ground = ground;
        }
    }

    /// <summary>
    /// The walls are outside the box, or between it and its chunks at the <see cref="WorldEdge"/>, which are left out.
    /// The result only depends on the terrain, so it is the same for all players.
    /// </summary>
    public static List<WallBlock> Find(ITerrain terrain, BlockBox box)
    {
        List<ChunkPos> chunks = WorldEdge.GetInnerChunks(terrain, box);
        return Find(terrain, chunks, chunk => ChunkGrid.Clip(box, chunk, terrain));
    }

    /// <summary>
    /// Same for whole chunks, from the given height up to the top of the world. Only at the outer edge, so there are
    /// no walls between the chunks. None of them may be at the <see cref="WorldEdge"/>.
    /// </summary>
    public static List<WallBlock> Find(ITerrain terrain, IReadOnlyCollection<ChunkPos> chunks, int minY) =>
        Find(terrain, chunks, chunk => chunk.GetBox(terrain, minY, terrain.Height - 1));

    private static List<WallBlock> Find(
        ITerrain terrain, IReadOnlyCollection<ChunkPos> chunks, Func<ChunkPos, BlockBox> getPart)
    {
        var selected = new HashSet<ChunkPos>(chunks);
        var walls = new List<WallBlock>();
        var types = new BlockTypes(terrain);
        foreach (ChunkPos chunk in chunks)
        {
            AddWalls(terrain, types, getPart(chunk), GetOuterSides(chunk, selected), walls);
        }

        // A block in an inner corner touches two chunks.
        var known = new HashSet<(int, int, int)>();
        walls.RemoveAll(wall => !known.Add((wall.Pos.X, wall.Pos.Y, wall.Pos.Z)));
        return FillMissingGround(walls);
    }

    /// <summary>The sides without a selected neighbor.</summary>
    public static Sides GetOuterSides(ChunkPos chunk, ICollection<ChunkPos> selected)
    {
        Sides sides = Sides.None;
        if (!selected.Contains(new ChunkPos(chunk.X - 1, chunk.Z)))
        {
            sides |= Sides.MinX;
        }

        if (!selected.Contains(new ChunkPos(chunk.X + 1, chunk.Z)))
        {
            sides |= Sides.MaxX;
        }

        if (!selected.Contains(new ChunkPos(chunk.X, chunk.Z - 1)))
        {
            sides |= Sides.MinZ;
        }

        if (!selected.Contains(new ChunkPos(chunk.X, chunk.Z + 1)))
        {
            sides |= Sides.MaxZ;
        }

        return sides;
    }

    /// <summary>
    /// True if liquid from outside the box could flow into this block of it: at the top, and at the given sides.
    /// </summary>
    public static bool IsAtOpenBorder(BlockBox box, Sides sides, int x, int y, int z) =>
        y == box.Max.Y
        || (x == box.Min.X && (sides & Sides.MinX) != 0)
        || (x == box.Max.X && (sides & Sides.MaxX) != 0)
        || (z == box.Min.Z && (sides & Sides.MinZ) != 0)
        || (z == box.Max.Z && (sides & Sides.MaxZ) != 0);

    private static void AddWalls(ITerrain terrain, BlockTypes types, BlockBox box, Sides sides, List<WallBlock> walls)
    {
        List<BlockBox> strips = GetStrips(box, sides);
        var surroundings = new BlockBox(
            new BlockPos(box.Min.X - 1, box.Min.Y, box.Min.Z - 1),
            new BlockPos(box.Max.X + 1, box.Max.Y + 1, box.Max.Z + 1));

        foreach (ChunkPos chunk in ChunkGrid.GetChunks(surroundings, terrain.ChunkSize))
        {
            // Reading the liquids is slow, so skip chunks that only touch a corner or the inside.
            var parts = strips.ConvertAll(strip => ChunkGrid.Clip(strip, chunk, terrain));
            parts.RemoveAll(part => part.IsEmpty);
            if (parts.Count == 0)
            {
                continue;
            }

            ReadOnlySpan<byte> blocks = terrain.GetChunk(chunk.X, chunk.Z);
            ReadOnlySpan<byte> liquids = blocks.IsEmpty ? default : terrain.GetLiquids(chunk.X, chunk.Z);
            if (liquids.IsEmpty)
            {
                continue;
            }

            foreach (BlockBox part in parts)
            {
                for (int z = part.Min.Z; z <= part.Max.Z; z++)
                {
                    for (int x = part.Min.X; x <= part.Max.X; x++)
                    {
                        AddColumn(terrain, types, blocks, liquids, chunk, x, z, part, walls);
                    }
                }
            }
        }
    }

    /// <summary>One block thick, without the corners, because they do not touch the pit.</summary>
    private static List<BlockBox> GetStrips(BlockBox box, Sides sides)
    {
        BlockPos min = box.Min;
        BlockPos max = box.Max;
        var strips = new List<BlockBox>
        {
            new BlockBox(new BlockPos(min.X, max.Y + 1, min.Z), new BlockPos(max.X, max.Y + 1, max.Z)),
        };

        if ((sides & Sides.MinX) != 0)
        {
            strips.Add(new BlockBox(new BlockPos(min.X - 1, min.Y, min.Z), new BlockPos(min.X - 1, max.Y, max.Z)));
        }

        if ((sides & Sides.MaxX) != 0)
        {
            strips.Add(new BlockBox(new BlockPos(max.X + 1, min.Y, min.Z), new BlockPos(max.X + 1, max.Y, max.Z)));
        }

        if ((sides & Sides.MinZ) != 0)
        {
            strips.Add(new BlockBox(new BlockPos(min.X, min.Y, min.Z - 1), new BlockPos(max.X, max.Y, min.Z - 1)));
        }

        if ((sides & Sides.MaxZ) != 0)
        {
            strips.Add(new BlockBox(new BlockPos(min.X, min.Y, max.Z + 1), new BlockPos(max.X, max.Y, max.Z + 1)));
        }

        return strips;
    }

    private static void AddColumn(
        ITerrain terrain, BlockTypes types, ReadOnlySpan<byte> blocks, ReadOnlySpan<byte> liquids,
        ChunkPos chunk, int x, int z, BlockBox part, List<WallBlock> walls)
    {
        int size = terrain.ChunkSize;
        int layerSize = size * size;
        int index = ChunkGrid.GetIndex(x, part.Min.Y, z, chunk, size);
        byte? ground = null;

        for (int y = part.Min.Y; y <= part.Max.Y; y++, index += layerSize)
        {
            byte block = blocks[index];
            if (block != 0)
            {
                ground = types.IsDiggable(block) ? block : ground;
            }
            else if (liquids[index] != 0)
            {
                // Remembered, so that deep lakes do not search the same blocks again for every layer.
                ground ??= FindGroundBelow(types, blocks, index, layerSize);
                walls.Add(new WallBlock(new BlockPos(x, y, z), ground.Value));
            }
        }
    }

    /// <summary>Returns 0 if there is only air, or blocks that could not be removed again.</summary>
    private static byte FindGroundBelow(BlockTypes types, ReadOnlySpan<byte> blocks, int index, int layerSize)
    {
        for (int below = index - layerSize; below >= 0; below -= layerSize)
        {
            if (types.IsDiggable(blocks[below]))
            {
                return blocks[below];
            }
        }

        return 0;
    }

    /// <summary>Uses the ground of another wall block. Without any known ground there are no walls.</summary>
    private static List<WallBlock> FillMissingGround(List<WallBlock> walls)
    {
        byte anyGround = walls.Find(wall => wall.Ground != 0).Ground;
        if (anyGround == 0)
        {
            return new List<WallBlock>();
        }

        for (int i = 0; i < walls.Count; i++)
        {
            if (walls[i].Ground == 0)
            {
                walls[i] = new WallBlock(walls[i].Pos, anyGround);
            }
        }

        return walls;
    }
}
