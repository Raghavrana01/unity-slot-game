using NUnit.Framework;
using SlotGame.Core;

namespace SlotGame.Tests
{
    public class PlayerRecordsTests
    {
        [Test]
        public void Spins_AreCountedAndTheBestStreakIsKept()
        {
            // Two wins in a row and then a loss.
            var machine = new SlotMachine(TestRules.Create(), new FixedRandomSource(
                TestRules.CherryStop, TestRules.CherryStop, TestRules.CherryStop,
                TestRules.CherryStop, TestRules.CherryStop, TestRules.CherryStop,
                TestRules.SevenStop, TestRules.CherryStop, TestRules.CherryStop));
            var records = new PlayerRecords(bestStreak: 1, spinsPlayed: 100);

            for (int i = 0; i < 3; i++)
            {
                records.AddSpin(machine.Spin());
            }

            Assert.That(records.SpinsPlayed, Is.EqualTo(103));
            Assert.That(records.BestStreak, Is.EqualTo(2));
        }

        [Test]
        public void BiggestWin_OnlyGoesUp()
        {
            var records = new PlayerRecords(biggestWin: 500);

            Assert.That(records.AddRound(200), Is.False);
            Assert.That(records.BiggestWin, Is.EqualTo(500));
            Assert.That(records.AddRound(501), Is.True);
            Assert.That(records.BiggestWin, Is.EqualTo(501));
        }

        [Test]
        public void TheFirstWin_IsKeptButBeatsNothing()
        {
            var records = new PlayerRecords();

            Assert.That(records.AddRound(50), Is.False);
            Assert.That(records.BiggestWin, Is.EqualTo(50));
        }
    }
}
