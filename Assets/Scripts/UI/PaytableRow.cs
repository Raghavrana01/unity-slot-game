using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>One line of the paytable: three of a symbol and what they pay.</summary>
    public sealed class PaytableRow : MonoBehaviour
    {
        [SerializeField] private Image[] _symbolImages;
        [SerializeField] private TMP_Text _payoutText;

        public void Show(SymbolDefinition symbol)
        {
            foreach (Image image in _symbolImages)
            {
                image.sprite = symbol.Sprite;
            }

            _payoutText.text = symbol.FreeSpins > 0
                ? $"x{symbol.PayoutMultiplier} <size=60%>+{symbol.FreeSpins} FREE</size>"
                : $"x{symbol.PayoutMultiplier}";
        }
    }
}
