using UnityEngine;

namespace SlotGame
{
    /// <summary>Shakes the machine and everything around it for a moment.</summary>
    public sealed class ScreenShake : MonoBehaviour
    {
        private const float Seconds = 0.6f;

        private RectTransform _rect;
        private Vector2 _home;
        private float _strength;
        private float _timeLeft;

        private void Awake()
        {
            _rect = (RectTransform)transform;
            _home = _rect.anchoredPosition;
        }

        /// <param name="strength">Furthest move, in canvas units.</param>
        public void Shake(float strength)
        {
            _strength = strength;
            _timeLeft = Seconds;
        }

        private void Update()
        {
            if (_timeLeft <= 0f)
            {
                return;
            }

            _timeLeft -= Time.deltaTime;
            float fade = Mathf.Clamp01(_timeLeft / Seconds);
            _rect.anchoredPosition = _home + Random.insideUnitCircle * (_strength * fade);
        }
    }
}
