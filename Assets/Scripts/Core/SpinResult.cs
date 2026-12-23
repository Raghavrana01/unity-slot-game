using System.Collections.Generic;

namespace SlotGame.Core
{
    /// <summary>Everything the screen needs to play back one finished spin.</summary>
    public sealed class SpinResult
    {
        /// <summary>The stop each reel lands on, left to right.</summary>
        public IReadOnlyList<int> Stops { get; }

        /// <summary>True when all reels show the same symbol.</summary>
        public bool IsWin { get; }

        /// <summary>Index of the winning symbol, or -1 when the spin lost.</summary>
        public int WinningSymbol { get; }

        /// <summary>Credits won, after any free spin multiplier.</summary>
        public int Payout { get; }

        /// <summary>True when this spin was free, so no bet was taken.</summary>
        public bool WasFreeSpin { get; }

        public int FreeSpinsAwarded { get; }

        public SpinResult(
            IReadOnlyList<int> stops,
            int winningSymbol,
            int payout,
            bool wasFreeSpin,
            int freeSpinsAwarded)
        {
            Stops = stops;
            WinningSymbol = winningSymbol;
            IsWin = winningSymbol >= 0;
            Payout = payout;
            WasFreeSpin = wasFreeSpin;
            FreeSpinsAwarded = freeSpinsAwarded;
        }
    }
}
