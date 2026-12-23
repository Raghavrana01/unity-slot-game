namespace SlotGame.Core
{
    /// <summary>Everything the screen needs to play back one turn of the lucky wheel.</summary>
    public readonly struct WheelResult
    {
        /// <summary>Index of the winning slice.</summary>
        public int Slice { get; }

        /// <summary>Chips won.</summary>
        public long Prize { get; }

        public WheelResult(int slice, long prize)
        {
            Slice = slice;
            Prize = prize;
        }
    }
}
