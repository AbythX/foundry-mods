using System;
using System.Collections.Generic;

namespace ExcavationPlanner.Core
{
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
        /// The walls are outside the box. The result only depends on the terrain, so it is the same for all players.
        /// </summary>
        public static List<WallBlock> Find(ITerrain terrain, BlockBox box)
        {
            var walls = new List<WallBlock>();
            AddWalls(terrain, box, Sides.All, walls, new bool?[256]);
            return FillMissingGround(walls);
        }

        /// <summary>
        /// Same for whole chunks, from the given height up to the top of the world. Only at the outer edge, so there are
        /// no walls between the chunks.
        /// </summary>
        public static List<WallBlock> Find(ITerrain terrain, IReadOnlyCollection<ChunkPos> chunks, int minY)
        {
            var selected = new HashSet<ChunkPos>(chunks);
            var walls = new List<WallBlock>();
            var isDiggable = new bool?[256];
            foreach (ChunkPos chunk in chunks)
            {
                Sides sides = GetOuterSides(chunk, selected);
                if (sides != Sides.None)
                {
                    AddWalls(terrain, chunk.GetBox(terrain, minY, terrain.Height - 1), sides, walls, isDiggable);
                }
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
            if (!selected.Contains(new ChunkPos(chunk.X - 1, chunk.Z))) sides |= Sides.MinX;
            if (!selected.Contains(new ChunkPos(chunk.X + 1, chunk.Z))) sides |= Sides.MaxX;
            if (!selected.Contains(new ChunkPos(chunk.X, chunk.Z - 1))) sides |= Sides.MinZ;
            if (!selected.Contains(new ChunkPos(chunk.X, chunk.Z + 1))) sides |= Sides.MaxZ;
            return sides;
        }

        private static void AddWalls(ITerrain terrain, BlockBox box, Sides sides, List<WallBlock> walls, bool?[] isDiggable)
        {
            int size = terrain.ChunkSize;
            int minX = box.Min.X - 1, maxX = box.Max.X + 1;
            int minZ = box.Min.Z - 1, maxZ = box.Max.Z + 1;

            for (int chunkZ = TerrainScan.FloorDivide(minZ, size); chunkZ <= TerrainScan.FloorDivide(maxZ, size); chunkZ++)
            {
                for (int chunkX = TerrainScan.FloorDivide(minX, size); chunkX <= TerrainScan.FloorDivide(maxX, size); chunkX++)
                {
                    ReadOnlySpan<byte> blocks = terrain.GetChunk(chunkX, chunkZ);
                    ReadOnlySpan<byte> liquids = terrain.GetLiquids(chunkX, chunkZ);
                    if (blocks.IsEmpty || liquids.IsEmpty)
                    {
                        continue;
                    }
                    int toZ = Math.Min(maxZ, chunkZ * size + size - 1);
                    int toX = Math.Min(maxX, chunkX * size + size - 1);
                    for (int z = Math.Max(minZ, chunkZ * size); z <= toZ; z++)
                    {
                        for (int x = Math.Max(minX, chunkX * size); x <= toX; x++)
                        {
                            bool isBesideX = x == minX || x == maxX;
                            bool isBesideZ = z == minZ || z == maxZ;
                            if (isBesideX && isBesideZ)
                            {
                                continue; // Corners do not touch the pit.
                            }
                            if ((x == minX && (sides & Sides.MinX) == 0) || (x == maxX && (sides & Sides.MaxX) == 0)
                                || (z == minZ && (sides & Sides.MinZ) == 0) || (z == maxZ && (sides & Sides.MaxZ) == 0))
                            {
                                continue;
                            }
                            // Beside the pit over its whole height, otherwise only the layer on top of it.
                            bool isSide = isBesideX || isBesideZ;
                            int fromY = isSide ? box.Min.Y : box.Max.Y + 1;
                            int toY = Math.Min(isSide ? box.Max.Y : box.Max.Y + 1, terrain.Height - 1);
                            int column = x - chunkX * size + (z - chunkZ * size) * size;
                            for (int y = Math.Max(fromY, 0); y <= toY; y++)
                            {
                                int index = column + y * size * size;
                                if (blocks[index] != 0 || liquids[index] == 0)
                                {
                                    continue;
                                }
                                walls.Add(new WallBlock(
                                    new BlockPos(x, y, z), FindGroundBelow(terrain, blocks, index, isDiggable)));
                            }
                        }
                    }
                }
            }
        }

        /// <summary>Returns 0 if there is only air, or blocks that could not be removed again.</summary>
        private static byte FindGroundBelow(ITerrain terrain, ReadOnlySpan<byte> blocks, int index, bool?[] isDiggable)
        {
            int layer = terrain.ChunkSize * terrain.ChunkSize;
            for (int below = index - layer; below >= 0; below -= layer)
            {
                byte block = blocks[below];
                if (block != 0 && (isDiggable[block] ??= terrain.IsDiggable(block)))
                {
                    return block;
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
}
