using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>The lucky wheel over the whole screen. It turns to a slice that is already decided.</summary>
    public sealed class WheelView : MonoBehaviour
    {
        private const float FullTurn = 360f;
        // Longest distance from the middle of a slice, as a share of its half. It never stops on a line.
        private const float MostOffCentre = 0.75f;
        // Holding Space starts the wheel by itself, but only after there was time to see it.
        private const float SecondsBeforeSpace = 0.8f;

        [Tooltip("The picture has this many slices painted on it, so the settings need the same number.")]
        [SerializeField] private RectTransform _disc;
        [SerializeField] private TMP_Text _labelPrefab;
        [SerializeField] private float _labelDistance = 215f;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _messageText;
        [SerializeField] private Button _startButton;
        [SerializeField, Min(1)] private int _turns = 5;
        [SerializeField, Min(0.5f)] private float _duration = 4.5f;

        private float _sliceAngle;
        private int _spinsPerTurn;
        private bool _isStarted;

        /// <summary>A peg passed the pointer.</summary>
        public event Action PegPassed;

        /// <summary>Writes the prizes on the slices, so the wheel always shows the real rules.</summary>
        public void Initialise(int spinsPerTurn, IReadOnlyList<int> slices)
        {
            _spinsPerTurn = spinsPerTurn;
            _sliceAngle = FullTurn / Mathf.Max(1, slices.Count);
            for (int i = 0; i < slices.Count; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, 0f, -i * _sliceAngle);
                TMP_Text label = Instantiate(_labelPrefab, _disc);
                label.text = $"x{slices[i]}";
                label.rectTransform.localRotation = turn;
                label.rectTransform.anchoredPosition = turn * Vector3.up * _labelDistance;
                label.gameObject.SetActive(true);
            }

            _startButton.onClick.AddListener(() => _isStarted = true);
        }

        /// <summary>Shows the wheel and waits for the player to start it.</summary>
        public IEnumerator WaitForStart()
        {
            gameObject.SetActive(true);
            _titleText.text = "LUCKY\nWHEEL";
            _messageText.text = $"{_spinsPerTurn} spins earned you a free turn.\nIt pays a multiple of your average bet.";
            _startButton.gameObject.SetActive(true);
            _isStarted = false;
            float opened = Time.time;
            yield return new WaitUntil(() => _isStarted
                || (Input.GetKey(KeyCode.Space) && Time.time - opened > SecondsBeforeSpace));
            _startButton.gameObject.SetActive(false);
        }

        public IEnumerator Turn(int slice)
        {
            _messageText.text = "Round and round...";
            float start = _disc.localEulerAngles.z;

            // Only where inside the slice it stops, which changes nothing about the prize.
            float offCentre = UnityEngine.Random.Range(-MostOffCentre, MostOffCentre) * _sliceAngle / 2f;
            float distance = Mathf.Repeat(start - slice * _sliceAngle - offCentre, FullTurn) + _turns * FullTurn;
            int lastPeg = PegAt(start);
            for (float time = 0f; time < _duration; time += Time.deltaTime)
            {
                // Fast at first and very slow at the end.
                float left = 1f - time / _duration;
                float angle = start - distance * (1f - left * left * left);
                _disc.localEulerAngles = new Vector3(0f, 0f, angle);
                if (PegAt(angle) != lastPeg)
                {
                    lastPeg = PegAt(angle);
                    PegPassed?.Invoke();
                }

                yield return null;
            }

            _disc.localEulerAngles = new Vector3(0f, 0f, start - distance);
        }

        public void ShowPrize(int multiple, long prize)
        {
            _titleText.text = $"x{multiple}";
            _messageText.text = $"<size=170%>+{prize:N0} CHIPS</size>";
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        // The pegs stand between the slices.
        private int PegAt(float angle) => Mathf.FloorToInt(angle / _sliceAngle + 0.5f);
    }
}
