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
            Assert.That(TestRules.Create().ReturnToPlayer(), Is.EqualTo(0.957).Within(0.001));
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
