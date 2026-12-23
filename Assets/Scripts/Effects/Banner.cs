using TMPro;
using UnityEngine;

namespace SlotGame
{
    /// <summary>Big words that jump out over the machine and fade away.</summary>
    public sealed class Banner : MonoBehaviour
    {
        private const float PopSeconds = 0.18f;
        private const float FadeSeconds = 0.35f;

        [SerializeField] private TMP_Text _text;

        private float _age;
        private float _seconds;

        public void Show(string words, Color color, float seconds = 1.3f)
        {
            gameObject.SetActive(true);
            _text.text = words;
            _text.color = color;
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
            float pop = Mathf.Clamp01(_age / PopSeconds);
            transform.localScale = Vector3.one * Mathf.Lerp(2.2f, 1f, pop);
            _text.alpha = Mathf.Min(pop, Mathf.Clamp01((_seconds - _age) / FadeSeconds));
        }
    }
}
