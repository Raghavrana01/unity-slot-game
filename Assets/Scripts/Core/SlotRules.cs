using System;
using System.Collections.Generic;
using System.Linq;

namespace SlotGame.Core
{
    /// <summary>
    /// The fixed rules of the machine: the symbols, the order they sit in on a reel, the bets,
    /// and the payouts. Holds no game state.
    /// </summary>
    public sealed class SlotRules
    {
        private readonly SymbolRule[] _symbols;
        private readonly int[] _reelStrip;
        private readonly int[] _bets;

        public int ReelCount { get; }
        public int StartingBalance { get; }
        public int FreeSpinMultiplier { get; }

        public IReadOnlyList<SymbolRule> Symbols => _symbols;

        /// <summary>Symbol index at each stop. Every reel uses the same strip.</summary>
        public IReadOnlyList<int> ReelStrip => _reelStrip;

        public IReadOnlyList<int> Bets => _bets;

        public SlotRules(
            IEnumerable<SymbolRule> symbols,
            IEnumerable<int> reelStrip,
            IEnumerable<int> bets,
            int reelCount,
            int startingBalance,
            int freeSpinMultiplier)
        {
            _symbols = symbols.ToArray();
            _reelStrip = reelStrip.ToArray();
            _bets = bets.OrderBy(bet => bet).ToArray();
            ReelCount = reelCount;
            StartingBalance = startingBalance;
            FreeSpinMultiplier = freeSpinMultiplier;

            Validate();
        }

        /// <summary>True when every reel shows the same symbol on the pay line.</summary>
        public bool IsWin(IReadOnlyList<int> stops)
        {
            int firstSymbol = _reelStrip[stops[0]];
            return stops.All(stop => _reelStrip[stop] == firstSymbol);
        }

        /// <summary>Chance, from 0 to 1, that one spin fills the pay line with this symbol.</summary>
        public double WinChance(int symbolIndex)
        {
            int stopsWithSymbol = _reelStrip.Count(symbol => symbol == symbolIndex);
            return Math.Pow((double)stopsWithSymbol / _reelStrip.Length, ReelCount);
        }

        /// <summary>
        /// Average share of each bet the machine pays back over many spins, free spins included.
        /// </summary>
        public double ReturnToPlayer()
        {
            double paidPerSpin = 0;
            double freeSpinsPerSpin = 0;
            for (int symbol = 0; symbol < _symbols.Length; symbol++)
            {
                double chance = WinChance(symbol);
                paidPerSpin += chance * _symbols[symbol].PayoutMultiplier;
                freeSpinsPerSpin += chance * _symbols[symbol].FreeSpins;
            }

            // A free spin pays FreeSpinMultiplier times as much and can award more free spins, so
            //   freeSpinValue = paidPerSpin * FreeSpinMultiplier + freeSpinsPerSpin * freeSpinValue
            double freeSpinValue = paidPerSpin * FreeSpinMultiplier / (1 - freeSpinsPerSpin);
            return paidPerSpin + freeSpinsPerSpin * freeSpinValue;
        }

        private void Validate()
        {
            if (_symbols.Length == 0 || _reelStrip.Length == 0 || _bets.Length == 0)
            {
                throw new ArgumentException("The machine needs at least one symbol, reel stop and bet.");
            }

            if (_reelStrip.Any(symbol => symbol < 0 || symbol >= _symbols.Length))
            {
                throw new ArgumentException("The reel strip refers to a symbol that does not exist.");
            }

            if (_bets[0] <= 0 || ReelCount <= 0 || StartingBalance < 0 || FreeSpinMultiplier <= 0)
            {
                throw new ArgumentException("Bets, reel count and free spin multiplier must be above zero.");
            }
        }
    }
}
