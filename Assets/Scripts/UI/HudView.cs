using System;
using System.Collections;
using SlotGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>Shows credits, bet, last win and messages, and reports clicks on the bet buttons.</summary>
    public sealed class HudView : MonoBehaviour
    {
        private const string NumberFormat = "N0";

        [SerializeField] private TMP_Text _balanceText;
        [SerializeField] private TMP_Text _betText;
        [SerializeField] private TMP_Text _winText;
        [SerializeField] private TMP_Text _messageText;
        [SerializeField] private Button _lowerBetButton;
        [SerializeField] private Button _raiseBetButton;
        [SerializeField] private Button _newGameButton;

        public event Action LowerBetClicked;
        public event Action RaiseBetClicked;
        public event Action NewGameClicked;

        private void Awake()
        {
            _lowerBetButton.onClick.AddListener(() => LowerBetClicked?.Invoke());
            _raiseBetButton.onClick.AddListener(() => RaiseBetClicked?.Invoke());
            _newGameButton.onClick.AddListener(() => NewGameClicked?.Invoke());
        }

        public void ShowMessage(string message)
        {
            _messageText.text = message;
        }

        public void ShowBalance(int balance)
        {
            _balanceText.text = balance.ToString(NumberFormat);
        }

        public void ShowWin(int win)
        {
            _winText.text = win.ToString(NumberFormat);
        }

        /// <summary>Updates the bet and turns off any button that would do nothing.</summary>
        public void ShowControls(SlotMachine machine, bool isPlaying)
        {
            _betText.text = machine.Bet.ToString(NumberFormat);
            _lowerBetButton.interactable = !isPlaying && machine.CanLowerBet;
            _raiseBetButton.interactable = !isPlaying && machine.CanRaiseBet;
            _newGameButton.interactable = !isPlaying;
        }

        /// <summary>Counts the win up while adding it to the balance on screen.</summary>
        public IEnumerator CountUpWin(int balanceBefore, int win, float duration)
        {
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                int counted = Mathf.RoundToInt(win * (time / duration));
                ShowWin(counted);
                ShowBalance(balanceBefore + counted);
                yield return null;
            }

            ShowWin(win);
            ShowBalance(balanceBefore + win);
        }
    }
}
