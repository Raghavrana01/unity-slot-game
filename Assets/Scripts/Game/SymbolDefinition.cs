using SlotGame.Core;
using UnityEngine;

namespace SlotGame
{
    /// <summary>One symbol on the reels: its picture and what it pays.</summary>
    [CreateAssetMenu(menuName = "Slot Game/Symbol")]
    public sealed class SymbolDefinition : ScriptableObject
    {
        [SerializeField] private Sprite _sprite;

        [Tooltip("The same picture smeared up and down, shown while the reel is fast.")]
        [SerializeField] private Sprite _blurredSprite;

        [Tooltip("The supplied picture, shown when the player picks the original art.")]
        [SerializeField] private Sprite _originalSprite;

        [Tooltip("Three of this symbol pay the bet multiplied by this number.")]
        [SerializeField, Min(0)] private int _payoutMultiplier = 5;

        [Tooltip("Free spins awarded for three of this symbol.")]
        [SerializeField, Min(0)] private int _freeSpins;

        public int PayoutMultiplier => _payoutMultiplier;
        public int FreeSpins => _freeSpins;

        public Sprite GetSprite(ArtStyle style, bool isBlurred = false)
        {
            if (style == ArtStyle.Original)
            {
                return _originalSprite;
            }

            return isBlurred ? _blurredSprite : _sprite;
        }

        public SymbolRule ToRule()
        {
            return new SymbolRule(_payoutMultiplier, _freeSpins);
        }
    }
}
