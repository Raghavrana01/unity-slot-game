using System;
using SlotGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>The screen with the player's records. <see cref="OddsTestView"/> fills its other half.</summary>
    public sealed class RecordsView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _biggestWinText;
        [SerializeField] private TMP_Text _bestStreakText;
        [SerializeField] private TMP_Text _spinsPlayedText;
        [SerializeField] private Button _closeButton;

        public event Action Closed;

        public bool IsOpen => gameObject.activeSelf;

        private void Awake()
        {
            _closeButton.onClick.AddListener(Close);
        }

        public void Open(PlayerRecords records)
        {
            _biggestWinText.text = records.BiggestWin.ToString("N0");
            _bestStreakText.text = records.BestStreak.ToString("N0");
            _spinsPlayedText.text = records.SpinsPlayed.ToString("N0");
            gameObject.SetActive(true);
        }

        private void Close()
        {
            gameObject.SetActive(false);
            Closed?.Invoke();
        }
    }
}
