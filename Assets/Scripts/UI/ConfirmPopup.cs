using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>A yes or no question over the whole screen.</summary>
    public sealed class ConfirmPopup : MonoBehaviour
    {
        [SerializeField] private TMP_Text _questionText;
        [SerializeField] private Button _yesButton;
        [SerializeField] private Button _noButton;

        private Action<bool> _onAnswered;

        public bool IsOpen => gameObject.activeSelf;

        private void Awake()
        {
            _yesButton.onClick.AddListener(() => Answer(true));
            _noButton.onClick.AddListener(() => Answer(false));
        }

        /// <param name="question">Text to show.</param>
        /// <param name="onAnswered">Called with true for yes and false for no.</param>
        public void Ask(string question, Action<bool> onAnswered)
        {
            _questionText.text = question;
            _onAnswered = onAnswered;
            gameObject.SetActive(true);
        }

        private void Answer(bool isYes)
        {
            gameObject.SetActive(false);
            _onAnswered?.Invoke(isYes);
        }
    }
}
