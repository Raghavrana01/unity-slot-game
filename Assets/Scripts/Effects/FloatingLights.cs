using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>Soft out-of-focus lights that rise slowly through the room.</summary>
    public sealed class FloatingLights : MonoBehaviour
    {
        [SerializeField] private Image _prefab;
        [SerializeField, Min(1)] private int _count = 26;
        [SerializeField] private Color[] _colors;

        private RectTransform[] _rects;
        private Image[] _images;
        private float[] _speeds;
        private float[] _phases;

        private void Start()
        {
            _rects = new RectTransform[_count];
            _images = new Image[_count];
            _speeds = new float[_count];
            _phases = new float[_count];
            Vector2 half = HalfSize();
            for (int i = 0; i < _count; i++)
            {
                _images[i] = Instantiate(_prefab, transform);
                _images[i].color = _colors[i % _colors.Length];
                _rects[i] = _images[i].rectTransform;
                _rects[i].sizeDelta = Vector2.one * Random.Range(14f, 64f);
                _rects[i].anchoredPosition = new Vector2(Random.Range(-half.x, half.x), Random.Range(-half.y, half.y));
                _speeds[i] = Random.Range(10f, 34f);
                _phases[i] = Random.Range(0f, Mathf.PI * 2f);
            }
        }

        private void Update()
        {
            Vector2 half = HalfSize();
            for (int i = 0; i < _count; i++)
            {
                Vector2 position = _rects[i].anchoredPosition;
                position += new Vector2(Mathf.Sin(Time.time * 0.4f + _phases[i]) * 8f, _speeds[i]) * Time.deltaTime;
                if (position.y > half.y + 40f)
                {
                    position = new Vector2(Random.Range(-half.x, half.x), -half.y - 40f);
                }

                _rects[i].anchoredPosition = position;
                Color color = _images[i].color;
                color.a = 0.10f + 0.14f * (Mathf.Sin(Time.time * 0.9f + _phases[i] * 3f) * 0.5f + 0.5f);
                _images[i].color = color;
            }
        }

        private Vector2 HalfSize()
        {
            return ((RectTransform)transform).rect.size / 2f;
        }
    }
}
