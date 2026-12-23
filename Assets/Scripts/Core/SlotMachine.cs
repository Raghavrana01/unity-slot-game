using System;

namespace SlotGame.Core
{
    /// <summary>
    /// The game itself, without any graphics: balance, bet, free spins and the outcome of a spin.
    /// It knows nothing about Unity, which keeps the money logic easy to test.
    /// </summary>
    public sealed class SlotMachine
    {
        private readonly IRandomSource _random;
        private int _betIndex;

        public SlotRules Rules { get; }
        public int Balance { get; private set; }
        public int FreeSpinsLeft { get; private set; }

        public int Bet => Rules.Bets[_betIndex];
        public bool HasFreeSpins => FreeSpinsLeft > 0;
        public bool CanSpin => HasFreeSpins || Balance >= Bet;

        /// <summary>True when even the smallest bet costs more than the player has left.</summary>
        public bool IsOutOfCredits => !HasFreeSpins && Balance < Rules.Bets[0];

        public bool CanRaiseBet => !HasFreeSpins
            && _betIndex < Rules.Bets.Count - 1
            && Rules.Bets[_betIndex + 1] <= Balance;

        public bool CanLowerBet => !HasFreeSpins && _betIndex > 0;

        public SlotMachine(SlotRules rules, IRandomSource random)
        {
            Rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            Reset();
        }

        /// <summary>Starts a new game with the opening balance and the smallest bet.</summary>
        public void Reset()
        {
            Balance = Rules.StartingBalance;
            FreeSpinsLeft = 0;
            _betIndex = 0;
        }

        // The bet is locked during free spins, because they are played at the bet that won them.
        public bool TryRaiseBet()
        {
            if (!CanRaiseBet)
            {
                return false;
            }

            _betIndex++;
            return true;
        }

        public bool TryLowerBet()
        {
            if (!CanLowerBet)
            {
                return false;
            }

            _betIndex--;
            return true;
        }

        /// <summary>
        /// Plays one spin. The outcome is final when this returns; the reels only act it out,
        /// so animation timing can never change who wins.
        /// </summary>
        public SpinResult Spin()
        {
            if (!CanSpin)
            {
                throw new InvalidOperationException("Not enough credits for this bet.");
            }

            bool isFreeSpin = HasFreeSpins;
            int bet = Bet;
            if (isFreeSpin)
            {
                FreeSpinsLeft--;
            }
            else
            {
                Balance -= bet;
            }

            int[] stops = PickStops();
            SpinResult result = Score(stops, bet, isFreeSpin);

            Balance += result.Payout;
            FreeSpinsLeft += result.FreeSpinsAwarded;
            LowerBetToFitBalance();
            return result;
        }

        private int[] PickStops()
        {
            // Every stop is equally likely. A symbol comes up more often only because
            // it appears on more stops, as on a real reel.
            var stops = new int[Rules.ReelCount];
            for (int reel = 0; reel < stops.Length; reel++)
            {
                stops[reel] = _random.Next(Rules.ReelStrip.Count);
            }

            return stops;
        }

        private SpinResult Score(int[] stops, int bet, bool isFreeSpin)
        {
            if (!Rules.IsWin(stops))
            {
                return new SpinResult(stops, -1, 0, isFreeSpin, 0);
            }

            int symbolIndex = Rules.ReelStrip[stops[0]];
            SymbolRule symbol = Rules.Symbols[symbolIndex];
            int payout = bet * symbol.PayoutMultiplier;
            if (isFreeSpin)
            {
                payout *= Rules.FreeSpinMultiplier;
            }

            return new SpinResult(stops, symbolIndex, payout, isFreeSpin, symbol.FreeSpins);
        }

        private void LowerBetToFitBalance()
        {
            while (!HasFreeSpins && _betIndex > 0 && Bet > Balance)
            {
                _betIndex--;
            }
        }
    }
}
