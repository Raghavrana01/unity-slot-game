using System;

namespace SlotGame.Core
{
    /// <summary>
    /// The game itself, without any graphics: balance, bet, spins, double or nothing and
    /// the lucky wheel. It knows nothing about Unity, which keeps the money logic easy to test.
    /// </summary>
    public sealed class SlotMachine
    {
        private readonly IRandomSource _random;
        private int _betIndex;
        private long _roundBet;
        private int _wheelSpins;
        private long _wheelBets;

        public SlotRules Rules { get; }
        public long Balance { get; private set; }
        public int FreeSpinsLeft { get; private set; }

        /// <summary>Credits won this round that can still be risked. They are already in the balance.</summary>
        public long Pot { get; private set; }

        /// <summary>Double or nothing wins in a row this round.</summary>
        public int DoublesWon { get; private set; }

        /// <summary>Spins won in a row.</summary>
        public int Streak { get; private set; }

        // Free spins are played at the bet that won them.
        public long Bet => HasFreeSpins ? _roundBet : Rules.Bets[_betIndex];
        public bool HasFreeSpins => FreeSpinsLeft > 0;
        public bool CanSpin => HasFreeSpins || (!IsWheelReady && Balance >= Bet);
        public bool CanGoAllIn => !HasFreeSpins && !IsWheelReady && Balance > 0;
        public bool CanDouble => Pot > 0 && !HasFreeSpins && DoublesWon < Rules.MaxDoubles;

        /// <summary>True when the player has earned a turn of the wheel. It comes before the next paid spin.</summary>
        public bool IsWheelReady => !HasFreeSpins && Rules.Wheel.SpinsPerTurn > 0 && SpinsToWheel == 0;

        /// <summary>Paid spins still needed for a turn of the wheel.</summary>
        public int SpinsToWheel => Rules.Wheel.SpinsPerTurn - _wheelSpins;

        /// <summary>True when even the smallest bet costs more than the player has left.</summary>
        public bool IsOutOfCredits => !HasFreeSpins && !IsWheelReady && Balance < Rules.Bets[0];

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

        /// <summary>
        /// Starts a new game with the opening balance and the smallest bet. Progress towards the wheel
        /// stays, because the player has already paid for those spins.
        /// </summary>
        public void Reset()
        {
            Balance = Rules.StartingBalance;
            FreeSpinsLeft = 0;
            Streak = 0;
            _betIndex = 0;
            KeepPot();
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
        /// <param name="allIn">Bet the whole balance on this spin. Ignored during free spins.</param>
        public SpinResult Spin(bool allIn = false)
        {
            if (allIn ? !CanGoAllIn && !HasFreeSpins : !CanSpin)
            {
                throw new InvalidOperationException("Not enough credits for this bet, or the wheel comes first.");
            }

            bool isFreeSpin = HasFreeSpins;
            if (isFreeSpin)
            {
                FreeSpinsLeft--;
            }
            else
            {
                KeepPot();
                _roundBet = allIn ? Balance : Bet;
                Balance -= _roundBet;
                _wheelSpins++;
                _wheelBets += _roundBet;
            }

            SpinResult result = Score(PickStops(), isFreeSpin);
            Balance += result.Payout;
            FreeSpinsLeft += result.FreeSpinsAwarded;
            if (result.IsWin)
            {
                Pot += result.Payout;
            }

            LowerBetToFitBalance();
            return result;
        }

        /// <summary>An even bet on everything won this round. Returns true when the pot doubles.</summary>
        public bool DoubleOrNothing()
        {
            if (!CanDouble)
            {
                throw new InvalidOperationException("There is nothing to double.");
            }

            bool isWin = _random.Next(2) == 1;
            if (isWin)
            {
                Balance += Pot;
                Pot *= 2;
                DoublesWon++;
            }
            else
            {
                Balance -= Pot;
                KeepPot();
                LowerBetToFitBalance();
            }

            return isWin;
        }

        /// <summary>Turns the wheel. As with the reels, the outcome is final before anything moves.</summary>
        public WheelResult SpinWheel()
        {
            if (!IsWheelReady)
            {
                throw new InvalidOperationException("The wheel has not been earned yet.");
            }

            int slice = _random.Next(Rules.Wheel.Slices.Count);
            var result = new WheelResult(slice, Rules.Wheel.Prize(slice, _wheelBets));
            Balance += result.Prize;
            _wheelSpins = 0;
            _wheelBets = 0;
            return result;
        }

        /// <summary>Ends the round. The pot is safe in the balance and can no longer be risked.</summary>
        public void KeepPot()
        {
            Pot = 0;
            DoublesWon = 0;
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

        private SpinResult Score(int[] stops, bool isFreeSpin)
        {
            var result = new SpinResult { Stops = stops, Bet = _roundBet, WasFreeSpin = isFreeSpin };
            if (Rules.IsWin(stops))
            {
                Streak++;
                result.WinningSymbol = Rules.ReelStrip[stops[0]];
                SymbolRule symbol = Rules.Symbols[result.WinningSymbol];
                result.SymbolPayout = _roundBet * symbol.PayoutMultiplier * (isFreeSpin ? Rules.FreeSpinMultiplier : 1);
                result.StreakBonus = Rules.Bonuses.StreakBonus(Streak, _roundBet);
                result.FreeSpinsAwarded = symbol.FreeSpins;
            }
            else
            {
                Streak = 0;
                result.IsNearMiss = Rules.IsNearMiss(stops);
                result.Surprise = isFreeSpin ? 0 : Rules.Bonuses.PickSurprise(_roundBet, _random);
            }

            result.Streak = Streak;
            return result;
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
