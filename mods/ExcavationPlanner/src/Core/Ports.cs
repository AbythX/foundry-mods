using System;
using System.Collections.Generic;

namespace ExcavationPlanner.Core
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

        /// <summary>
        /// Amount of liquid in every block of a chunk, in the same order as <see cref="GetChunk"/>. 0 is none.
        /// Empty if there is no liquid data for the chunk.
        /// </summary>
        ReadOnlySpan<byte> GetLiquids(int chunkX, int chunkZ);

        /// <summary>True if the game accepts this block type for marking.</summary>
        bool IsDiggable(byte block);

        /// <summary>True if the block could be dug with a higher mining level.</summary>
        bool IsTooHard(byte block);

        /// <summary>True if the block belongs to a building, not to the ground.</summary>
        bool IsBuilding(byte block);
    }

    /// <summary>Stored player settings. Values may be out of range, <see cref="PitOptions"/> limits them.</summary>
    internal interface IPitSettings
    {
        int Margin { get; set; }
        int OrePatchExtraDepth { get; set; }
        int ReservoirExtraDepth { get; set; }
        int OreVeinExtraDepth { get; set; }
        bool DigToSurface { get; set; }
        int HeightAboveDeposit { get; set; }

        /// <summary>How many chunks can be selected on the map.</summary>
        int MaxAreaChunks { get; }

        /// <summary>If this is off, nothing can be deleted and the popup does not offer it.</summary>
        bool AllowDelete { get; }
        bool DeleteLiquids { get; set; }
        bool BuildLiquidWalls { get; set; }
    }

    /// <summary>Everything else the core needs from the game.</summary>
    internal interface IGame
    {
        ITerrain Terrain { get; }
        bool IsResearchUnlocked { get; }

        /// <summary>Adds or removes excavation marks in the box.</summary>
        void SetMiningArea(BlockBox box, bool mark);

        /// <summary>Same for many boxes. Spreads them over time, because the game checks every block of a box at once.</summary>
        void SetMiningAreas(IReadOnlyList<BlockBox> boxes, bool mark);

        /// <summary>Height of the block the player stands on.</summary>
        int PlayerGroundY { get; }

        /// <summary>True if a building touches the box. Trees and rocks do not count.</summary>
        bool HasBuildings(BlockBox box);

        /// <summary>
        /// Starts to delete everything diggable in the boxes, one after another, and trees and rocks on it. Gives no items.
        /// </summary>
        void DeleteTerrain(IReadOnlyList<BlockBox> boxes);

        /// <summary>
        /// Deletes all liquids in the box at once. The walls of <see cref="Core.LiquidWalls"/> keep the others out.
        /// </summary>
        void DeleteLiquids(BlockBox box, bool buildWalls);

        /// <summary>Same for whole chunks, from the given height up to the top of the world.</summary>
        void DeleteLiquids(IReadOnlyList<ChunkPos> chunks, int minY, bool buildWalls);
    }
}
