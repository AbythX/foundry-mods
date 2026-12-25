using System;
using System.Runtime.InteropServices;

namespace ExcavationPlanner.Core.Terrain;

/// <summary>Reads blocks eight at a time. Most of the terrain is air, or large areas of the same block.</summary>
internal static class BlockSpans
{
    private const ulong LowestBitOfEachByte = 0x0101010101010101;

    /// <summary>True if there is only air, or no liquid.</summary>
    public static bool IsEmpty(ReadOnlySpan<byte> blocks)
    {
        ReadOnlySpan<ulong> groups = MemoryMarshal.Cast<byte, ulong>(blocks);
        foreach (ulong group in groups)
        {
            if (group != 0)
            {
                return false;
            }
        }

        foreach (byte block in blocks.Slice(groups.Length * sizeof(ulong)))
        {
            if (block != 0)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Adds the number of blocks of each type to the counts, which need 256 entries.</summary>
    public static void Count(ReadOnlySpan<byte> blocks, int[] counts)
    {
        ReadOnlySpan<ulong> groups = MemoryMarshal.Cast<byte, ulong>(blocks);
        for (int i = 0; i < groups.Length; i++)
        {
            ulong group = groups[i];
            byte first = (byte)group;
            if (group == first * LowestBitOfEachByte)
            {
                counts[first] += sizeof(ulong);
                continue;
            }

            for (int shift = 0; shift < 64; shift += 8)
            {
                counts[(byte)(group >> shift)]++;
            }
        }

        foreach (byte block in blocks.Slice(groups.Length * sizeof(ulong)))
        {
            counts[block]++;
        }
    }

    /// <summary>Number of air blocks with any amount of liquid.</summary>
    public static int CountLiquids(ReadOnlySpan<byte> blocks, ReadOnlySpan<byte> liquids)
    {
        if (IsEmpty(liquids))
        {
            return 0;
        }

        int count = 0;
        for (int i = 0; i < liquids.Length; i++)
        {
            if (liquids[i] != 0 && blocks[i] == 0)
            {
                count++;
            }
        }

        return count;
    }
}
