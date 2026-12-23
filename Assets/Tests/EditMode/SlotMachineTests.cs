using System;
using NUnit.Framework;
using SlotGame.Core;

namespace SlotGame.Tests
{
    public class SlotMachineTests
    {
        private static SlotMachine CreateMachine(params int[] stops)
        {
            return new SlotMachine(TestRules.Create(), new FixedRandomSource(stops));
        }

        [Test]
        public void MatchingSymbols_PayBetTimesMultiplier()
        {
            SlotMachine machine = CreateMachine(
                TestRules.SevenStop, TestRules.SevenStop, TestRules.SevenStop);

            SpinResult result = machine.Spin();

            Assert.That(result.IsWin, Is.True);
            Assert.That(result.WinningSymbol, Is.EqualTo(TestRules.Seven));
            Assert.That(result.Payout, Is.EqualTo(1000));
            Assert.That(machine.Balance, Is.EqualTo(1000 - 10 + 1000));
        }

        [Test]
        public void SameSymbolOnDifferentStops_IsAWin()
        {
            // Stops 0, 2 and 4 are three different cherries on the strip.
            SpinResult result = CreateMachine(0, 2, 4).Spin();

            Assert.That(result.WinningSymbol, Is.EqualTo(TestRules.Cherry));
        }

        [Test]
        public void TwoMatchingSymbols_LoseTheBet()
        {
            SlotMachine machine = CreateMachine(
                TestRules.SevenStop, TestRules.SevenStop, TestRules.CherryStop);

            SpinResult result = machine.Spin();

            Assert.That(result.IsWin, Is.False);
            Assert.That(result.Payout, Is.Zero);
            Assert.That(machine.Balance, Is.EqualTo(990));
        }

        [Test]
        public void HigherBet_PaysMore()
        {
            SlotMachine machine = CreateMachine(
                TestRules.BarStop, TestRules.BarStop, TestRules.BarStop);
            machine.TryRaiseBet();

            Assert.That(machine.Spin().Payout, Is.EqualTo(50 * 20));
        }

        [Test]
        public void ThreeBells_AwardFreeSpinsThatCostNothingAndPayDouble()
        {
            SlotMachine machine = CreateMachine(
                TestRules.BellStop, TestRules.BellStop, TestRules.BellStop,
                TestRules.CherryStop, TestRules.CherryStop, TestRules.CherryStop);

            SpinResult bells = machine.Spin();
            int balanceAfterBells = machine.Balance;
            SpinResult freeSpin = machine.Spin();

            Assert.That(bells.FreeSpinsAwarded, Is.EqualTo(3));
            Assert.That(freeSpin.WasFreeSpin, Is.True);
            Assert.That(freeSpin.Payout, Is.EqualTo(10 * 5 * 2));
            Assert.That(machine.Balance, Is.EqualTo(balanceAfterBells + 100));
            Assert.That(machine.FreeSpinsLeft, Is.EqualTo(2));
        }

        [Test]
        public void Bet_IsLockedDuringFreeSpins()
        {
            SlotMachine machine = CreateMachine(
                TestRules.BellStop, TestRules.BellStop, TestRules.BellStop);
            machine.Spin();

            Assert.That(machine.TryRaiseBet(), Is.False);
            Assert.That(machine.Bet, Is.EqualTo(10));
        }

        [Test]
        public void Bet_DropsWhenTheBalanceNoLongerCoversIt()
        {
            // Every spin loses: seven, cherry, cherry. One spin at 50 and nine at 100 leave 50.
            var stops = new int[33];
            for (int i = 0; i < stops.Length; i++)
            {
                stops[i] = i % 3 == 0 ? TestRules.SevenStop : TestRules.CherryStop;
            }

            SlotMachine machine = CreateMachine(stops);
            machine.TryRaiseBet();
            machine.Spin();
            machine.TryRaiseBet();
            for (int i = 0; i < 9; i++)
            {
                machine.Spin();
            }

            Assert.That(machine.Balance, Is.EqualTo(50));
            Assert.That(machine.Bet, Is.EqualTo(50));

            machine.Spin();

            Assert.That(machine.IsOutOfCredits, Is.True);
            Assert.That(machine.CanSpin, Is.False);
            Assert.Throws<InvalidOperationException>(() => machine.Spin());
        }

        [Test]
        public void Reset_StartsAFreshGame()
        {
            SlotMachine machine = CreateMachine(
                TestRules.SevenStop, TestRules.CherryStop, TestRules.CherryStop);
            machine.TryRaiseBet();
            machine.Spin();

            machine.Reset();

            Assert.That(machine.Balance, Is.EqualTo(1000));
            Assert.That(machine.Bet, Is.EqualTo(10));
        }
    }
}
