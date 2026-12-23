using System;
using System.Collections.Generic;
using System.Linq;
using SlotGame.Core;
using UnityEngine;

namespace SlotGame
{
    /// <summary>
    /// Every number a designer may want to change, in one asset. The odds come from how many
    /// times each symbol appears in the reel strip.
    /// </summary>
    [CreateAssetMenu(menuName = "Slot Game/Machine Config")]
    public sealed class SlotMachineConfig : ScriptableObject
    {
        [Header("Reels")]
        [SerializeField] private SymbolDefinition[] _symbols;

        [Tooltip("Order of the symbols around each reel. Repeat a symbol to make it more common.")]
        [SerializeField] private SymbolDefinition[] _reelStrip;

        [Header("Credits")]
        [SerializeField] private int[] _bets = { 10, 50, 100 };
        [SerializeField, Min(1)] private int _startingBalance = 1000;
        [SerializeField, Min(1)] private int _freeSpinMultiplier = 2;

        [Header("Bonuses")]
        [Tooltip("Most times in a row that one win can be doubled.")]
        [SerializeField, Min(0)] private int _maxDoubles = 5;
        [Tooltip("The second win in a row adds 1 x bet, the third 2 x bet, up to this many.")]
        [SerializeField, Min(0)] private int _maxStreakMultiplier = 3;
        [Tooltip("One lost paid spin in this many gives a surprise.")]
        [SerializeField, Min(0)] private int _lossesPerSurprise = 40;
        [Tooltip("Bet multipliers a surprise is picked from. Repeat one to make it more common.")]
        [SerializeField] private int[] _surprises = { 1, 1, 1, 1, 1, 1, 2, 2, 2, 5 };

        [Header("Lucky wheel")]
        [Tooltip("Paid spins for one turn of the wheel. Zero turns it off.")]
        [SerializeField, Min(0)] private int _spinsPerWheelTurn = 25;
        [Tooltip("Prizes clockwise from the top, as multiples of the average bet. The wheel picture has 12 slices.")]
        [SerializeField] private int[] _wheelSlices = { 10, 1, 2, 1, 3, 1, 2, 1, 5, 1, 2, 1 };

        public IReadOnlyList<SymbolDefinition> Symbols => _symbols;
        public IReadOnlyList<SymbolDefinition> ReelStrip => _reelStrip;
        public int FreeSpinMultiplier => _freeSpinMultiplier;

        public SlotRules CreateRules(int reelCount)
        {
            return new SlotRules(
                _symbols.Select(symbol => symbol.ToRule()),
                _reelStrip.Select(symbol => Array.IndexOf(_symbols, symbol)),
                _bets,
                reelCount,
                _startingBalance,
                _freeSpinMultiplier,
                _maxDoubles,
                new BonusRules(_maxStreakMultiplier, _lossesPerSurprise, _surprises),
                new WheelRules(_spinsPerWheelTurn, _wheelSlices));
        }
    }
}
