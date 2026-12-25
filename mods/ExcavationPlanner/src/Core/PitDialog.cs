using System;
using System.Collections.Generic;
using System.Linq;

namespace ExcavationPlanner.Core
{
    /// <summary>State and behavior of the popup, without any UI. The view shows <see cref="Content"/>.</summary>
    internal sealed class PitDialog
    {
        public const string ResearchName = "Excavation Planning";

        private const string SuccessColor = "#7CDB8A";
        private const string WarningColor = "#FFB347";
        private const string DangerColor = "#FF7B6B";

        /// <summary>What the view shows. The setting values are only valid if the controls are shown.</summary>
        public struct ViewContent
        {
            public string Header;
            public string Summary;
            public bool ShowControls;
            public int Margin;
            public int ExtraDepth;
            public string TopLabel;
            public bool ShowHeight;
            public int HeightAboveDeposit;

            /// <summary>Shows everything about deleting: the button and its checkboxes.</summary>
            public bool ShowDelete;
            public bool DeleteLiquids;

            /// <summary>Only shown if <see cref="DeleteLiquids"/> is set.</summary>
            public bool BuildLiquidWalls;
            public string DeleteLabel;
        }

        private readonly IGame game;
        private readonly IPitSettings settings;
        private readonly MarkMemory memory;
        private readonly Deposit deposit;
        private PitPlan plan;

        /// <summary>True after the first click on "Delete". Everything except a second one resets it.</summary>
        private bool isDeletePending;

        public ViewContent Content { get; private set; }

        public PitDialog(IGame game, IPitSettings settings, MarkMemory memory, Deposit deposit)
        {
            this.game = game;
            this.settings = settings;
            this.memory = memory;
            this.deposit = deposit;
            Refresh();
        }

        private PitOptions Options => PitOptions.From(settings, deposit.Kind);

        public void ChangeMargin(int delta)
        {
            settings.Margin = Math.Clamp(Options.Margin + delta, 0, PitOptions.MaxMargin);
            Refresh();
        }

        public void ChangeExtraDepth(int delta)
        {
            int depth = PitOptions.ClampExtraDepth(Options.ExtraDepth + delta, deposit.Kind);
            switch (deposit.Kind)
            {
                case DepositKind.Reservoir:
                    settings.ReservoirExtraDepth = depth;
                    break;
                case DepositKind.OreVein:
                    settings.OreVeinExtraDepth = depth;
                    break;
                default:
                    settings.OrePatchExtraDepth = depth;
                    break;
            }
            Refresh();
        }

        public void ToggleDigToSurface()
        {
            settings.DigToSurface = !settings.DigToSurface;
            Refresh();
        }

        public void ChangeHeightAboveDeposit(int delta)
        {
            settings.HeightAboveDeposit =
                Math.Clamp(Options.HeightAboveDeposit + delta, 0, PitOptions.MaxHeightAboveDeposit);
            Refresh();
        }

        public void ToggleDeleteLiquids()
        {
            settings.DeleteLiquids = !settings.DeleteLiquids;
            Refresh();
        }

        public void ToggleLiquidWalls()
        {
            settings.BuildLiquidWalls = !settings.BuildLiquidWalls;
            Refresh();
        }

        public void Mark()
        {
            // The terrain may have changed since the last refresh.
            UpdatePlan();
            if (plan == null || plan.Terrain.DiggableBlocks == 0)
            {
                UpdateContent(Colorize("Nothing to mark here.", WarningColor));
                return;
            }
            game.SetMiningArea(plan.Box, true);
            memory.Remember(deposit.Id, plan.Box);
            UpdateContent(Colorize("Marked for excavation.", SuccessColor));
        }

        public void Unmark()
        {
            UpdatePlan();
            if (plan != null)
            {
                game.SetMiningArea(plan.FullBox, false);
                foreach (BlockBox box in GetEarlierMarks())
                {
                    game.SetMiningArea(box, false);
                }
                memory.Forget(deposit.Id);
            }
            UpdateContent(Colorize("Marks removed from this area.", SuccessColor));
        }

        /// <summary>The first call asks for confirmation, the second one deletes.</summary>
        public void Delete()
        {
            bool isConfirmed = isDeletePending;
            UpdatePlan();
            // The setting may have changed while the popup was open.
            if (!settings.AllowDelete)
            {
                UpdateContent(null);
                return;
            }
            if (plan == null || (plan.Terrain.DiggableBlocks == 0 && plan.Terrain.LiquidBlocks == 0))
            {
                UpdateContent(Colorize("Nothing to delete here.", WarningColor));
                return;
            }
            if (!isConfirmed)
            {
                isDeletePending = true;
                string liquids = plan.Terrain.LiquidBlocks > 0 ? $", and {plan.Terrain.LiquidBlocks:N0} blocks of liquid" : "";
                string walls = plan.WallBlocks > 0 ? $" It also places {plan.WallBlocks:N0} wall blocks around the pit." : "";
                UpdateContent(Colorize($"This deletes {plan.Terrain.DiggableBlocks:N0} blocks, with trees and rocks on them{liquids}, "
                    + $"for good. You get no items.{walls} Click again to delete.", DangerColor));
                return;
            }
            // First, so that they do not flow into the new pit.
            if (plan.Terrain.LiquidBlocks > 0 || plan.WallBlocks > 0)
            {
                game.DeleteLiquids(plan.FullBox, buildWalls: plan.WallBlocks > 0);
            }
            if (plan.Terrain.DiggableBlocks > 0)
            {
                game.DeleteTerrain(new[] { plan.Box });
            }
            UpdateContent(Colorize("Deleting. This can take a while.", SuccessColor));
        }

        /// <summary>Remembered boxes that the current settings do not fully cover, for example after reducing the margin.</summary>
        private List<BlockBox> GetEarlierMarks() => memory.Get(deposit.Id)
            .Where(box => !plan.FullBox.Contains(box, tolerance: 0)).ToList();

        private void Refresh()
        {
            UpdatePlan();
            UpdateContent(null);
        }

        private void UpdatePlan()
        {
            isDeletePending = false;
            plan = GetHint() == null ? PitPlan.Create(deposit, Options, game.Terrain) : null;
        }

        /// <summary>The status is only shown if the deposit can be excavated.</summary>
        private void UpdateContent(string status)
        {
            if (plan == null)
            {
                Content = new ViewContent { Header = $"<b>{deposit.Name}</b>", Summary = GetHint() };
                return;
            }

            PitOptions options = Options;
            Content = new ViewContent
            {
                Header = FormatHeader(),
                Summary = FormatSummary(status),
                ShowControls = true,
                Margin = options.Margin,
                ExtraDepth = options.ExtraDepth,
                TopLabel = options.DigToSurface ? "Up to the surface" : "Fixed height",
                ShowHeight = !options.DigToSurface,
                HeightAboveDeposit = options.HeightAboveDeposit,
                ShowDelete = settings.AllowDelete,
                DeleteLiquids = options.DeleteLiquids,
                BuildLiquidWalls = options.BuildLiquidWalls,
                DeleteLabel = isDeletePending ? "Really delete?" : "Delete",
            };
        }

        /// <summary>Explains why the deposit cannot be excavated, or returns null if it can.</summary>
        private string GetHint()
        {
            if (!deposit.IsReachable)
            {
                return $"This deposit is out of reach.\nMining force required: {deposit.RequiredMiningLevel}";
            }
            if (!game.IsResearchUnlocked)
            {
                return $"Research <b>{ResearchName}</b> to mark the terrain around ore patches, reservoirs and ore veins for excavation.";
            }
            return null;
        }

        private string FormatHeader()
        {
            BlockBox box = deposit.Box;
            return $"<b>{deposit.Name}</b>\n<size=80%>Size: {box.SizeX} x {box.SizeZ}, "
                + $"height {box.Min.Y} to {box.Max.Y}"
                + (deposit.Contents != null ? $", {deposit.Contents}" : "") + "</size>";
        }

        private string FormatSummary(string status)
        {
            BlockBox box = plan.Box;
            TerrainScan.Result terrain = plan.Terrain;
            string text = $"Pit: {box.SizeX} x {box.SizeZ}, height {box.Min.Y} to {box.Max.Y} ({box.SizeY} layers)"
                + $"\nBlocks to dig: {terrain.DiggableBlocks:N0}";
            if (deposit.Kind == DepositKind.OreVein)
            {
                text += $"\nExtra depth 0 is the bottom of the world. The highest drill points are at height {deposit.FirstDrillRowY}.";
            }
            if (terrain.TooHardBlocks > 0)
            {
                text += "\n" + Colorize($"{terrain.TooHardBlocks:N0} blocks are too hard for your mining level and will stay.",
                    WarningColor);
            }
            if (terrain.LiquidBlocks > 0)
            {
                text += $"\nLiquid to delete: {terrain.LiquidBlocks:N0} blocks."
                    + (Options.BuildLiquidWalls ? "" : " Liquid outside the pit can flow back in.");
            }
            if (plan.WallBlocks > 0)
            {
                text += $"\nWalls to keep liquids out: {plan.WallBlocks:N0} blocks.";
            }
            if (terrain.LoadedChunks < terrain.TotalChunks)
            {
                text += "\n" + Colorize($"Only {terrain.LoadedChunks} of {terrain.TotalChunks} chunks are loaded. "
                    + "The rest will be skipped, so move closer first.", WarningColor);
            }
            if (GetEarlierMarks().Count > 0)
            {
                text += "\nUnmark also clears the larger area you marked before.";
            }
            if (status != null)
            {
                text += "\n" + status;
            }
            return text;
        }

        private static string Colorize(string text, string color) => $"<color={color}>{text}</color>";
    }
}
