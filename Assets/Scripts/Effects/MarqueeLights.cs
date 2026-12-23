using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>
    /// The bulbs and neon tubes on the machine. The machine picture shows them switched on; this
    /// adds the glow, which chases around the arch and breathes in the tubes.
    /// </summary>
    public sealed class MarqueeLights : MonoBehaviour
    {
        private const int Gap = 5;
        private const float CalmBreath = 0.12f;
        private const float ExcitedBreath = 0.35f;

        [SerializeField] private Image[] _bulbs;
        [SerializeField] private Image _neon;
        [SerializeField, Min(0f)] private float _calmSpeed = 5f;
        [SerializeField, Min(0f)] private float _excitedSpeed = 22f;

        private float _position;
        private float _excitedUntil;
        private float _excitement;

        /// <summary>Makes the lights race for a while.</summary>
        public void Excite(float seconds)
        {
            _excitedUntil = Time.time + seconds;
        }

        private void Update()
        {
            _excitement = Mathf.MoveTowards(_excitement, Time.time < _excitedUntil ? 1f : 0f, Time.deltaTime * 3f);
            _position += Time.deltaTime * Mathf.Lerp(_calmSpeed, _excitedSpeed, _excitement);

            for (int i = 0; i < _bulbs.Length; i++)
            {
                // How far this bulb is behind the moving light: 0 is right at the front.
                float behind = Mathf.Repeat(_position - i, Gap) / Gap;
                SetAlpha(_bulbs[i], Mathf.Lerp(0.12f, 0.95f, (1f - behind) * (1f - behind)));
            }

            float breath = Mathf.Sin(Time.time * Mathf.Lerp(1.6f, 14f, _excitement)) * 0.5f + 0.5f;
            SetAlpha(_neon, 1f - breath * Mathf.Lerp(CalmBreath, ExcitedBreath, _excitement));
        }

        private static void SetAlpha(Graphic graphic, float alpha)
        {
            Color color = graphic.color;
            color.a = alpha;
            graphic.color = color;
        }
    }
}
