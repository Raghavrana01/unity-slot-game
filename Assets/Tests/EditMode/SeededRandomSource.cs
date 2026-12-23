using System;
using SlotGame.Core;

namespace SlotGame.Tests
{
    /// <summary>Repeats the same random numbers on every run, so a long simulation cannot fail by bad luck.</summary>
    internal sealed class SeededRandomSource : IRandomSource
    {
        private readonly Random _random;

        public SeededRandomSource(int seed)
        {
            _random = new Random(seed);
        }

        public int Next(int exclusiveMax)
        {
            return _random.Next(exclusiveMax);
        }
    }
}
