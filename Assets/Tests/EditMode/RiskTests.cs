using System;
using System.Linq;
using NUnit.Framework;
using SlotGame.Core;

namespace SlotGame.Tests
{
    /// <summary>All in, and double or nothing.</summary>
    public class RiskTests
    {
        private const int Tails = 0;
        private const int Heads = 1;

        // Three cherries at the smallest bet: 1,000 - 10 + 40 = 1,030 credits and a pot of 40.
        private static SlotMachine MachineWithPotOfForty(params int[] nextNumbers)
        {
            int[] cherries = { TestRules.CherryStop, TestRules.CherryStop, TestRules.CherryStop };
            var random = new FixedRandomSource(cherries.Concat(nextNumbers).ToArray());
            var machine = new SlotMachine(TestRules.Create(), random);
            machine.Spin();
            return machine;
        }

        [Test]
        public void AllIn_BetsTheWholeBalance()
        {
            var machine = new SlotMachine(TestRules.Create(), new FixedRandomSource(
                TestRules.SevenStop, TestRules.SevenStop, TestRules.SevenStop,
                TestRules.SevenStop, TestRules.CherryStop, TestRules.CherryStop));

            Assert.That(machine.Spin(allIn: true).Payout, Is.EqualTo(100000));
            Assert.That(machine.Bet, Is.EqualTo(10), "the normal bet is unchanged afterwards");

            machine.Spin(allIn: true);

            Assert.That(machine.Balance, Is.Zero);
            Assert.That(machine.IsOutOfCredits, Is.True);
        }

        [Test]
        public void FreeSpinsWonAllIn_KeepTheAllInBet()
        {
            var machine = new SlotMachine(TestRules.Create(), new FixedRandomSource(
                TestRules.BellStop, TestRules.BellStop, TestRules.BellStop,
                TestRules.CherryStop, TestRules.CherryStop, TestRules.CherryStop));
            machine.Spin(allIn: true);

            Assert.That(machine.Spin().SymbolPayout, Is.EqualTo(1000 * 4 * 2));
            Assert.That(machine.Pot, Is.EqualTo(8000 + 8000 + 1000), "bells, cherries and a streak of two");
        }

        [Test]
        public void WinningTheFlip_DoublesThePot()
        {
            SlotMachine machine = MachineWithPotOfForty(Heads);

            Assert.That(machine.DoubleOrNothing(), Is.True);
            Assert.That(machine.Pot, Is.EqualTo(80));
            Assert.That(machine.Balance, Is.EqualTo(1070));
        }

        [Test]
        public void LosingTheFlip_TakesOnlyThePot()
        {
            SlotMachine machine = MachineWithPotOfForty(Heads, Tails);
            machine.DoubleOrNothing();

            Assert.That(machine.DoubleOrNothing(), Is.False);
            Assert.That(machine.Pot, Is.Zero);
            Assert.That(machine.Balance, Is.EqualTo(990));
            Assert.That(machine.CanDouble, Is.False);
        }

        [Test]
        public void KeepingThePot_EndsTheRound()
        {
            SlotMachine machine = MachineWithPotOfForty();
            machine.KeepPot();

            Assert.That(machine.Balance, Is.EqualTo(1030));
            Assert.Throws<InvalidOperationException>(() => machine.DoubleOrNothing());
        }

        [Test]
        public void OneWin_CanBeDoubledFiveTimesAtMost()
        {
            SlotMachine machine = MachineWithPotOfForty(Heads, Heads, Heads, Heads, Heads);
            for (int i = 0; i < 5; i++)
            {
                machine.DoubleOrNothing();
            }

            Assert.That(machine.Pot, Is.EqualTo(40 * 32));
            Assert.That(machine.CanDouble, Is.False);
        }

        [Test]
        public void ANewSpin_PutsTheOldPotOutOfReach()
        {
            SlotMachine machine = MachineWithPotOfForty(
                TestRules.SevenStop, TestRules.CherryStop, TestRules.CherryStop);

            machine.Spin();

            Assert.That(machine.Pot, Is.Zero);
            Assert.That(machine.Balance, Is.EqualTo(1020));
        }

        [Test]
        public void CoinFlips_ComeOutAboutEven()
        {
            using (var random = new CryptoRandomSource())
            {
                int heads = Enumerable.Range(0, 100000).Count(_ => random.Next(2) == Heads);

                // Chance alone moves the count by about 160.
                Assert.That(heads, Is.InRange(49000, 51000));
            }
        }
    }
}
