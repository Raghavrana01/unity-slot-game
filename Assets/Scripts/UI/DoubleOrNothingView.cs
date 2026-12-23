using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>Offers to risk the win on a coin flip, then flips the coin.</summary>
    public sealed class DoubleOrNothingView : MonoBehaviour
    {
        private const float TurnsPerSecond = 4f;
        private const float BounceHeight = 60f;

        [SerializeField] private TMP_Text _questionText;
        [SerializeField] private Image _coin;
        [SerializeField] private Sprite _winSide;
        [SerializeField] private Sprite _loseSide;
        [SerializeField] private Button _yesButton;
        [SerializeField] private Button _noButton;
        [Tooltip("One lamp for each double in a row.")]
        [SerializeField] private Image[] _lamps;
        [SerializeField] private Color _lampOn = Color.yellow;
        [SerializeField] private Color _lampOff = Color.gray;

        private bool _isAnswered;
        private float _coinHeight;

        public bool IsOpen => gameObject.activeSelf;

        /// <summary>The player's last answer.</summary>
        public bool IsAccepted { get; private set; }

        private void Awake()
        {
            _yesButton.onClick.AddListener(() => Answer(true));
            _noButton.onClick.AddListener(() => Answer(false));
            _coinHeight = _coin.rectTransform.anchoredPosition.y;
        }

        /// <summary>Shows the offer and waits for yes or no.</summary>
        public IEnumerator Ask(long pot, int winsInARow)
        {
            gameObject.SetActive(true);
            _questionText.text = $"DOUBLE OR NOTHING?\n<size=65%>Risk {pot:N0} to make it {pot * 2:N0}</size>";
            _coin.sprite = _winSide;
            _coin.rectTransform.localScale = Vector3.one;
            ShowLamps(winsInARow);
            SetButtons(true);
            _isAnswered = false;
            yield return new WaitUntil(() => _isAnswered);
        }

        /// <summary>Flips the coin and lands on a result that is already decided.</summary>
        public IEnumerator Flip(bool isWin, int winsInARow, float duration)
        {
            _questionText.text = "HERE IT GOES...";

            // An even number of half turns ends on the winning side and an odd number on the other.
            int halfTurns = Mathf.RoundToInt(duration * TurnsPerSecond) * 2 + (isWin ? 0 : 1);
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                float progress = time / duration;
                // Fast at first and slow at the end, which is where the tension is.
                float eased = 1f - (1f - progress) * (1f - progress);
                DrawCoin(eased * halfTurns, Mathf.Sin(progress * Mathf.PI) * BounceHeight);
                yield return null;
            }

            DrawCoin(halfTurns, 0f);
            _questionText.text = isWin ? "DOUBLED!" : "NOTHING!";
            ShowLamps(isWin ? winsInARow + 1 : 0);
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        private void DrawCoin(float halfTurns, float height)
        {
            float width = Mathf.Cos(halfTurns * Mathf.PI);
            _coin.sprite = width >= 0f ? _winSide : _loseSide;
            _coin.rectTransform.localScale = new Vector3(Mathf.Max(0.04f, Mathf.Abs(width)), 1f, 1f);
            _coin.rectTransform.anchoredPosition = new Vector2(0f, _coinHeight + height);
        }

        private void ShowLamps(int litCount)
        {
            for (int i = 0; i < _lamps.Length; i++)
            {
                _lamps[i].color = i < litCount ? _lampOn : _lampOff;
            }
        }

        private void Answer(bool isYes)
        {
            IsAccepted = isYes;
            _isAnswered = true;
            SetButtons(false);
        }

        private void SetButtons(bool isVisible)
        {
            _yesButton.gameObject.SetActive(isVisible);
            _noButton.gameObject.SetActive(isVisible);
        }
    }
}
