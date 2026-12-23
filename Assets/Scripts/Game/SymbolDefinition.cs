using SlotGame.Core;
using UnityEngine;

namespace SlotGame
{
    /// <summary>One symbol on the reels: its picture and what it pays.</summary>
    [CreateAssetMenu(menuName = "Slot Game/Symbol")]
    public sealed class SymbolDefinition : ScriptableObject
    {
        [SerializeField] private Sprite _sprite;

        [Tooltip("Three of this symbol pay the bet multiplied by this number.")]
        [SerializeField, Min(0)] private int _payoutMultiplier = 5;

        [Tooltip("Free spins awarded for three of this symbol.")]
        [SerializeField, Min(0)] private int _freeSpins;

        public Sprite Sprite => _sprite;
        public int PayoutMultiplier => _payoutMultiplier;
        public int FreeSpins => _freeSpins;

        public SymbolRule ToRule()
        {
            return new SymbolRule(_payoutMultiplier, _freeSpins);
        }
    }
}
