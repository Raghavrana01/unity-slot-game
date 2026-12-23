using System.Collections;
using System.Collections.Generic;
using SlotGame.Core;
using UnityEngine;

namespace SlotGame
{
    /// <summary>
    /// Draws one reel. Only a handful of symbol images exist; as the reel turns they are moved
    /// and given new pictures, so the strip looks endless without creating objects mid-spin.
    /// </summary>
    public sealed class ReelView : MonoBehaviour
    {
        // The window shows the middle symbol and part of its neighbours. One spare on each side
        // covers the symbols sliding in and out.
        private const int SymbolsAboveAndBelow = 2;
        private const int VisibleSymbols = SymbolsAboveAndBelow * 2 + 1;

        // The reel runs slightly past its stop and springs back, like a mechanical reel.
        private const float BounceSeconds = 0.24f;
        private const float BounceStops = 0.12f;

        [SerializeField] private SymbolView _symbolPrefab;
        [SerializeField] private RectTransform _symbolParent;
        [SerializeField, Min(1f)] private float _symbolSpacing = 96f;

        private readonly SymbolView[] _symbols = new SymbolView[VisibleSymbols];
        private IReadOnlyList<SymbolDefinition> _strip;
        private int _currentStop;

        public void Initialise(IReadOnlyList<SymbolDefinition> strip, int startStop)
        {
            _strip = strip;
            _currentStop = startStop;
            for (int i = 0; i < VisibleSymbols; i++)
            {
                _symbols[i] = Instantiate(_symbolPrefab, _symbolParent);
            }

            DrawAt(startStop);
        }

        /// <summary>Turns the reel and finishes on <paramref name="targetStop"/>.</summary>
        public IEnumerator Spin(int targetStop, int fullTurns, float duration, float slowDownShare)
        {
            var motion = new ReelMotion(_currentStop, targetStop, _strip.Count, fullTurns, duration, slowDownShare);
            float bounceStart = duration - BounceSeconds / 2f;
            float end = bounceStart + BounceSeconds;

            for (float time = 0f; time < end; time += Time.deltaTime)
            {
                float bounce = Mathf.Clamp01((time - bounceStart) / BounceSeconds);
                DrawAt(motion.PositionAt(time) + BounceStops * Mathf.Sin(bounce * Mathf.PI));
                yield return null;
            }

            _currentStop = targetStop;
            DrawAt(targetStop);
        }

        /// <summary>Starts or stops the pulse on the symbol resting on the pay line.</summary>
        public void SetWinning(bool isWinning)
        {
            _symbols[SymbolsAboveAndBelow].SetWinning(isWinning);
        }

        // "position" is the stop at the centre of the window. Its whole part picks the symbols and
        // its fraction slides them down, so symbols move from the top of the window to the bottom.
        private void DrawAt(double position)
        {
            int centreStop = (int)System.Math.Floor(position);
            float fraction = (float)(position - centreStop);

            for (int i = 0; i < VisibleSymbols; i++)
            {
                int offset = i - SymbolsAboveAndBelow;
                _symbols[i].Show(_strip[WrapStop(centreStop + offset)].Sprite);
                _symbols[i].SetVerticalPosition((offset - fraction) * _symbolSpacing);
            }
        }

        // C#'s % keeps the sign, so -1 % 16 is -1. Adding the length first keeps it on the strip.
        private int WrapStop(int stop)
        {
            return (stop % _strip.Count + _strip.Count) % _strip.Count;
        }
    }
}
