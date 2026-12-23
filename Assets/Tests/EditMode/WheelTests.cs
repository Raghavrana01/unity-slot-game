using System;
using System.Linq;
using NUnit.Framework;
using SlotGame.Core;

namespace SlotGame.Tests
{
    public class WheelTests
    {
        private const int SpinsPerTurn = 3;
        private static readonly int[] Loss = { TestRules.SevenStop, TestRules.CherryStop, TestRules.CherryStop };

        // Prepares spins that all lose, and then any other numbers the test needs.
        private static SlotMachine MachineAfterLosses(int losses, params int[] nextNumbers)
        {
            int[] numbers = Enumerable.Repeat(Loss, losses).SelectMany(stops => stops).Concat(nextNumbers).ToArray();
            return new SlotMachine(
                TestRules.Create(spinsPerWheelTurn: SpinsPerTurn), new FixedRandomSource(numbers));
        }

        [Test]
        public void Wheel_IsReadyAfterEnoughPaidSpins()
        {
            SlotMachine machine = MachineAfterLosses(SpinsPerTurn);
            machine.Spin();
            machine.Spin();

            Assert.That(machine.SpinsToWheel, Is.EqualTo(1));
            Assert.Throws<InvalidOperationException>(() => machine.SpinWheel());

            machine.Spin();

            Assert.That(machine.IsWheelReady, Is.True);
            Assert.That(machine.CanSpin, Is.False, "the wheel comes before the next paid spin");
        }

        [Test]
        public void Prize_IsAMultipleOfTheAverageBet()
        {
            // Bets of 10, 50 and 90 have an average of 50.
            const int FiveTimes = 8;
            WheelRules wheel = TestRules.Create(spinsPerWheelTurn: SpinsPerTurn).Wheel;

            Assert.That(wheel.Slices[FiveTimes], Is.EqualTo(5));
            Assert.That(wheel.Prize(FiveTimes, totalBet: 10 + 50 + 90), Is.EqualTo(250));
        }

        [Test]
        public void TurningTheWheel_PaysAndStartsAgain()
        {
            const int TenTimes = 0;
            SlotMachine machine = MachineAfterLosses(SpinsPerTurn, TenTimes);
            for (int i = 0; i < SpinsPerTurn; i++)
            {
                machine.Spin();
            }

            WheelResult result = machine.SpinWheel();

            Assert.That(result.Prize, Is.EqualTo(100));
            Assert.That(machine.Balance, Is.EqualTo(1000 - 30 + 100));
            Assert.That(machine.SpinsToWheel, Is.EqualTo(SpinsPerTurn));
        }

        [Test]
        public void FreeSpins_DoNotCountTowardsTheWheel()
        {
            int[] bells = { TestRules.BellStop, TestRules.BellStop, TestRules.BellStop };
            var machine = new SlotMachine(
                TestRules.Create(spinsPerWheelTurn: SpinsPerTurn),
                new FixedRandomSource(bells.Concat(Loss).ToArray()));

            machine.Spin();
            machine.Spin();

            Assert.That(machine.SpinsToWheel, Is.EqualTo(SpinsPerTurn - 1));
        }

        [Test]
        public void LosingEverything_StillLeavesTheWheel()
        {
            SlotMachine machine = MachineAfterLosses(SpinsPerTurn, 1);
            machine.Spin();
            machine.Spin();
            machine.Spin(allIn: true);

            Assert.That(machine.Balance, Is.Zero);
            Assert.That(machine.IsOutOfCredits, Is.False, "the wheel can still save the player");

            // 10 + 10 + 980 chips over three spins, on a slice that pays 1 x the average.
            Assert.That(machine.SpinWheel().Prize, Is.EqualTo(333));
        }

        [Test]
        public void ANewGame_KeepsSpinsThatWerePaidFor()
        {
            SlotMachine machine = MachineAfterLosses(1);
            machine.Spin();

            machine.Reset();

            Assert.That(machine.SpinsToWheel, Is.EqualTo(SpinsPerTurn - 1));
        }

        [Test]
        public void RealWheel_AddsTenPercent()
        {
            Assert.That(TestRules.CreateFullGame().Wheel.AveragePerSpin(), Is.EqualTo(0.10).Within(1e-9));
        }
    }
}
