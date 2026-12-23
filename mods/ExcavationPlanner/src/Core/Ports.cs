using System;

namespace DepositDigger.Core
{
    /// <summary>Read access to the terrain. Block 0 is air.</summary>
    internal interface ITerrain
    {
        /// <summary>Width and length of a chunk in blocks.</summary>
        int ChunkSize { get; }

        /// <summary>Height of the world in blocks.</summary>
        int Height { get; }

        /// <summary>
        /// Blocks of a chunk, ordered by x, then z, then y (x + z * ChunkSize + y * ChunkSize²).
        /// Empty if the chunk is not loaded.
        /// </summary>
        ReadOnlySpan<byte> GetChunk(int chunkX, int chunkZ);

        /// <summary>True if the game accepts this block type for marking.</summary>
        bool IsDiggable(byte block);

        /// <summary>True if the block belongs to a building, not to the ground.</summary>
        bool IsBuilding(byte block);
    }

    /// <summary>Stored player settings. Values may be out of range, <see cref="PitOptions"/> limits them.</summary>
    internal interface IPitSettings
    {
        int Margin { get; set; }
        int OrePatchExtraDepth { get; set; }
        int ReservoirExtraDepth { get; set; }
        bool DigToSurface { get; set; }
        int HeightAboveDeposit { get; set; }
    }

    /// <summary>Everything else the core needs from the game.</summary>
    internal interface IGame
    {
        ITerrain Terrain { get; }
        bool IsResearchUnlocked { get; }

        /// <summary>Adds or removes excavation marks in the box.</summary>
        void SetMiningArea(BlockBox box, bool mark);
    }
}
