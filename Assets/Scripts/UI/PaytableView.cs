using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SlotGame
{
    /// <summary>Lists what each symbol pays. Built from the config, so it can never be out of date.</summary>
    public sealed class PaytableView : MonoBehaviour
    {
        [SerializeField] private PaytableRow _rowPrefab;
        [SerializeField] private Transform _rowParent;

        private readonly List<PaytableRow> _rows = new List<PaytableRow>();

        public void Initialise(IEnumerable<SymbolDefinition> symbols)
        {
            foreach (SymbolDefinition symbol in symbols.OrderByDescending(symbol => symbol.PayoutMultiplier))
            {
                PaytableRow row = Instantiate(_rowPrefab, _rowParent);
                row.Show(symbol);
                _rows.Add(row);
            }
        }

        public void ShowArt(ArtStyle style)
        {
            foreach (PaytableRow row in _rows)
            {
                row.ShowArt(style);
            }
        }
    }
}
