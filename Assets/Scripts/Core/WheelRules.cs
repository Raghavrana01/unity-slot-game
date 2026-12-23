using System;
using System.Collections.Generic;
using System.Linq;

namespace SlotGame.Core
{
    /// <summary>
    /// The lucky wheel: how many paid spins earn a turn, and the prize on each slice. Prizes are
    /// multiples of the average bet of those spins, so raising the bet just before the wheel gains nothing.
    /// </summary>
    public sealed class WheelRules
    {
        private readonly int[] _slices;

        /// <summary>Paid spins for one turn of the wheel. Zero turns the wheel off.</summary>
        public int SpinsPerTurn { get; }

        /// <summary>Prize of each slice, clockwise. Every slice is equally likely.</summary>
        public IReadOnlyList<int> Slices => _slices;

        public WheelRules(int spinsPerTurn, IEnumerable<int> slices)
        {
            _slices = slices.ToArray();
            SpinsPerTurn = spinsPerTurn;
            if (spinsPerTurn < 0 || (spinsPerTurn > 0 && _slices.Length == 0) || _slices.Any(prize => prize < 0))
            {
                throw new ArgumentException("The wheel needs slices, and nothing on it can be negative.");
            }
        }

        /// <param name="slice">Where the wheel stopped.</param>
        /// <param name="totalBet">Everything bet on the paid spins that earned this turn.</param>
        public long Prize(int slice, long totalBet)
        {
            // Multiplies before dividing and rounds to the nearest chip, so no value is lost on the way.
            return (_slices[slice] * totalBet + SpinsPerTurn / 2) / SpinsPerTurn;
        }

        /// <summary>What the wheel adds to one paid spin on average, as a share of the bet.</summary>
        public double AveragePerSpin()
        {
            return SpinsPerTurn == 0 ? 0 : _slices.Average() / SpinsPerTurn;
        }
    }
}
