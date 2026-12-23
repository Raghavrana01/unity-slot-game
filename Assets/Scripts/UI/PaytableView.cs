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

        public void Initialise(IEnumerable<SymbolDefinition> symbols)
        {
            foreach (SymbolDefinition symbol in symbols.OrderByDescending(symbol => symbol.PayoutMultiplier))
            {
                Instantiate(_rowPrefab, _rowParent).Show(symbol);
            }
        }
    }
}
