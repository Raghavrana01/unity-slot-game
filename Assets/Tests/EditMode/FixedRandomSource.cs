using System.Collections.Generic;
using SlotGame.Core;

namespace SlotGame.Tests
{
    /// <summary>Returns a prepared list of numbers, so a test can choose where the reels stop.</summary>
    internal sealed class FixedRandomSource : IRandomSource
    {
        private readonly Queue<int> _numbers;

        public FixedRandomSource(params int[] numbers)
        {
            _numbers = new Queue<int>(numbers);
        }

        public int Next(int exclusiveMax)
        {
            return _numbers.Dequeue();
        }
    }
}
