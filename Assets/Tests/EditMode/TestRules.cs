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

        public const int LossesPerSurprise = 40;
        public const int SpinsPerWheelTurn = 25;

        /// <param name="lossesPerSurprise">
        /// Off by default, so tests with a prepared list of numbers only need to list the reel stops.
        /// </param>
        /// <param name="spinsPerWheelTurn">Off by default for the same reason.</param>
        public static SlotRules Create(int lossesPerSurprise = 0, int spinsPerWheelTurn = 0)
        {
            return new SlotRules(
                symbols: new[]
                {
                    new SymbolRule(payoutMultiplier: 4),
                    new SymbolRule(payoutMultiplier: 8, freeSpins: 3),
                    new SymbolRule(payoutMultiplier: 15),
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
                freeSpinMultiplier: 2,
                maxDoubles: 5,
                bonuses: new BonusRules(
                    maxStreakMultiplier: 3, lossesPerSurprise, surprises: new[] { 1, 1, 1, 1, 1, 1, 2, 2, 2, 5 }),
                wheel: new WheelRules(spinsPerWheelTurn, slices: new[] { 10, 1, 2, 1, 3, 1, 2, 1, 5, 1, 2, 1 }));
        }

        /// <summary>Every rule of the real game switched on.</summary>
        public static SlotRules CreateFullGame() => Create(LossesPerSurprise, SpinsPerWheelTurn);
    }
}
