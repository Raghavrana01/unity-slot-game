using System;

namespace SlotGame.Core
{
    /// <summary>
    /// Plays many rounds without the screen and measures how much comes back. It uses the same
    /// <see cref="SlotMachine"/> as the player, so it tests the real game and not a copy of its rules.
    /// </summary>
    public sealed class OddsTest
    {
        // Two standard errors, and a little less, cover 19 results in 20.
        private const double StandardErrors = 1.96;

        private readonly SlotMachine _machine;
        private double _sum;
        private double _sumOfSquares;

        /// <summary>Paid spins played so far. Free spins are not counted, because they cost nothing.</summary>
        public long PaidSpins { get; private set; }

        /// <summary>What the rules say should come back on average, as a share of each bet.</summary>
        public double CalculatedReturn { get; }

        /// <summary>What did come back, as a share of each bet.</summary>
        public double MeasuredReturn => PaidSpins == 0 ? 0 : _sum / PaidSpins;

        /// <summary>
        /// How far luck alone usually moves the result: about 19 tests in 20 land within this distance
        /// of the calculated return. It is worked out from how much the results themselves vary.
        /// </summary>
        public double Margin
        {
            get
            {
                if (PaidSpins == 0)
                {
                    return 0;
                }

                double variance = _sumOfSquares / PaidSpins - MeasuredReturn * MeasuredReturn;
                return StandardErrors * Math.Sqrt(variance / PaidSpins);
            }
        }

        public OddsTest(SlotRules rules, IRandomSource random)
        {
            _machine = new SlotMachine(rules, random);
            CalculatedReturn = rules.ReturnToPlayer();
        }

        /// <summary>Plays paid spins at the smallest bet, each with any free spins and turns of the wheel it wins.</summary>
        public void Play(int paidSpins)
        {
            for (int i = 0; i < paidSpins; i++)
            {
                if (!_machine.CanSpin)
                {
                    _machine.Reset();
                }

                long bet = _machine.Bet;
                long paid = 0;
                do
                {
                    paid += _machine.Spin().Payout;
                }
                while (_machine.HasFreeSpins);

                if (_machine.IsWheelReady)
                {
                    paid += _machine.SpinWheel().Prize;
                }

                double share = (double)paid / bet;
                _sum += share;
                _sumOfSquares += share * share;
                PaidSpins++;
            }
        }
    }
}
