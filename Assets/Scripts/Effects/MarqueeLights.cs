using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>The row of bulbs around the machine. Every third bulb is lit and the pattern moves along.</summary>
    public sealed class MarqueeLights : MonoBehaviour
    {
        private const int Gap = 3;
        private const float DimBrightness = 0.25f;

        [SerializeField] private Image[] _bulbs;
        [SerializeField] private Color[] _colors;
        [SerializeField, Min(0f)] private float _calmSpeed = 4f;
        [SerializeField, Min(0f)] private float _excitedSpeed = 16f;

        private float _position;
        private int _shownStep = -1;
        private float _excitedUntil;

        /// <summary>Makes the lights race for a while.</summary>
        public void Excite(float seconds)
        {
            _excitedUntil = Time.time + seconds;
        }

        private void Update()
        {
            _position += Time.deltaTime * (Time.time < _excitedUntil ? _excitedSpeed : _calmSpeed);
            int step = (int)_position;
            if (step == _shownStep)
            {
                return;
            }

            _shownStep = step;
            for (int i = 0; i < _bulbs.Length; i++)
            {
                Color color = _colors[i % _colors.Length];
                bool isLit = (i + step) % Gap == 0;
                _bulbs[i].color = isLit ? color : new Color(
                    color.r * DimBrightness, color.g * DimBrightness, color.b * DimBrightness);
            }
        }
    }
}
