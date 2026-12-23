using System;
using System.Collections;
using System.Diagnostics;
using SlotGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>
    /// Lets the player check the promised return: it plays thousands of real spins in the background
    /// and shows what came back next to the calculated figure.
    /// </summary>
    public sealed class OddsTestView : MonoBehaviour
    {
        private const int ShortTest = 10000;
        private const int LongTest = 1000000;
        // The short test is spread out so that the number can be seen settling.
        private const int ShortestTestFrames = 90;
        // Spins are played in small groups until this much of a frame is used, which keeps the screen moving.
        private const int SpinsPerGroup = 100;
        private const double MillisecondsPerFrame = 10;

        [SerializeField] private TMP_Text _measuredText;
        [SerializeField] private TMP_Text _calculatedText;
        [SerializeField] private TMP_Text _noteText;
        [SerializeField] private Button _shortButton;
        [SerializeField] private Button _longButton;

        private SlotRules _rules;
        private IRandomSource _random;

        public event Action Started;

        public void Initialise(SlotRules rules, IRandomSource random)
        {
            _rules = rules;
            _random = random;
            _calculatedText.text = Percent(rules.ReturnToPlayer());
        }

        private void Awake()
        {
            _shortButton.onClick.AddListener(() => Run(ShortTest));
            _longButton.onClick.AddListener(() => Run(LongTest));
        }

        private void OnEnable()
        {
            _measuredText.text = "?";
            _noteText.text = "The game plays itself with the same rules and random numbers as your spins. "
                + "Your chips are not used.";
            SetButtons(true);
        }

        private void Run(int spins)
        {
            Started?.Invoke();
            StartCoroutine(Play(spins));
        }

        // Closing the screen turns this object off, and Unity then stops the test by itself.
        private IEnumerator Play(int spins)
        {
            SetButtons(false);
            var test = new OddsTest(_rules, _random);
            int mostPerFrame = Mathf.Max(SpinsPerGroup, spins / ShortestTestFrames);
            var clock = new Stopwatch();
            while (test.PaidSpins < spins)
            {
                long stopAt = Math.Min(spins, test.PaidSpins + mostPerFrame);
                clock.Restart();
                while (test.PaidSpins < stopAt && clock.Elapsed.TotalMilliseconds < MillisecondsPerFrame)
                {
                    test.Play((int)Math.Min(SpinsPerGroup, stopAt - test.PaidSpins));
                }

                _measuredText.text = Percent(test.MeasuredReturn);
                _noteText.text = $"{test.PaidSpins:N0} spins...";
                yield return null;
            }

            _noteText.text = $"After {spins:N0} spins, about 19 tests in 20 land between "
                + $"{Percent(test.CalculatedReturn - test.Margin)} and {Percent(test.CalculatedReturn + test.Margin)}. "
                + "The rare jackpot causes most of the difference, and more spins make it smaller.";
            SetButtons(true);
        }

        private void SetButtons(bool isInteractable)
        {
            _shortButton.interactable = isInteractable;
            _longButton.interactable = isInteractable;
        }

        private static string Percent(double share) => $"{share * 100:0.0}%";
    }
}
