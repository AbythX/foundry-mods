using System;

namespace DepositDigger.Core
{
    /// <summary>The settings that apply to one deposit, limited to their allowed ranges.</summary>
    internal readonly struct PitOptions
    {
        public const int MaxMargin = 64;
        public const int MinExtraDepth = -32;
        public const int MaxExtraDepth = 64;
        public const int MaxHeightAboveDeposit = 200;

        public readonly int Margin;
        public readonly int ExtraDepth;
        public readonly bool DigToSurface;
        public readonly int HeightAboveDeposit;

        public PitOptions(int margin, int extraDepth, bool digToSurface, int heightAboveDeposit)
        {
            Margin = Math.Clamp(margin, 0, MaxMargin);
            ExtraDepth = Math.Clamp(extraDepth, MinExtraDepth, MaxExtraDepth);
            DigToSurface = digToSurface;
            HeightAboveDeposit = Math.Clamp(heightAboveDeposit, 0, MaxHeightAboveDeposit);
        }

        public static PitOptions From(IPitSettings settings, bool isReservoir) => new PitOptions(
            settings.Margin,
            isReservoir ? settings.ReservoirExtraDepth : settings.OrePatchExtraDepth,
            settings.DigToSurface,
            settings.HeightAboveDeposit);
    }
}
