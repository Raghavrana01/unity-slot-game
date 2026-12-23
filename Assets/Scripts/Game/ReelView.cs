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
        private const float HalfPi = Mathf.PI / 2f;

        [SerializeField] private SymbolView _symbolPrefab;
        [SerializeField] private RectTransform _symbolParent;
        [SerializeField, Min(1f)] private float _symbolSpacing = 250f;
        [Tooltip("The symbols sit on a drum of this size, so they flatten towards the edges.")]
        [SerializeField, Min(1f)] private float _drumRadius = 330f;
        [Tooltip("Stops per second from which the symbols blur.")]
        [SerializeField, Min(0f)] private float _blurSpeed = 14f;

        [Header("Original art")]
        [Tooltip("Parts of the 3D reel, hidden when the original art is shown.")]
        [SerializeField] private GameObject[] _casinoParts;
        [SerializeField] private Vector2 _originalWindowSize = new Vector2(187f, 364f);
        [SerializeField, Min(0.1f)] private float _originalSymbolScale = 0.544f;
        [Tooltip("Distance between symbols on the flat strip, before they are scaled.")]
        [SerializeField, Min(1f)] private float _originalSpacing = 305f;

        private readonly SymbolView[] _symbols = new SymbolView[VisibleSymbols];
        private IReadOnlyList<SymbolDefinition> _strip;
        private int _currentStop;
        private double _shownPosition;
        private Vector2 _casinoWindowSize;
        private ArtStyle _style;

        private void Awake()
        {
            _casinoWindowSize = ((RectTransform)transform).sizeDelta;
        }

        public void Initialise(IReadOnlyList<SymbolDefinition> strip, int startStop)
        {
            _strip = strip;
            _currentStop = startStop;
            _shownPosition = startStop;
            for (int i = 0; i < VisibleSymbols; i++)
            {
                _symbols[i] = Instantiate(_symbolPrefab, _symbolParent);
            }

            DrawAt(startStop);
        }

        /// <summary>Shows the round 3D reel or the flat original one. The result on the pay line stays the same.</summary>
        public void ShowArt(ArtStyle style)
        {
            _style = style;
            bool isOriginal = style == ArtStyle.Original;
            foreach (GameObject part in _casinoParts)
            {
                part.SetActive(!isOriginal);
            }

            ((RectTransform)transform).sizeDelta = isOriginal ? _originalWindowSize : _casinoWindowSize;
            float scale = isOriginal ? _originalSymbolScale : 1f;
            _symbolParent.localScale = new Vector3(scale, scale, 1f);
            DrawAt(_shownPosition);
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
                double position = motion.PositionAt(time) + BounceStops * Mathf.Sin(bounce * Mathf.PI);
                double speed = (position - _shownPosition) / Mathf.Max(Time.deltaTime, 0.001f);
                DrawAt(position, speed > _blurSpeed);
                _shownPosition = position;
                yield return null;
            }

            _currentStop = targetStop;
            _shownPosition = targetStop;
            DrawAt(targetStop);
        }

        /// <summary>Starts or stops the pulse on the symbol resting on the pay line.</summary>
        public void SetWinning(bool isWinning)
        {
            _symbols[SymbolsAboveAndBelow].SetWinning(isWinning);
        }

        // "position" is the stop at the centre of the window. Its whole part picks the symbols and
        // its fraction slides them down, so symbols move from the top of the window to the bottom.
        private void DrawAt(double position, bool isBlurred = false)
        {
            int centreStop = (int)System.Math.Floor(position);
            float fraction = (float)(position - centreStop);

            for (int i = 0; i < VisibleSymbols; i++)
            {
                int offset = i - SymbolsAboveAndBelow;
                SymbolDefinition symbol = _strip[WrapStop(centreStop + offset)];
                _symbols[i].Show(symbol.GetSprite(_style, isBlurred));

                if (_style == ArtStyle.Original)
                {
                    _symbols[i].Place((offset - fraction) * _originalSpacing, 1f);
                    continue;
                }

                // Distance along the drum becomes an angle, then a height and a flatness.
                float angle = Mathf.Clamp((offset - fraction) * _symbolSpacing / _drumRadius, -HalfPi, HalfPi);
                _symbols[i].Place(_drumRadius * Mathf.Sin(angle), Mathf.Cos(angle));
            }
        }

        // C#'s % keeps the sign, so -1 % 16 is -1. Adding the length first keeps it on the strip.
        private int WrapStop(int stop)
        {
            return (stop % _strip.Count + _strip.Count) % _strip.Count;
        }
    }
}
