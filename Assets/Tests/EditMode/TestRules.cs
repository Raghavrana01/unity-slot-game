using SlotGame.Core;

namespace SlotGame.Tests
{
    /// <summary>The same numbers as Assets/Settings/SlotMachineConfig.asset.</summary>
    internal static class TestRules
    {
        public const int Cherry = 0;
        public const int Bell = 1;
        public const int Bar = 2;
        public const int Seven = 3;

        // Stops used by the tests: 0 is a cherry, 1 a bell, 3 a bar and 7 a seven.
        public const int CherryStop = 0;
        public const int BellStop = 1;
        public const int BarStop = 3;
        public const int SevenStop = 7;

        public static SlotRules Create()
        {
            return new SlotRules(
                symbols: new[]
                {
                    new SymbolRule(payoutMultiplier: 5),
                    new SymbolRule(payoutMultiplier: 8, freeSpins: 3),
                    new SymbolRule(payoutMultiplier: 20),
                    new SymbolRule(payoutMultiplier: 100)
                },
                reelStrip: new[]
                {
                    Cherry, Bell, Cherry, Bar, Cherry, Bell, Cherry, Seven,
                    Bar, Cherry, Bell, Cherry, Bar, Cherry, Bell, Seven
                },
                bets: new[] { 10, 50, 100 },
                reelCount: 3,
                startingBalance: 1000,
                freeSpinMultiplier: 2);
        }
    }
}
