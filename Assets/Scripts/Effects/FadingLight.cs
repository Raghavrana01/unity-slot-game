using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>A light that comes on for a moment and fades. It can also turn, as the rays behind the machine do.</summary>
    [RequireComponent(typeof(Image))]
    public sealed class FadingLight : MonoBehaviour
    {
        private const float FadeInSeconds = 0.15f;

        [SerializeField] private Image _image;
        [SerializeField] private float _turnSpeed;
        [SerializeField, Range(0f, 1f)] private float _brightness = 0.8f;
        [Tooltip("How much the light beats while it is on.")]
        [SerializeField, Range(0f, 1f)] private float _beat;

        private float _age;
        private float _seconds;

        public void Show(Color color, float seconds)
        {
            // Starts again from the current brightness, so a new flash never blinks off first.
            _age = gameObject.activeSelf ? FadeInSeconds : 0f;
            _seconds = seconds;
            color.a = _image.color.a;
            _image.color = color;
            gameObject.SetActive(true);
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
            float fadeOut = Mathf.Clamp01((_seconds - _age) / (_seconds * 0.5f));
            float beat = 1f - _beat * (Mathf.Sin(_age * 9f) * 0.5f + 0.5f);
            Color color = _image.color;
            color.a = Mathf.Clamp01(_age / FadeInSeconds) * fadeOut * beat * _brightness;
            _image.color = color;
            transform.Rotate(0f, 0f, _turnSpeed * Time.deltaTime);
        }
    }
}
