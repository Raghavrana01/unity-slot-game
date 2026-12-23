namespace SlotGame.Core
{
    /// <summary>
    /// Supplies random whole numbers. The game depends on this interface rather than on a
    /// concrete generator, so tests can pass in a fixed sequence and check exact outcomes.
    /// </summary>
    public interface IRandomSource
    {
        /// <summary>Returns a number from 0 up to, but not including, <paramref name="exclusiveMax"/>.</summary>
        int Next(int exclusiveMax);
    }
}
