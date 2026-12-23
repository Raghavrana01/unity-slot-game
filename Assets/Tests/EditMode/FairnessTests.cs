using System;
using NUnit.Framework;
using SlotGame.Core;

namespace SlotGame.Tests
{
    public class FairnessTests
    {
        [Test]
        public void CryptoRandomSource_HitsEveryStopAboutEquallyOften()
        {
            const int StopCount = 16;
            const int DrawsPerStop = 10000;
            var counts = new int[StopCount];

            using (var random = new CryptoRandomSource())
            {
                for (int i = 0; i < StopCount * DrawsPerStop; i++)
                {
                    counts[random.Next(StopCount)]++;
                }
            }

            // Chance alone moves each count by about 100, so 6% is a very wide margin.
            Assert.That(counts, Is.All.InRange(DrawsPerStop * 0.94, DrawsPerStop * 1.06));
        }

        [Test]
        public void ReturnToPlayer_IsJustUnderOneHundredPercent()
        {
            SlotRules rules = TestRules.Create(TestRules.LossesPerSurprise);

            Assert.That(rules.ReturnToPlayer(), Is.EqualTo(0.972).Within(0.001));
        }

        [Test]
        public void PlayingMillionsOfSpins_MatchesTheCalculatedReturn()
        {
            const int PaidSpins = 3000000;
            SlotRules rules = TestRules.Create(TestRules.LossesPerSurprise);
            var test = new OddsTest(rules, new SeededRandomSource(seed: 1));

            test.Play(PaidSpins);

            Assert.That(test.PaidSpins, Is.EqualTo(PaidSpins));
            Assert.That(test.MeasuredReturn, Is.EqualTo(rules.ReturnToPlayer()).Within(0.015));
        }

        [Test]
        public void OddsTest_SaysHowMuchLuckToExpect()
        {
            // 300 tests with different random numbers. About 95% should land inside their own margin.
            const int Tests = 300;
            SlotRules rules = TestRules.Create(TestRules.LossesPerSurprise);
            int inside = 0;
            for (int seed = 0; seed < Tests; seed++)
            {
                var test = new OddsTest(rules, new SeededRandomSource(seed));
                test.Play(10000);
                inside += Math.Abs(test.MeasuredReturn - test.CalculatedReturn) <= test.Margin ? 1 : 0;
            }

            Assert.That(inside / (double)Tests, Is.InRange(0.88, 0.99));
        }

        [Test]
        public void CountingEveryPossibleSpin_MatchesTheCalculatedWinChance()
        {
            SlotRules rules = TestRules.Create();
            int stopCount = rules.ReelStrip.Count;
            int wins = 0;
            for (int a = 0; a < stopCount; a++)
            {
                for (int b = 0; b < stopCount; b++)
                {
                    for (int c = 0; c < stopCount; c++)
                    {
                        wins += rules.IsWin(new[] { a, b, c }) ? 1 : 0;
                    }
                }
            }

            double calculated = 0;
            for (int symbol = 0; symbol < rules.Symbols.Count; symbol++)
            {
                calculated += rules.WinChance(symbol);
            }

            Assert.That((double)wins / (stopCount * stopCount * stopCount), Is.EqualTo(calculated).Within(1e-9));
        }
    }
}
