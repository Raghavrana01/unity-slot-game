using System;
using System.Security.Cryptography;

namespace SlotGame.Core
{
    /// <summary>
    /// Random numbers from the platform's cryptographic generator. Unlike UnityEngine.Random,
    /// its results cannot be predicted from earlier spins and do not depend on a seed.
    /// </summary>
    public sealed class CryptoRandomSource : IRandomSource, IDisposable
    {
        private const long UIntRange = 1L << 32;

        private readonly RandomNumberGenerator _generator = RandomNumberGenerator.Create();
        private readonly byte[] _buffer = new byte[sizeof(uint)];

        public int Next(int exclusiveMax)
        {
            if (exclusiveMax <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(exclusiveMax), "Must be greater than zero.");
            }

            // "value % max" alone favours small numbers whenever max does not divide 2^32 evenly.
            // Throwing away the values in the incomplete last block keeps every result equally likely.
            long usableRange = UIntRange - (UIntRange % exclusiveMax);
            uint value;
            do
            {
                _generator.GetBytes(_buffer);
                value = BitConverter.ToUInt32(_buffer, 0);
            }
            while (value >= usableRange);

            return (int)(value % exclusiveMax);
        }

        public void Dispose()
        {
            _generator.Dispose();
        }
    }
}
