using System;

namespace SlotGame.Core
{
    /// <summary>What one symbol pays when it fills the whole pay line.</summary>
    public readonly struct SymbolRule
    {
        /// <summary>The win is the bet multiplied by this number.</summary>
        public int PayoutMultiplier { get; }

        /// <summary>Free spins awarded on top of the payout. Zero for ordinary symbols.</summary>
        public int FreeSpins { get; }

        public SymbolRule(int payoutMultiplier, int freeSpins = 0)
        {
            if (payoutMultiplier < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(payoutMultiplier));
            }

            if (freeSpins < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(freeSpins));
            }

            PayoutMultiplier = payoutMultiplier;
            FreeSpins = freeSpins;
        }
    }
}
