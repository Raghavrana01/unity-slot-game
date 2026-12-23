using System.Collections;
using System.Collections.Generic;
using SlotGame.Core;
using UnityEngine;

namespace SlotGame
{
    /// <summary>
    /// Connects the rules to the screen. It asks <see cref="SlotMachine"/> for an outcome and then
    /// tells the views to act it out. It makes no decisions about who wins.
    /// </summary>
    public sealed class GameController : MonoBehaviour
    {
        [SerializeField] private SlotMachineConfig _config;

        [Header("Views")]
        [SerializeField] private ReelView[] _reels;
        [SerializeField] private LeverView _lever;
        [SerializeField] private HudView _hud;
        [SerializeField] private PaytableView _paytable;
        [SerializeField] private ConfirmPopup _popup;
        [SerializeField] private SoundPlayer _sounds;

        [Header("Timing, in seconds")]
        [SerializeField, Min(0.1f)] private float _firstReelDuration = 1.3f;
        [Tooltip("How much longer each reel spins than the one before it.")]
        [SerializeField, Min(0f)] private float _delayBetweenReels = 0.6f;
        [Tooltip("Extra time on the last reel when the others already match.")]
        [SerializeField, Min(0f)] private float _suspenseDuration = 1.2f;
        [SerializeField, Min(0f)] private float _winCountDuration = 0.9f;
        [SerializeField, Min(0f)] private float _pauseBetweenFreeSpins = 0.8f;

        private CryptoRandomSource _random;
        private SlotMachine _machine;
        private int _highestPayout;
        private bool _isPlaying;
        private int _reelsSpinning;

        private void Start()
        {
            _random = new CryptoRandomSource();
            _machine = new SlotMachine(_config.CreateRules(_reels.Length), _random);

            foreach (SymbolRule symbol in _machine.Rules.Symbols)
            {
                _highestPayout = Mathf.Max(_highestPayout, symbol.PayoutMultiplier);
            }

            foreach (ReelView reel in _reels)
            {
                reel.Initialise(_config.ReelStrip, _random.Next(_config.ReelStrip.Count));
            }

            _paytable.Initialise(_config.Symbols);

            _lever.Pulled += TryPlay;
            _hud.LowerBetClicked += LowerBet;
            _hud.RaiseBetClicked += RaiseBet;
            _hud.NewGameClicked += AskForNewGame;

            ShowNewGame();
        }

        private void OnDestroy()
        {
            _lever.Pulled -= TryPlay;
            _hud.LowerBetClicked -= LowerBet;
            _hud.RaiseBetClicked -= RaiseBet;
            _hud.NewGameClicked -= AskForNewGame;
            _random?.Dispose();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Space))
            {
                TryPlay();
            }
        }

        private void TryPlay()
        {
            if (_isPlaying || _popup.IsOpen)
            {
                return;
            }

            if (!_machine.CanSpin)
            {
                AskToRefill();
                return;
            }

            StartCoroutine(PlayRound());
        }

        /// <summary>One paid spin, followed by any free spins it wins.</summary>
        private IEnumerator PlayRound()
        {
            SetPlaying(true);
            yield return PlaySpin();

            while (_machine.HasFreeSpins)
            {
                yield return new WaitForSeconds(_pauseBetweenFreeSpins);
                yield return PlaySpin();
            }

            SetPlaying(false);
            if (_machine.IsOutOfCredits)
            {
                AskToRefill();
            }
        }

        private IEnumerator PlaySpin()
        {
            SetReelsWinning(false);
            _hud.ShowWin(0);

            // The balance already includes the win here, but the player must not see it yet.
            SpinResult result = _machine.Spin();
            int balanceBeforeWin = _machine.Balance - result.Payout;
            _hud.ShowBalance(balanceBeforeWin);
            _hud.ShowMessage(result.WasFreeSpin
                ? $"FREE SPIN  X{_config.FreeSpinMultiplier}"
                : "GOOD LUCK!");

            _lever.PlayPull();
            _sounds.PlayLeverPull();
            yield return SpinReels(result.Stops);

            if (result.IsWin)
            {
                yield return CelebrateWin(result, balanceBeforeWin);
            }
            else
            {
                _hud.ShowMessage(_machine.HasFreeSpins
                    ? $"{_machine.FreeSpinsLeft} FREE SPINS LEFT"
                    : "TRY AGAIN");
            }
        }

        private IEnumerator SpinReels(IReadOnlyList<int> stops)
        {
            _sounds.StartReelLoop();

            // All reels start together and each stops a little after the one on its left.
            for (int i = 0; i < _reels.Length; i++)
            {
                float duration = _firstReelDuration + i * _delayBetweenReels;
                int fullTurns = 1 + i;
                if (i == _reels.Length - 1 && AllButLastMatch(stops))
                {
                    duration += _suspenseDuration;
                    fullTurns++;
                }

                StartCoroutine(SpinReel(_reels[i], stops[i], fullTurns, duration));
            }

            yield return new WaitUntil(() => _reelsSpinning == 0);
            _sounds.StopReelLoop();
        }

        private IEnumerator SpinReel(ReelView reel, int stop, int fullTurns, float duration)
        {
            _reelsSpinning++;
            yield return reel.Spin(stop, fullTurns, duration);
            _sounds.PlayReelStop();
            _reelsSpinning--;
        }

        private bool AllButLastMatch(IReadOnlyList<int> stops)
        {
            IReadOnlyList<int> strip = _machine.Rules.ReelStrip;
            for (int i = 1; i < stops.Count - 1; i++)
            {
                if (strip[stops[i]] != strip[stops[0]])
                {
                    return false;
                }
            }

            return true;
        }

        private IEnumerator CelebrateWin(SpinResult result, int balanceBeforeWin)
        {
            SetReelsWinning(true);

            if (_machine.Rules.Symbols[result.WinningSymbol].PayoutMultiplier == _highestPayout)
            {
                _hud.ShowMessage("JACKPOT!");
                _sounds.PlayJackpot();
            }
            else if (result.FreeSpinsAwarded > 0)
            {
                _hud.ShowMessage($"{result.FreeSpinsAwarded} FREE SPINS!");
                _sounds.PlayFreeSpins();
            }
            else
            {
                _hud.ShowMessage("YOU WIN!");
                _sounds.PlayWin();
            }

            yield return _hud.CountUpWin(balanceBeforeWin, result.Payout, _winCountDuration);
        }

        private void SetReelsWinning(bool isWinning)
        {
            foreach (ReelView reel in _reels)
            {
                reel.SetWinning(isWinning);
            }
        }

        private void SetPlaying(bool isPlaying)
        {
            _isPlaying = isPlaying;
            _lever.SetInteractable(!isPlaying);
            _hud.ShowControls(_machine, isPlaying);
        }

        private void LowerBet()
        {
            if (_machine.TryLowerBet())
            {
                ShowNewBet();
            }
        }

        private void RaiseBet()
        {
            if (_machine.TryRaiseBet())
            {
                ShowNewBet();
            }
        }

        private void ShowNewBet()
        {
            _sounds.PlayButtonClick();
            _hud.ShowControls(_machine, _isPlaying);
        }

        private void AskForNewGame()
        {
            _sounds.PlayButtonClick();
            _popup.Ask($"Start again with {_machine.Rules.StartingBalance:N0} credits?", StartNewGameIfYes);
        }

        private void AskToRefill()
        {
            _popup.Ask(
                $"You are out of credits.\nPlay again with {_machine.Rules.StartingBalance:N0}?",
                StartNewGameIfYes);
        }

        private void StartNewGameIfYes(bool isYes)
        {
            _sounds.PlayButtonClick();
            if (isYes)
            {
                _machine.Reset();
                ShowNewGame();
            }
        }

        private void ShowNewGame()
        {
            SetReelsWinning(false);
            SetPlaying(false);
            _hud.ShowBalance(_machine.Balance);
            _hud.ShowWin(0);
            _hud.ShowMessage("PULL THE LEVER");
        }
    }
}
