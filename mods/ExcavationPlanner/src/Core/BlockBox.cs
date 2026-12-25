namespace ExcavationPlanner.Core
{
    /// <summary>Block position in world coordinates. Y is up.</summary>
    internal readonly struct BlockPos
    {
        public readonly int X;
        public readonly int Y;
        public readonly int Z;

        public BlockPos(int x, int y, int z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public override string ToString() => $"({X}, {Y}, {Z})";
    }

    /// <summary>Box of blocks. Both corners are inclusive.</summary>
    internal readonly struct BlockBox
    {
        public readonly BlockPos Min;
        public readonly BlockPos Max;

        public BlockBox(BlockPos min, BlockPos max)
        {
            Min = min;
            Max = max;
        }

        public static BlockBox FromSize(BlockPos min, int sizeX, int sizeY, int sizeZ) =>
            new BlockBox(min, new BlockPos(min.X + sizeX - 1, min.Y + sizeY - 1, min.Z + sizeZ - 1));

        public int SizeX => Max.X - Min.X + 1;
        public int SizeY => Max.Y - Min.Y + 1;
        public int SizeZ => Max.Z - Min.Z + 1;
        public bool IsEmpty => SizeX <= 0 || SizeY <= 0 || SizeZ <= 0;

        /// <summary>True if the other box is inside this one, allowing it to stick out by the tolerance.</summary>
        public bool Contains(BlockBox other, int tolerance) =>
            other.Min.X >= Min.X - tolerance && other.Max.X <= Max.X + tolerance
            && other.Min.Y >= Min.Y - tolerance && other.Max.Y <= Max.Y + tolerance
            && other.Min.Z >= Min.Z - tolerance && other.Max.Z <= Max.Z + tolerance;

        public override string ToString() => $"{Min}..{Max}";
    }
}
