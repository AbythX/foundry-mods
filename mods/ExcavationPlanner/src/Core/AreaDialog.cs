using System;
using System.Collections.Generic;
using System.Linq;

namespace ExcavationPlanner.Core
{
    /// <summary>
    /// State and behavior of the area selection, without any UI: levels the selected chunks down to a baseline height.
    /// </summary>
    internal sealed class AreaDialog
    {
        private const string SuccessColor = "#7CDB8A";
        private const string WarningColor = "#FFB347";

        private readonly IGame game;
        private readonly ChunkSelection selection = new ChunkSelection();

        /// <summary>The value is null for chunks that are not loaded.</summary>
        private readonly Dictionary<ChunkPos, ChunkLayers> layers = new Dictionary<ChunkPos, ChunkLayers>();

        public AreaDialog(IGame game)
        {
            this.game = game;
            Open();
        }

        /// <summary>The highest layer that stays. Everything above it is dug.</summary>
        public int BaselineY { get; private set; }

        public string Summary { get; private set; }

        public IEnumerable<ChunkPos> SelectedChunks => selection.Chunks;

        /// <summary>
        /// Reads the terrain again, because it may have changed or been loaded since. Without a selection, the baseline
        /// is the ground below the player.
        /// </summary>
        public void Open()
        {
            if (selection.Count == 0)
            {
                BaselineY = ClampBaseline(game.PlayerGroundY);
            }
            Rescan();
            UpdateSummary(null);
        }

        public void Add(ChunkPos from, ChunkPos to)
        {
            bool isAdded = selection.TryAdd(from, to);
            UpdateSummary(isAdded
                ? null
                : Colorize($"That is too much. You can select up to {ChunkSelection.MaxChunks} chunks.", WarningColor));
        }

        public void Remove(ChunkPos from, ChunkPos to)
        {
            selection.Remove(from, to);
            UpdateSummary(null);
        }

        /// <summary>Adds the chunk, or removes it if it is already selected.</summary>
        public void Toggle(ChunkPos chunk)
        {
            if (selection.Contains(chunk))
            {
                Remove(chunk, chunk);
            }
            else
            {
                Add(chunk, chunk);
            }
        }

        public void Clear()
        {
            selection.Clear();
            layers.Clear();
            UpdateSummary(null);
        }

        public void ChangeBaseline(int delta)
        {
            BaselineY = ClampBaseline(BaselineY + delta);
            UpdateSummary(null);
        }

        public void Mark()
        {
            // The terrain may have changed since the last scan.
            Rescan();
            var boxes = new List<BlockBox>();
            foreach (ChunkPos chunk in selection.Chunks)
            {
                ChunkLayers chunkLayers = GetLayers(chunk);
                if (chunkLayers != null && chunkLayers.HighestDiggableY > BaselineY)
                {
                    boxes.Add(GetBox(chunk, BaselineY + 1, chunkLayers.HighestDiggableY));
                }
            }
            if (boxes.Count == 0)
            {
                UpdateSummary(Colorize("Nothing to mark here.", WarningColor));
                return;
            }
            game.SetMiningAreas(boxes, true);
            UpdateSummary(Colorize($"Marking {FormatChunks(boxes.Count)}, one after another.", SuccessColor));
        }

        /// <summary>At any height, because the baseline may have been lower when the marks were made.</summary>
        public void Unmark()
        {
            if (selection.Count == 0)
            {
                UpdateSummary(Colorize("Nothing is selected.", WarningColor));
                return;
            }
            game.SetMiningAreas(
                selection.Chunks.Select(chunk => GetBox(chunk, 0, game.Terrain.Height - 1)).ToList(), false);
            UpdateSummary(Colorize($"Removing all marks from {FormatChunks(selection.Count)}.", SuccessColor));
        }

        /// <summary>The bottom layer always stays, like in <see cref="PitPlan"/>.</summary>
        private int ClampBaseline(int y) => Math.Clamp(y, 0, game.Terrain.Height - 2);

        private BlockBox GetBox(ChunkPos chunk, int minY, int maxY)
        {
            int size = game.Terrain.ChunkSize;
            return BlockBox.FromSize(new BlockPos(chunk.X * size, minY, chunk.Z * size), size, maxY - minY + 1, size);
        }

        private void Rescan() => layers.Clear();

        /// <summary>Scans the chunk if that has not happened yet.</summary>
        private ChunkLayers GetLayers(ChunkPos chunk)
        {
            if (!layers.TryGetValue(chunk, out ChunkLayers found))
            {
                layers[chunk] = found = ChunkLayers.Scan(game.Terrain, chunk);
            }
            return found;
        }

        private void UpdateSummary(string status)
        {
            if (selection.Count == 0)
            {
                Summary = "Drag over the map to select chunks, or click single ones."
                    + "\nCtrl + drag removes them. Drag with the right mouse button to move the map."
                    + (status != null ? "\n" + status : "");
                return;
            }

            int diggable = 0, tooHard = 0, unloaded = 0, withBuildings = 0;
            foreach (ChunkPos chunk in selection.Chunks)
            {
                ChunkLayers chunkLayers = GetLayers(chunk);
                if (chunkLayers == null)
                {
                    unloaded++;
                    continue;
                }
                diggable += chunkLayers.CountDiggableAbove(BaselineY);
                tooHard += chunkLayers.CountTooHardAbove(BaselineY);
                // The ground below a building is only dug if the building is above the first layer to dig.
                if (BaselineY + 2 < game.Terrain.Height
                    && game.HasBuildings(GetBox(chunk, BaselineY + 2, game.Terrain.Height - 1)))
                {
                    withBuildings++;
                }
            }

            string text = $"Selected: {FormatChunks(selection.Count)}\nBlocks to dig: {diggable:N0}";
            if (tooHard > 0)
            {
                text += "\n" + Colorize($"{tooHard:N0} blocks are too hard for your mining level and will stay.", WarningColor);
            }
            if (withBuildings > 0)
            {
                text += "\n" + Colorize($"{FormatChunks(withBuildings)} with buildings above the baseline. "
                    + "The buildings stay, but the ground below them is dug.", WarningColor);
            }
            if (unloaded > 0)
            {
                text += "\n" + Colorize($"{FormatChunks(unloaded)} not loaded and will be skipped. Move closer first.",
                    WarningColor);
            }
            Summary = status == null ? text : text + "\n" + status;
        }

        private static string FormatChunks(int count) => count == 1 ? "1 chunk" : $"{count} chunks";

        private static string Colorize(string text, string color) => $"<color={color}>{text}</color>";
    }
}
