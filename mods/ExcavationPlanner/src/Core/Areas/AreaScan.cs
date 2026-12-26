using System;
using System.Collections.Generic;
using System.Linq;

using ExcavationPlanner.Core.Liquids;
using ExcavationPlanner.Core.Shared;
using ExcavationPlanner.Core.Terrain;

namespace ExcavationPlanner.Core.Areas;

/// <summary>
/// What is above the baseline in the selected chunks. Remembers everything until <see cref="Reset"/>, so that a click only
/// reads what it changed: there can be thousands of chunks.
/// </summary>
internal sealed class AreaScan
{
    private readonly IGame _game;

    /// <summary>The value is null for chunks that are not loaded.</summary>
    private readonly Dictionary<ChunkPos, ChunkLayers> _layers = new Dictionary<ChunkPos, ChunkLayers>();

    /// <summary>Whether there are buildings above the current baseline.</summary>
    private readonly Dictionary<ChunkPos, bool> _buildings = new Dictionary<ChunkPos, bool>();

    /// <summary>Trees and rocks that reach above the current baseline.</summary>
    private readonly Dictionary<ChunkPos, IReadOnlyList<ulong>> _treesAndRocks =
        new Dictionary<ChunkPos, IReadOnlyList<ulong>>();

    private readonly Dictionary<ChunkPos, bool> _edges = new Dictionary<ChunkPos, bool>();

    private BlockTypes _types;
    private bool _countLiquids;

    public AreaScan(IGame game)
    {
        _game = game;
    }

    /// <summary>The highest layer that stays. Everything above it is dug.</summary>
    public int BaselineY { get; private set; }

    /// <summary>Forgets everything, because the terrain may have changed.</summary>
    public void Reset(bool countLiquids)
    {
        _layers.Clear();
        _buildings.Clear();
        _treesAndRocks.Clear();
        _edges.Clear();
        _types = new BlockTypes(_game.Terrain);
        _countLiquids = countLiquids;
    }

    /// <summary>The bottom layer always stays, like in <see cref="Deposits.PitPlan"/>.</summary>
    public void SetBaseline(int y)
    {
        int oldY = BaselineY;
        BaselineY = Math.Clamp(y, 0, _game.Terrain.Height - 2);

        // A higher baseline never adds buildings, and a lower one never removes any.
        bool isStillKnown = BaselineY < oldY;
        foreach (ChunkPos chunk in _buildings.Where(entry => entry.Value != isStillKnown).Select(entry => entry.Key).ToList())
        {
            _buildings.Remove(chunk);
        }

        // Same for trees and rocks, but a lower baseline can add some everywhere.
        foreach (ChunkPos chunk in _treesAndRocks.Where(entry => isStillKnown || entry.Value.Count > 0)
            .Select(entry => entry.Key).ToList())
        {
            _treesAndRocks.Remove(chunk);
        }
    }

    /// <summary>Returns null if the chunk is not loaded.</summary>
    public ChunkLayers GetLayers(ChunkPos chunk)
    {
        if (!_layers.TryGetValue(chunk, out ChunkLayers found))
        {
            _layers[chunk] = found = ChunkLayers.Scan(_game.Terrain, _types, chunk, _countLiquids);
        }

        return found;
    }

    /// <summary>The ground below a building is only dug if the building is above the first layer to dig.</summary>
    public bool LosesGroundBelowBuildings(ChunkPos chunk)
    {
        if (!_buildings.TryGetValue(chunk, out bool found))
        {
            int highestY = _game.Terrain.Height - 1;
            _buildings[chunk] = found = BaselineY + 2 <= highestY
                && _game.HasBuildings(chunk.GetBox(_game.Terrain, BaselineY + 2, highestY));
        }

        return found;
    }

    /// <summary>Also those that stand on the baseline, or below it if they are high enough.</summary>
    private IReadOnlyList<ulong> FindTreesAndRocks(ChunkPos chunk)
    {
        if (!_treesAndRocks.TryGetValue(chunk, out IReadOnlyList<ulong> found))
        {
            _treesAndRocks[chunk] = found = _game.FindTreesAndRocks(
                chunk.GetBox(_game.Terrain, BaselineY + 1, _game.Terrain.Height - 1));
        }

        return found;
    }

    private bool IsAtEdge(ChunkPos chunk)
    {
        if (!_edges.TryGetValue(chunk, out bool found))
        {
            _edges[chunk] = found = WorldEdge.IsAtEdge(_game.Terrain, chunk);
        }

        return found;
    }

    /// <summary>Adds up all chunks, and collects what can be dug.</summary>
    public Totals GetTotals(IReadOnlyList<ChunkPos> chunks, bool buildWalls)
    {
        var totals = new Totals();
        var treesAndRocks = new HashSet<ulong>(); // One can reach into several chunks.
        foreach (ChunkPos chunk in chunks)
        {
            ChunkLayers layers = GetLayers(chunk);
            if (layers == null)
            {
                totals.UnloadedChunks++;
                continue;
            }

            int diggableBlocks = layers.CountDiggableAbove(BaselineY);
            bool isAtEdge = IsAtEdge(chunk);
            if (isAtEdge)
            {
                totals.EdgeChunks++;
            }
            else
            {
                totals.ChunksToDelete.Add(chunk);
                totals.DeletableBlocks += diggableBlocks;
                totals.LiquidBlocks += layers.CountLiquidAbove(BaselineY);
                treesAndRocks.UnionWith(FindTreesAndRocks(chunk));
            }

            totals.DiggableBlocks += diggableBlocks;
            totals.TooHardBlocks += layers.CountTooHardAbove(BaselineY);
            if (layers.HighestDiggableY > BaselineY)
            {
                BlockBox box = chunk.GetBox(_game.Terrain, BaselineY + 1, layers.HighestDiggableY);
                totals.BoxesToDig.Add(box);
                if (!isAtEdge)
                {
                    totals.BoxesToDelete.Add(box);
                }
            }

            if (LosesGroundBelowBuildings(chunk))
            {
                totals.ChunksWithBuildings++;
            }
        }

        totals.TreesAndRocks.AddRange(treesAndRocks);
        totals.WallBlocks = buildWalls
            ? LiquidWalls.Find(_game.Terrain, totals.ChunksToDelete, BaselineY + 1).Count
            : 0;
        return totals;
    }

    /// <summary>Everything except <see cref="UnloadedChunks"/> is only about loaded chunks.</summary>
    public sealed class Totals
    {
        public int DiggableBlocks;

        /// <summary>The part of <see cref="DiggableBlocks"/> that is not in <see cref="EdgeChunks"/>.</summary>
        public int DeletableBlocks;
        public int TooHardBlocks;

        /// <summary>Without those in <see cref="EdgeChunks"/>.</summary>
        public int LiquidBlocks;
        public int WallBlocks;
        public int UnloadedChunks;
        public int ChunksWithBuildings;

        /// <summary>Chunks where nothing can be deleted, see <see cref="WorldEdge"/>.</summary>
        public int EdgeChunks;

        /// <summary>IDs of what reaches above the baseline. Without those in <see cref="EdgeChunks"/>, to be safe.</summary>
        public readonly List<ulong> TreesAndRocks = new List<ulong>();

        public readonly List<ChunkPos> ChunksToDelete = new List<ChunkPos>();

        /// <summary>One box per chunk with something to dig.</summary>
        public readonly List<BlockBox> BoxesToDig = new List<BlockBox>();

        /// <summary>The same without <see cref="EdgeChunks"/>.</summary>
        public readonly List<BlockBox> BoxesToDelete = new List<BlockBox>();
    }
}
