namespace ExcavationPlanner.Core.Terrain;

/// <summary>
/// Remembers what the terrain says about each block type, because asking the game for every single block is slow.
/// Only valid for a short time: research changes the answers.
/// </summary>
internal sealed class BlockTypes
{
    private const byte Known = 1;
    private const byte Diggable = 2;
    private const byte TooHard = 4;
    private const byte Building = 8;

    private readonly ITerrain _terrain;
    private readonly byte[] _flags = new byte[256];

    public BlockTypes(ITerrain terrain)
    {
        _terrain = terrain;
        _flags[0] = Known; // Air
    }

    public bool IsDiggable(byte block) => (GetFlags(block) & Diggable) != 0;

    public bool IsTooHard(byte block) => (GetFlags(block) & TooHard) != 0;

    public bool IsBuilding(byte block) => (GetFlags(block) & Building) != 0;

    /// <summary>Only asks for types that exist in the terrain, because the game fails for unused ones.</summary>
    private byte GetFlags(byte block)
    {
        byte flags = _flags[block];
        if (flags != 0)
        {
            return flags;
        }

        flags = Known;
        flags |= _terrain.IsDiggable(block) ? Diggable : (byte)0;
        flags |= _terrain.IsTooHard(block) ? TooHard : (byte)0;
        flags |= _terrain.IsBuilding(block) ? Building : (byte)0;
        _flags[block] = flags;
        return flags;
    }
}
