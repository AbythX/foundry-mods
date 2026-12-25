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
        private const string DangerColor = "#FF7B6B";

        private readonly IGame game;
        private readonly IPitSettings settings;
        private readonly ChunkSelection selection = new ChunkSelection();

        /// <summary>The value is null for chunks that are not loaded.</summary>
        private readonly Dictionary<ChunkPos, ChunkLayers> layers = new Dictionary<ChunkPos, ChunkLayers>();

        /// <summary>Whether there are buildings above the current baseline. Looking that up is slow for large areas.</summary>
        private readonly Dictionary<ChunkPos, bool> buildings = new Dictionary<ChunkPos, bool>();

        /// <summary>True after the first click on "Delete". Everything except a second one resets it.</summary>
        private bool isDeletePending;

        public AreaDialog(IGame game, IPitSettings settings)
        {
            this.game = game;
            this.settings = settings;
            Open();
        }

        /// <summary>The highest layer that stays. Everything above it is dug.</summary>
        public int BaselineY { get; private set; }

        public string Summary { get; private set; }

        /// <summary>Shows everything about deleting: the button and its checkboxes.</summary>
        public bool ShowDelete => settings.AllowDelete;

        public bool DeleteLiquids => settings.AllowDelete && settings.DeleteLiquids;

        /// <summary>Only together with <see cref="DeleteLiquids"/>.</summary>
        public bool BuildLiquidWalls => DeleteLiquids && settings.BuildLiquidWalls;

        public string DeleteLabel => isDeletePending ? "Really delete?" : "Delete";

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
            int limit = Math.Clamp(settings.MaxAreaChunks, ChunkSelection.LowestLimit, ChunkSelection.HighestLimit);
            bool isAdded = selection.TryAdd(from, to, limit);
            UpdateSummary(isAdded
                ? null
                : Colorize($"That is too much. You can select up to {limit:N0} chunks. "
                    + (limit < ChunkSelection.HighestLimit ? "The mod settings can raise this." : ""), WarningColor));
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
            Rescan();
            UpdateSummary(null);
        }

        public void ChangeBaseline(int delta)
        {
            BaselineY = ClampBaseline(BaselineY + delta);
            buildings.Clear();
            UpdateSummary(null);
        }

        public void ToggleDeleteLiquids()
        {
            settings.DeleteLiquids = !settings.DeleteLiquids;
            // Liquids are only counted if they are deleted.
            Rescan();
            UpdateSummary(null);
        }

        public void ToggleLiquidWalls()
        {
            settings.BuildLiquidWalls = !settings.BuildLiquidWalls;
            UpdateSummary(null);
        }

        public void Mark()
        {
            // The terrain may have changed since the last scan.
            Rescan();
            List<BlockBox> boxes = GetBoxesToDig();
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

        /// <summary>The first call asks for confirmation, the second one deletes.</summary>
        public void Delete()
        {
            bool isConfirmed = isDeletePending;
            // The terrain and the setting may have changed since the last scan.
            Rescan();
            if (!settings.AllowDelete)
            {
                UpdateSummary(null);
                return;
            }

            List<BlockBox> boxes = GetBoxesToDig();
            List<ChunkPos> loaded = GetLoadedChunks();
            int liquid = loaded.Sum(chunk => GetLayers(chunk).CountLiquidAbove(BaselineY));
            int walls = CountWalls(loaded);
            if (boxes.Count == 0 && liquid == 0)
            {
                UpdateSummary(Colorize("Nothing to delete here.", WarningColor));
                return;
            }
            if (!isConfirmed)
            {
                int blocks = loaded.Sum(chunk => GetLayers(chunk).CountDiggableAbove(BaselineY));
                UpdateSummary(Colorize($"This deletes {blocks:N0} blocks, with trees and rocks on them"
                    + (liquid > 0 ? $", and {liquid:N0} blocks of liquid" : "") + ", for good. You get no items."
                    + (walls > 0 ? $" It also places {walls:N0} wall blocks around the area." : "")
                    + " Click again to delete.", DangerColor));
                isDeletePending = true;
                return;
            }
            // First, so that they do not flow into the new pit.
            if (liquid > 0 || walls > 0)
            {
                game.DeleteLiquids(loaded, BaselineY + 1, buildWalls: walls > 0);
            }
            if (boxes.Count > 0)
            {
                game.DeleteTerrain(boxes);
            }
            UpdateSummary(Colorize("Deleting, chunk by chunk. This can take several minutes and stops if you leave the world.",
                SuccessColor));
        }

        /// <summary>One box per loaded chunk with something to dig.</summary>
        private List<BlockBox> GetBoxesToDig() => GetLoadedChunks()
            .Where(chunk => GetLayers(chunk).HighestDiggableY > BaselineY)
            .Select(chunk => GetBox(chunk, BaselineY + 1, GetLayers(chunk).HighestDiggableY)).ToList();

        private List<ChunkPos> GetLoadedChunks() => selection.Chunks.Where(chunk => GetLayers(chunk) != null).ToList();

        private int CountWalls(IReadOnlyCollection<ChunkPos> chunks) =>
            BuildLiquidWalls ? LiquidWalls.Find(game.Terrain, chunks, BaselineY + 1).Count : 0;

        /// <summary>The bottom layer always stays, like in <see cref="PitPlan"/>.</summary>
        private int ClampBaseline(int y) => Math.Clamp(y, 0, game.Terrain.Height - 2);

        private BlockBox GetBox(ChunkPos chunk, int minY, int maxY) => chunk.GetBox(game.Terrain, minY, maxY);

        private void Rescan()
        {
            layers.Clear();
            buildings.Clear();
        }

        /// <summary>The ground below a building is only dug if the building is above the first layer to dig.</summary>
        private bool LosesGroundBelowBuildings(ChunkPos chunk)
        {
            if (!buildings.TryGetValue(chunk, out bool found))
            {
                buildings[chunk] = found = BaselineY + 2 < game.Terrain.Height
                    && game.HasBuildings(GetBox(chunk, BaselineY + 2, game.Terrain.Height - 1));
            }
            return found;
        }

        /// <summary>Scans the chunk if that has not happened yet.</summary>
        private ChunkLayers GetLayers(ChunkPos chunk)
        {
            if (!layers.TryGetValue(chunk, out ChunkLayers found))
            {
                layers[chunk] = found = ChunkLayers.Scan(game.Terrain, chunk, DeleteLiquids);
            }
            return found;
        }

        private void UpdateSummary(string status)
        {
            isDeletePending = false;
            if (selection.Count == 0)
            {
                Summary = "Drag over the map to select chunks, or click single ones."
                    + "\nCtrl + drag removes them. Drag with the right mouse button to move the map."
                    + (status != null ? "\n" + status : "");
                return;
            }

            int diggable = 0, tooHard = 0, liquid = 0, unloaded = 0, withBuildings = 0;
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
                liquid += chunkLayers.CountLiquidAbove(BaselineY);
                if (LosesGroundBelowBuildings(chunk))
                {
                    withBuildings++;
                }
            }

            string text = $"Selected: {FormatChunks(selection.Count)}\nBlocks to dig: {diggable:N0}";
            if (tooHard > 0)
            {
                text += "\n" + Colorize($"{tooHard:N0} blocks are too hard for your mining level and will stay.", WarningColor);
            }
            if (liquid > 0)
            {
                text += $"\nLiquid to delete: {liquid:N0} blocks."
                    + (BuildLiquidWalls ? "" : " Liquid outside the area can flow back in.");
            }
            int walls = CountWalls(GetLoadedChunks());
            if (walls > 0)
            {
                text += $"\nWalls to keep liquids out: {walls:N0} blocks.";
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

        private static string FormatChunks(int count) => count == 1 ? "1 chunk" : $"{count:N0} chunks";

        private static string Colorize(string text, string color) => $"<color={color}>{text}</color>";
    }
}
