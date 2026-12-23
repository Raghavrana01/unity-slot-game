using System.Collections;
using System.Collections.Generic;
using SlotGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>
    /// The table for Follow the Ace. It acts out the swaps it is given and reports which card was picked.
    /// </summary>
    public sealed class AceChallengeView : MonoBehaviour
    {
        private const float TurnSeconds = 0.26f;
        private const float LiftHeight = 26f;
        // How far the two moving cards pass in front of and behind each other.
        private const float PassDistance = 80f;
        private const float PassScale = 0.12f;

        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _messageText;
        [Tooltip("From left to right. The first one is the ace.")]
        [SerializeField] private Button[] _cards;
        [Tooltip("The front of each card, in the same order.")]
        [SerializeField] private Sprite[] _fronts;
        [SerializeField] private Sprite _back;
        [SerializeField] private Image[] _lamps;
        [SerializeField] private Color _lampOn = Color.yellow;
        [SerializeField] private Color _lampOff = Color.gray;

        private readonly List<float> _places = new List<float>();
        // _cardAt[place] is the card lying there.
        private int[] _cardAt;
        private float _height;
        private bool _isPicking;

        public bool IsOpen => gameObject.activeSelf;

        /// <summary>The place the player picked last, counted from the left.</summary>
        public int PickedPlace { get; private set; }

        private void Awake()
        {
            for (int i = 0; i < _cards.Length; i++)
            {
                int card = i;
                _cards[i].onClick.AddListener(() => Pick(card));
                Vector2 position = _cards[i].image.rectTransform.anchoredPosition;
                _places.Add(position.x);
                _height = position.y;
            }
        }

        public void Open()
        {
            gameObject.SetActive(true);
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        public void ShowMessage(string title, string message)
        {
            _titleText.text = title;
            _messageText.text = message;
        }

        public void ShowRoundsWon(int count)
        {
            for (int i = 0; i < _lamps.Length; i++)
            {
                _lamps[i].color = i < count ? _lampOn : _lampOff;
            }
        }

        /// <summary>Lays the cards face up with the ace in the given place, then turns them over.</summary>
        public IEnumerator Deal(int acePlace, float lookSeconds)
        {
            _isPicking = false;
            _cardAt = new int[_cards.Length];
            for (int place = 0, other = 1; place < _cardAt.Length; place++)
            {
                _cardAt[place] = place == acePlace ? 0 : other++;
                Image image = ImageAt(place);
                image.sprite = _fronts[_cardAt[place]];
                image.color = Color.white;
                Put(image, _places[place], 0f, 1f);
            }

            yield return new WaitForSeconds(lookSeconds);
            yield return TurnAll(toFront: false);
            yield return new WaitForSeconds(0.25f);
        }

        /// <summary>Slides two cards past each other.</summary>
        public IEnumerator Swap(CardSwap swap, float seconds)
        {
            Image front = ImageAt(swap.First);
            Image behind = ImageAt(swap.Second);
            front.transform.SetAsLastSibling();
            float from = _places[swap.First];
            float to = _places[swap.Second];
            for (float time = 0f; time < seconds; time += Time.deltaTime)
            {
                float progress = Mathf.SmoothStep(0f, 1f, time / seconds);
                float arc = Mathf.Sin(progress * Mathf.PI);
                Put(front, Mathf.Lerp(from, to, progress), -arc * PassDistance, 1f + arc * PassScale);
                Put(behind, Mathf.Lerp(to, from, progress), arc * PassDistance, 1f - arc * PassScale);
                yield return null;
            }

            Put(front, to, 0f, 1f);
            Put(behind, from, 0f, 1f);
            (_cardAt[swap.First], _cardAt[swap.Second]) = (_cardAt[swap.Second], _cardAt[swap.First]);
        }

        /// <summary>Waits until the player clicks a card or presses 1, 2 or 3.</summary>
        public IEnumerator WaitForPick()
        {
            _isPicking = true;
            yield return new WaitUntil(() => !_isPicking);
        }

        /// <summary>Turns over the picked card, then the others.</summary>
        public IEnumerator Reveal()
        {
            Image picked = ImageAt(PickedPlace);
            Put(picked, _places[PickedPlace], LiftHeight, 1.08f);
            yield return Turn(picked, _fronts[_cardAt[PickedPlace]]);
            yield return new WaitForSeconds(0.35f);
            yield return TurnAll(toFront: true);
        }

        private void Update()
        {
            for (int place = 0; _isPicking && place < _cards.Length; place++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + place) || Input.GetKeyDown(KeyCode.Keypad1 + place))
                {
                    PickedPlace = place;
                    _isPicking = false;
                }
            }
        }

        private void Pick(int card)
        {
            if (_isPicking)
            {
                PickedPlace = System.Array.IndexOf(_cardAt, card);
                _isPicking = false;
            }
        }

        private Image ImageAt(int place)
        {
            return _cards[_cardAt[place]].image;
        }

        private void Put(Image image, float x, float lift, float scale)
        {
            image.rectTransform.anchoredPosition = new Vector2(x, _height + lift);
            image.rectTransform.localScale = Vector3.one * scale;
        }

        private IEnumerator TurnAll(bool toFront)
        {
            for (int place = 0; place < _cardAt.Length; place++)
            {
                Sprite side = toFront ? _fronts[_cardAt[place]] : _back;
                if (ImageAt(place).sprite != side)
                {
                    StartCoroutine(Turn(ImageAt(place), side));
                }
            }

            yield return new WaitForSeconds(TurnSeconds + 0.05f);
        }

        // Narrows the card to nothing, changes the picture, and widens it again.
        private static IEnumerator Turn(Image image, Sprite side)
        {
            float height = image.rectTransform.localScale.y;
            for (float time = 0f; time < TurnSeconds; time += Time.deltaTime)
            {
                float turn = time / TurnSeconds;
                if (turn >= 0.5f)
                {
                    image.sprite = side;
                }

                image.rectTransform.localScale = new Vector3(
                    height * Mathf.Max(0.03f, Mathf.Abs(Mathf.Cos(turn * Mathf.PI))), height, 1f);
                yield return null;
            }

            image.sprite = side;
            image.rectTransform.localScale = Vector3.one * height;
        }
    }
}
