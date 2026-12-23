using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>Throws coins up from the machine. All coins are made once and reused.</summary>
    public sealed class CoinShower : MonoBehaviour
    {
        private const int MaxCoins = 150;
        private const float Gravity = 2600f;

        [SerializeField] private Image _coinPrefab;

        private readonly RectTransform[] _coins = new RectTransform[MaxCoins];
        private readonly Vector2[] _speeds = new Vector2[MaxCoins];
        private readonly float[] _spins = new float[MaxCoins];
        private int _next;
        private float _floor;

        private void Awake()
        {
            for (int i = 0; i < MaxCoins; i++)
            {
                _coins[i] = Instantiate(_coinPrefab, transform).rectTransform;
                _coins[i].gameObject.SetActive(false);
            }
        }

        public void Burst(int count)
        {
            _floor = -((RectTransform)transform).rect.height / 2f - 100f;
            for (int i = 0; i < Mathf.Min(count, MaxCoins); i++)
            {
                _coins[_next].gameObject.SetActive(true);
                _coins[_next].anchoredPosition = new Vector2(Random.Range(-260f, 260f), Random.Range(-420f, -260f));
                _coins[_next].localScale = Vector3.one * Random.Range(0.7f, 1.2f);
                _speeds[_next] = new Vector2(Random.Range(-720f, 720f), Random.Range(1100f, 2100f));
                _spins[_next] = Random.Range(6f, 16f);
                _next = (_next + 1) % MaxCoins;
            }
        }

        private void Update()
        {
            float step = Mathf.Min(Time.deltaTime, 0.05f);
            for (int i = 0; i < MaxCoins; i++)
            {
                RectTransform coin = _coins[i];
                if (!coin.gameObject.activeSelf)
                {
                    continue;
                }

                _speeds[i].y -= Gravity * step;
                coin.anchoredPosition += _speeds[i] * step;

                // Squeezing the width looks like the coin turning over.
                coin.localScale = new Vector3(coin.localScale.y * Mathf.Cos(Time.time * _spins[i]), coin.localScale.y, 1f);
                if (coin.anchoredPosition.y < _floor)
                {
                    coin.gameObject.SetActive(false);
                }
            }
        }
    }
}
