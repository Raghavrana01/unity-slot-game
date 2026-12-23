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
        [Tooltip("Shown in place of the streak when there is none.")]
        [SerializeField] private TMP_Text _wheelText;
        [SerializeField] private Button _lowerBetButton;
        [SerializeField] private Button _raiseBetButton;
        [SerializeField] private Button _allInButton;
        [SerializeField] private Button _spinButton;
        [SerializeField] private Button _newGameButton;
        [SerializeField] private Button _settingsButton;
        [SerializeField] private Button _recordsButton;
        [SerializeField] private Button _soundButton;
        [SerializeField] private Slider _volumeSlider;
        [SerializeField] private Sprite _soundOnSprite;
        [SerializeField] private Sprite _soundOffSprite;

        [SerializeField] private Color _gainColor = Color.green;
        [SerializeField] private Color _lossColor = Color.white;

        public event Action LowerBetClicked;
        public event Action RaiseBetClicked;
        public event Action AllInClicked;
        public event Action SpinClicked;
        public event Action NewGameClicked;
        public event Action SettingsClicked;
        public event Action RecordsClicked;
        public event Action SoundClicked;
        public event Action<float> VolumeChanged;

        private void Awake()
        {
            _lowerBetButton.onClick.AddListener(() => LowerBetClicked?.Invoke());
            _raiseBetButton.onClick.AddListener(() => RaiseBetClicked?.Invoke());
            _allInButton.onClick.AddListener(() => AllInClicked?.Invoke());
            _spinButton.onClick.AddListener(() => SpinClicked?.Invoke());
            _newGameButton.onClick.AddListener(() => NewGameClicked?.Invoke());
            _settingsButton.onClick.AddListener(() => SettingsClicked?.Invoke());
            _recordsButton.onClick.AddListener(() => RecordsClicked?.Invoke());
            _soundButton.onClick.AddListener(() => SoundClicked?.Invoke());
            _volumeSlider.onValueChanged.AddListener(volume => VolumeChanged?.Invoke(volume));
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
            _netText.text = net.ToString("+#,0;-#,0;0");
            _netText.color = net > 0 ? _gainColor : _lossColor;
        }

        public void ClearNet()
        {
            _netText.text = "0";
            _netText.color = _lossColor;
        }

        public void ShowStreak(int streak)
        {
            bool isStreak = streak >= 2;
            _streakText.text = isStreak ? $"<size=48%><color=#D8A8DC>STREAK</color></size>\n{streak} IN A ROW" : "";
            _wheelText.gameObject.SetActive(!isStreak);
        }

        public void ShowSpinsToWheel(int spins)
        {
            string left = spins == 1 ? "1 SPIN" : $"{spins} SPINS";
            _wheelText.text = $"<size=60%><color=#D8A8DC>LUCKY WHEEL IN</color></size>\n{left}";
        }

        public void ShowSound(bool isOn, float volume)
        {
            _soundButton.image.sprite = isOn ? _soundOnSprite : _soundOffSprite;
            _volumeSlider.SetValueWithoutNotify(isOn ? volume : 0f);
        }

        /// <summary>Updates the bet and turns off any button that would do nothing.</summary>
        public void ShowControls(SlotMachine machine, bool isPlaying)
        {
            ShowBet(machine.Bet);
            _lowerBetButton.interactable = !isPlaying && machine.CanLowerBet;
            _raiseBetButton.interactable = !isPlaying && machine.CanRaiseBet;
            _allInButton.interactable = !isPlaying && machine.CanGoAllIn;
            _spinButton.interactable = !isPlaying;
            _newGameButton.interactable = !isPlaying;
            _settingsButton.interactable = !isPlaying;
            _recordsButton.interactable = !isPlaying;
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
