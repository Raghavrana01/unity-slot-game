using System;
using System.Collections.Generic;
using System.Linq;

namespace SlotGame.Core
{
    /// <summary>
    /// The small extras around the reels: bonuses for winning streaks and surprise credits after a
    /// loss. Their cost is part of the published return to player.
    /// </summary>
    public sealed class BonusRules
    {
        private readonly int[] _surprises;

        /// <summary>The second win in a row pays 1 x bet extra, the third 2 x bet, up to this many.</summary>
        public int MaxStreakMultiplier { get; }

        /// <summary>One lost paid spin in this many gives a surprise. Zero turns surprises off.</summary>
        public int LossesPerSurprise { get; }

        /// <summary>Bet multipliers a surprise is picked from, all equally likely.</summary>
        public IReadOnlyList<int> Surprises => _surprises;

        public BonusRules(int maxStreakMultiplier, int lossesPerSurprise, IEnumerable<int> surprises)
        {
            _surprises = surprises.ToArray();
            MaxStreakMultiplier = maxStreakMultiplier;
            LossesPerSurprise = lossesPerSurprise;
            if (maxStreakMultiplier < 0 || lossesPerSurprise < 0 || (lossesPerSurprise > 0 && _surprises.Length == 0))
            {
                throw new ArgumentException("Bonuses cannot be negative, and surprises need at least one amount.");
            }
        }

        public long StreakBonus(int streak, long bet)
        {
            return bet * Math.Max(0, Math.Min(streak - 1, MaxStreakMultiplier));
        }

        public long PickSurprise(long bet, IRandomSource random)
        {
            if (LossesPerSurprise == 0 || random.Next(LossesPerSurprise) != 0)
            {
                return 0;
            }

            return bet * _surprises[random.Next(_surprises.Length)];
        }

        /// <summary>Average streak bonus of one spin, as a share of the bet.</summary>
        public double AverageStreakBonus(double winChance)
        {
            // A streak of at least n has chance winChance^n, and every win after the first adds
            // one more bet, so the average is winChance^2 + winChance^3 + ...
            double average = 0;
            for (int i = 1; i <= MaxStreakMultiplier; i++)
            {
                average += Math.Pow(winChance, i + 1);
            }

            return average;
        }

        /// <summary>Average surprise of one paid spin, as a share of the bet.</summary>
        public double AverageSurprise(double winChance)
        {
            return LossesPerSurprise == 0 ? 0 : (1 - winChance) / LossesPerSurprise * _surprises.Average();
        }
    }
}
