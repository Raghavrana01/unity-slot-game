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

        /// <summary>Most times in a row that one win can be doubled.</summary>
        public int MaxDoubles { get; }

        public BonusRules Bonuses { get; }
        public WheelRules Wheel { get; }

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
            int freeSpinMultiplier,
            int maxDoubles,
            BonusRules bonuses,
            WheelRules wheel)
        {
            _symbols = symbols.ToArray();
            _reelStrip = reelStrip.ToArray();
            _bets = bets.OrderBy(bet => bet).ToArray();
            ReelCount = reelCount;
            StartingBalance = startingBalance;
            FreeSpinMultiplier = freeSpinMultiplier;
            MaxDoubles = maxDoubles;
            Bonuses = bonuses ?? throw new ArgumentNullException(nameof(bonuses));
            Wheel = wheel ?? throw new ArgumentNullException(nameof(wheel));

            Validate();
        }

        /// <summary>True when every reel shows the same symbol on the pay line.</summary>
        public bool IsWin(IReadOnlyList<int> stops)
        {
            int firstSymbol = _reelStrip[stops[0]];
            return stops.All(stop => _reelStrip[stop] == firstSymbol);
        }

        /// <summary>
        /// True when every reel but the last matches and the symbol they needed sits right above or
        /// below the pay line. This only describes a result that was already picked at random.
        /// </summary>
        public bool IsNearMiss(IReadOnlyList<int> stops)
        {
            int neededSymbol = _reelStrip[stops[0]];
            int lastStop = stops[stops.Count - 1];
            int above = _reelStrip[(lastStop + 1) % _reelStrip.Length];
            int below = _reelStrip[(lastStop + _reelStrip.Length - 1) % _reelStrip.Length];

            return !IsWin(stops)
                && stops.Take(stops.Count - 1).All(stop => _reelStrip[stop] == neededSymbol)
                && (above == neededSymbol || below == neededSymbol);
        }

        /// <summary>Chance, from 0 to 1, that one spin fills the pay line with this symbol.</summary>
        public double WinChance(int symbolIndex)
        {
            int stopsWithSymbol = _reelStrip.Count(symbol => symbol == symbolIndex);
            return Math.Pow((double)stopsWithSymbol / _reelStrip.Length, ReelCount);
        }

        /// <summary>
        /// Average share of each bet the machine pays back over many spins, with free spins, streak
        /// bonuses, surprises and the lucky wheel included.
        /// Double or nothing does not change it, because that is an even 50:50 bet.
        /// </summary>
        public double ReturnToPlayer()
        {
            double paidPerSpin = 0;
            double freeSpinsPerSpin = 0;
            double winChance = 0;
            for (int symbol = 0; symbol < _symbols.Length; symbol++)
            {
                double chance = WinChance(symbol);
                winChance += chance;
                paidPerSpin += chance * _symbols[symbol].PayoutMultiplier;
                freeSpinsPerSpin += chance * _symbols[symbol].FreeSpins;
            }

            double streakBonus = Bonuses.AverageStreakBonus(winChance);

            // A free spin pays FreeSpinMultiplier times as much and can award more free spins, so
            //   freeSpinValue = paidPerSpin * FreeSpinMultiplier + streakBonus + freeSpinsPerSpin * freeSpinValue
            double freeSpinValue = (paidPerSpin * FreeSpinMultiplier + streakBonus) / (1 - freeSpinsPerSpin);
            return paidPerSpin
                + streakBonus
                + freeSpinsPerSpin * freeSpinValue
                + Bonuses.AverageSurprise(winChance)
                + Wheel.AveragePerSpin();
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

            if (_bets[0] <= 0 || ReelCount <= 0 || StartingBalance < 0 || FreeSpinMultiplier <= 0 || MaxDoubles < 0)
            {
                throw new ArgumentException("Bets, reel count and free spin multiplier must be above zero.");
            }
        }
    }
}
