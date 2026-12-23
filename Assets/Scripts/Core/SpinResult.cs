using System.Collections.Generic;

namespace SlotGame.Core
{
    /// <summary>Everything the screen needs to play back one finished spin.</summary>
    public sealed class SpinResult
    {
        /// <summary>The stop each reel lands on, left to right.</summary>
        public IReadOnlyList<int> Stops { get; internal set; }

        /// <summary>Index of the winning symbol, or -1 when the spin lost.</summary>
        public int WinningSymbol { get; internal set; } = -1;

        /// <summary>True when all reels show the same symbol.</summary>
        public bool IsWin => WinningSymbol >= 0;

        /// <summary>True when the last reel stopped one place away from completing a win.</summary>
        public bool IsNearMiss { get; internal set; }

        /// <summary>Credits this spin was played for.</summary>
        public long Bet { get; internal set; }

        /// <summary>True when this spin was free, so no bet was taken.</summary>
        public bool WasFreeSpin { get; internal set; }

        public int FreeSpinsAwarded { get; internal set; }

        /// <summary>Wins in a row, this one included. Zero after a loss.</summary>
        public int Streak { get; internal set; }

        /// <summary>Extra credits for winning several spins in a row.</summary>
        public long StreakBonus { get; internal set; }

        /// <summary>Credits given at random after a lost spin.</summary>
        public long Surprise { get; internal set; }

        /// <summary>Credits won with the symbols, after any free spin multiplier.</summary>
        public long SymbolPayout { get; internal set; }

        /// <summary>Everything this spin paid.</summary>
        public long Payout => SymbolPayout + StreakBonus + Surprise;
    }
}
