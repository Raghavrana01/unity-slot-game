using System;
using System.Collections;
using SlotGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>Shows chips, bet, last win and messages, and reports clicks on the buttons.</summary>
    public sealed class HudView : MonoBehaviour
    {
        private const string NumberFormat = "N0";

        [SerializeField] private TMP_Text _balanceText;
        [SerializeField] private TMP_Text _betText;
        [SerializeField] private TMP_Text _winText;
        [SerializeField] private TMP_Text _netText;
        [SerializeField] private TMP_Text _streakText;
        [SerializeField] private TMP_Text _messageText;
        [SerializeField] private TMP_Text _soundText;
        [SerializeField] private Button _lowerBetButton;
        [SerializeField] private Button _raiseBetButton;
        [SerializeField] private Button _allInButton;
        [SerializeField] private Button _newGameButton;
        [SerializeField] private Button _soundButton;

        [SerializeField] private Color _gainColor = Color.green;
        [SerializeField] private Color _lossColor = Color.white;

        public event Action LowerBetClicked;
        public event Action RaiseBetClicked;
        public event Action AllInClicked;
        public event Action NewGameClicked;
        public event Action SoundClicked;

        private void Awake()
        {
            _lowerBetButton.onClick.AddListener(() => LowerBetClicked?.Invoke());
            _raiseBetButton.onClick.AddListener(() => RaiseBetClicked?.Invoke());
            _allInButton.onClick.AddListener(() => AllInClicked?.Invoke());
            _newGameButton.onClick.AddListener(() => NewGameClicked?.Invoke());
            _soundButton.onClick.AddListener(() => SoundClicked?.Invoke());
        }

        public void ShowMessage(string message)
        {
            _messageText.text = message;
        }

        public void ShowBalance(long balance)
        {
            _balanceText.text = balance.ToString(NumberFormat);
        }

        public void ShowWin(long win)
        {
            _winText.text = win.ToString(NumberFormat);
        }

        public void ShowBet(long bet)
        {
            _betText.text = bet.ToString(NumberFormat);
        }

        /// <summary>What the round really gained or lost, so a small win never hides a loss.</summary>
        public void ShowNet(long net)
        {
            _netText.text = net == 0 ? "NET 0" : $"NET {net:+#,0;-#,0}";
            _netText.color = net > 0 ? _gainColor : _lossColor;
        }

        public void ClearNet()
        {
            _netText.text = "";
        }

        public void ShowStreak(int streak)
        {
            _streakText.text = streak >= 2 ? $"{streak} WINS IN A ROW!" : "";
        }

        public void ShowSound(bool isOn)
        {
            _soundText.text = isOn ? "SOUND: ON" : "SOUND: OFF";
        }

        /// <summary>Updates the bet and turns off any button that would do nothing.</summary>
        public void ShowControls(SlotMachine machine, bool isPlaying)
        {
            ShowBet(machine.Bet);
            _lowerBetButton.interactable = !isPlaying && machine.CanLowerBet;
            _raiseBetButton.interactable = !isPlaying && machine.CanRaiseBet;
            _allInButton.interactable = !isPlaying && machine.CanGoAllIn;
            _newGameButton.interactable = !isPlaying;
        }

        /// <summary>Counts the win up while adding it to the balance on screen.</summary>
        public IEnumerator CountUpWin(long balanceBefore, long win, float duration)
        {
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                long counted = (long)(win * (double)(time / duration));
                ShowWin(counted);
                ShowBalance(balanceBefore + counted);
                yield return null;
            }

            ShowWin(win);
            ShowBalance(balanceBefore + win);
        }
    }
}
