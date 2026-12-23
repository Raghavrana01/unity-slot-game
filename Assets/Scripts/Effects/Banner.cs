using TMPro;
using UnityEngine;

namespace SlotGame
{
    /// <summary>Big words that jump out over the machine and fade away.</summary>
    public sealed class Banner : MonoBehaviour
    {
        private const float PopSeconds = 0.28f;
        private const float FadeSeconds = 0.35f;
        private const float Overshoot = 2.2f;

        [SerializeField] private TMP_Text _text;

        private float _age;
        private float _seconds;

        public void Show(string words, Color color, float seconds = 1.3f)
        {
            gameObject.SetActive(true);
            _text.text = words;
            // Light at the top and full colour at the bottom, like polished metal.
            Color top = Color.Lerp(color, Color.white, 0.75f);
            _text.colorGradient = new VertexGradient(top, top, color, color);
            _seconds = seconds;
            _age = 0f;
            Draw();
        }

        private void Update()
        {
            _age += Time.deltaTime;
            Draw();
            if (_age >= _seconds)
            {
                gameObject.SetActive(false);
            }
        }

        private void Draw()
        {
            // Grows a little too large, then settles.
            float t = Mathf.Clamp01(_age / PopSeconds) - 1f;
            float pop = 1f + (Overshoot + 1f) * t * t * t + Overshoot * t * t;
            transform.localScale = Vector3.one * Mathf.Max(0f, pop * (1f + 0.03f * _age));
            _text.alpha = Mathf.Clamp01((_seconds - _age) / FadeSeconds);
        }
    }
}
