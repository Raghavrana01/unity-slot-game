using System;

namespace SlotGame.Core
{
    /// <summary>The player's best results over every game played on this computer.</summary>
    public sealed class PlayerRecords
    {
        /// <summary>Most chips won in one round, after any doubling.</summary>
        public long BiggestWin { get; private set; }

        /// <summary>Most wins in a row.</summary>
        public int BestStreak { get; private set; }

        /// <summary>All spins ever played, free ones included.</summary>
        public long SpinsPlayed { get; private set; }

        public PlayerRecords(long biggestWin = 0, int bestStreak = 0, long spinsPlayed = 0)
        {
            BiggestWin = Math.Max(0, biggestWin);
            BestStreak = Math.Max(0, bestStreak);
            SpinsPlayed = Math.Max(0, spinsPlayed);
        }

        public void AddSpin(SpinResult result)
        {
            SpinsPlayed++;
            BestStreak = Math.Max(BestStreak, result.Streak);
        }

        /// <summary>Call when a round ends. Returns true when it beat an earlier biggest win.</summary>
        public bool AddRound(long chipsWon)
        {
            bool isBeaten = BiggestWin > 0 && chipsWon > BiggestWin;
            BiggestWin = Math.Max(BiggestWin, chipsWon);
            return isBeaten;
        }
    }
}
