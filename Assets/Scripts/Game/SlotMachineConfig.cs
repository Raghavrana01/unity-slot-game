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
                _freeSpinMultiplier);
        }
    }
}
