using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>Throws coins up from the machine. All coins are made once and reused.</summary>
    public sealed class CoinShower : MonoBehaviour
    {
        private const int MaxCoins = 150;
        private const float Gravity = 2300f;

        [SerializeField] private Image _coinPrefab;
        [Tooltip("The coin at each step of half a turn.")]
        [SerializeField] private Sprite[] _turningCoin;

        private readonly Image[] _coins = new Image[MaxCoins];
        private readonly Vector2[] _speeds = new Vector2[MaxCoins];
        private readonly float[] _spins = new float[MaxCoins];
        private int _next;
        private float _floor;

        private void Awake()
        {
            for (int i = 0; i < MaxCoins; i++)
            {
                _coins[i] = Instantiate(_coinPrefab, transform);
                _coins[i].gameObject.SetActive(false);
            }
        }

        public void Burst(int count)
        {
            _floor = -((RectTransform)transform).rect.height / 2f - 100f;
            for (int i = 0; i < Mathf.Min(count, MaxCoins); i++)
            {
                RectTransform coin = _coins[_next].rectTransform;
                coin.gameObject.SetActive(true);
                coin.anchoredPosition = new Vector2(Random.Range(-420f, 420f), Random.Range(-620f, -480f));
                coin.localScale = Vector3.one * Random.Range(0.6f, 1.35f);
                coin.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-40f, 40f));
                _speeds[_next] = new Vector2(Random.Range(-560f, 560f), Random.Range(1250f, 2150f));
                _spins[_next] = Random.Range(12f, 34f);
                _next = (_next + 1) % MaxCoins;
            }
        }

        private void Update()
        {
            float step = Mathf.Min(Time.deltaTime, 0.05f);
            for (int i = 0; i < MaxCoins; i++)
            {
                Image coin = _coins[i];
                if (!coin.gameObject.activeSelf)
                {
                    continue;
                }

                _speeds[i].y -= Gravity * step;
                coin.rectTransform.anchoredPosition += _speeds[i] * step;
                coin.sprite = _turningCoin[(int)(Time.time * _spins[i] + i) % _turningCoin.Length];
                if (coin.rectTransform.anchoredPosition.y < _floor)
                {
                    coin.gameObject.SetActive(false);
                }
            }
        }
    }
}
