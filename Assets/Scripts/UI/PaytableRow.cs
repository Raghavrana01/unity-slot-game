using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>One line of the paytable: a symbol and what three of it pay.</summary>
    public sealed class PaytableRow : MonoBehaviour
    {
        [SerializeField] private Image _symbolImage;
        [SerializeField] private TMP_Text _payoutText;
        [SerializeField] private TMP_Text _freeSpinsText;

        private SymbolDefinition _symbol;

        public void Show(SymbolDefinition symbol)
        {
            _symbol = symbol;
            _payoutText.text = $"x{symbol.PayoutMultiplier}";
            _freeSpinsText.text = symbol.FreeSpins > 0 ? $"+{symbol.FreeSpins} FREE SPINS" : "";
            if (symbol.FreeSpins > 0)
            {
                // Makes room for the second line.
                _payoutText.rectTransform.anchoredPosition += new Vector2(0f, 14f);
            }
        }

        public void ShowArt(ArtStyle style)
        {
            _symbolImage.sprite = _symbol.GetSprite(style);
        }
    }
}
