using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SlotGame.Core;

namespace SlotGame.Tests
{
    public class AceShuffleTests
    {
        [Test]
        public void FollowingEverySwap_AlwaysFindsTheAce()
        {
            var random = new SeededRandomSource(7);
            for (int game = 0; game < 500; game++)
            {
                var ace = new AceShuffle(random);
                while (!ace.IsWon)
                {
                    ace.Deal();
                    int watched = ace.AcePlace;
                    foreach (CardSwap swap in ace.Shuffle())
                    {
                        watched = watched == swap.First ? swap.Second
                            : watched == swap.Second ? swap.First
                            : watched;
                    }

                    Assert.That(ace.Guess(watched), Is.True);
                }

                Assert.That(ace.RoundsWon, Is.EqualTo(AceShuffle.RoundCount));
            }
        }

        [Test]
        public void EachRoundWon_AddsSwaps()
        {
            var ace = new AceShuffle(new SeededRandomSource(3));
            var swapsPerRound = new List<int>();
            while (!ace.IsWon)
            {
                ace.Deal();
                swapsPerRound.Add(ace.Shuffle().Count);
                ace.Guess(ace.AcePlace);
            }

            Assert.That(swapsPerRound, Is.EqualTo(new[] { 4, 6, 8 }));
        }

        [Test]
        public void WrongGuess_KeepsTheRound()
        {
            var ace = new AceShuffle(new SeededRandomSource(5));
            ace.Deal();
            ace.Shuffle();

            Assert.That(ace.Guess((ace.AcePlace + 1) % AceShuffle.CardCount), Is.False);
            Assert.That(ace.RoundsWon, Is.Zero);
        }

        [Test]
        public void Ace_EndsInEveryPlaceEquallyOften()
        {
            const int Games = 30000;
            var random = new SeededRandomSource(11);
            var ends = new int[AceShuffle.CardCount];
            for (int i = 0; i < Games; i++)
            {
                var ace = new AceShuffle(random);
                ace.Deal();
                ace.Shuffle();
                ends[ace.AcePlace]++;
            }

            Assert.That(ends.Min(), Is.GreaterThan(Games / 3 * 0.96));
            Assert.That(ends.Max(), Is.LessThan(Games / 3 * 1.04));
        }
    }
}
