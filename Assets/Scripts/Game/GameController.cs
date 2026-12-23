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
        [SerializeField] private DoubleOrNothingView _double;
        [SerializeField] private CasinoEffects _effects;
        [SerializeField] private SoundPlayer _sounds;

        [Header("Timing, in seconds")]
        [SerializeField, Min(0.1f)] private float _firstReelDuration = 0.55f;
        [Tooltip("How much longer each reel spins than the one before it.")]
        [SerializeField, Min(0f)] private float _delayBetweenReels = 0.3f;
        [Tooltip("Extra time on the last reel when the others already match.")]
        [SerializeField, Min(0f)] private float _suspenseDuration = 1.7f;
        [SerializeField, Min(0f)] private float _winCountDuration = 0.7f;
        [SerializeField, Min(0f)] private float _pauseBetweenFreeSpins = 0.6f;
        [SerializeField, Min(0.1f)] private float _coinFlipDuration = 0.9f;
        [Tooltip("Each double in a row makes the next coin flip this much longer.")]
        [SerializeField, Min(0f)] private float _coinFlipSuspense = 0.35f;

        [Header("Share of the spin spent slowing down")]
        [SerializeField, Range(0.1f, 0.85f)] private float _normalSlowDown = 0.35f;
        [SerializeField, Range(0.1f, 0.85f)] private float _suspenseSlowDown = 0.8f;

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
            _hud.AllInClicked += AskToGoAllIn;
            _hud.NewGameClicked += AskForNewGame;
            _hud.SoundClicked += ToggleSound;

            ShowNewGame();
        }

        private void OnDestroy()
        {
            _lever.Pulled -= TryPlay;
            _hud.LowerBetClicked -= LowerBet;
            _hud.RaiseBetClicked -= RaiseBet;
            _hud.AllInClicked -= AskToGoAllIn;
            _hud.NewGameClicked -= AskForNewGame;
            _hud.SoundClicked -= ToggleSound;
            _random?.Dispose();
        }

        private void Update()
        {
            // Holding Space keeps spinning, one round after another.
            if (Input.GetKey(KeyCode.Space) && !_isPlaying && !_popup.IsOpen && _machine.CanSpin)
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

            StartCoroutine(PlayRound(isAllIn: false));
        }

        /// <summary>One paid spin, any free spins it wins, and the chance to double the win.</summary>
        private IEnumerator PlayRound(bool isAllIn)
        {
            SetPlaying(true);
            _hud.ClearNet();
            long balanceAtStart = _machine.Balance;
            if (isAllIn)
            {
                _sounds.PlayAllIn();
                _effects.AllIn();
                yield return new WaitForSeconds(1f);
            }

            yield return PlaySpin(isAllIn);
            while (_machine.HasFreeSpins)
            {
                yield return new WaitForSeconds(_pauseBetweenFreeSpins);
                yield return PlaySpin(isAllIn: false);
            }

            _hud.ShowNet(_machine.Balance - balanceAtStart);
            if (_machine.CanDouble)
            {
                yield return OfferToDouble(balanceAtStart);
            }

            SetPlaying(false);
            if (_machine.IsOutOfCredits)
            {
                AskToRefill();
            }
        }

        private IEnumerator PlaySpin(bool isAllIn)
        {
            SetReelsWinning(false);
            _hud.ShowWin(0);

            // The balance already includes the win here, but the player must not see it yet.
            SpinResult result = _machine.Spin(isAllIn);
            long balanceBeforeWin = _machine.Balance - result.Payout;
            _hud.ShowBalance(balanceBeforeWin);
            _hud.ShowBet(result.Bet);
            _hud.ShowMessage(result.WasFreeSpin
                ? $"FREE SPIN  X{_config.FreeSpinMultiplier}"
                : "GOOD LUCK!");

            _lever.PlayPull();
            _sounds.PlayLeverPull();
            yield return SpinReels(result.Stops);

            _hud.ShowStreak(result.Streak);
            if (result.IsWin)
            {
                yield return CelebrateWin(result, balanceBeforeWin);
            }
            else
            {
                yield return ShowLoss(result, balanceBeforeWin);
            }
        }

        private IEnumerator ShowLoss(SpinResult result, long balanceBeforeWin)
        {
            if (result.Surprise > 0)
            {
                _hud.ShowMessage("ON THE HOUSE!");
                _effects.Surprise($"+{result.Surprise:N0} CHIPS");
                yield return _hud.CountUpWin(balanceBeforeWin, result.Surprise, _winCountDuration);
            }
            else if (_machine.HasFreeSpins)
            {
                _hud.ShowMessage($"{_machine.FreeSpinsLeft} FREE SPINS LEFT");
            }
            else if (result.IsNearMiss)
            {
                _hud.ShowMessage("SO CLOSE!");
                _sounds.PlayNearMiss();
            }
            else
            {
                _hud.ShowMessage("TRY AGAIN");
            }
        }

        private IEnumerator OfferToDouble(long balanceAtStart)
        {
            // After free spins the last spin may have lost, so show what the whole round won.
            _hud.ShowWin(_machine.Pot);
            _hud.ShowMessage($"YOU WON {_machine.Pot:N0}");
            yield return new WaitForSeconds(0.5f);
            while (_machine.CanDouble)
            {
                int winsBefore = _machine.DoublesWon;
                yield return _double.Ask(_machine.Pot, winsBefore);
                _sounds.PlayButtonClick();
                if (!_double.IsAccepted)
                {
                    break;
                }

                // As with the reels, the coin only acts out a result that is already decided.
                bool isWin = _machine.DoubleOrNothing();
                _sounds.PlayCoinFlip();
                yield return _double.Flip(isWin, winsBefore, _coinFlipDuration + _coinFlipSuspense * winsBefore);

                _hud.ShowBalance(_machine.Balance);
                _hud.ShowWin(_machine.Pot);
                _hud.ShowNet(_machine.Balance - balanceAtStart);
                if (isWin)
                {
                    _effects.Doubled(_machine.DoublesWon);
                    _hud.ShowMessage("DOUBLED!");
                }
                else
                {
                    _sounds.PlayBust();
                    _effects.Bust();
                    _hud.ShowMessage("BUSTED!");
                }

                yield return new WaitForSeconds(1.2f);
            }

            _machine.KeepPot();
            _double.Close();
        }

        private IEnumerator SpinReels(IReadOnlyList<int> stops)
        {
            _sounds.StartReelLoop();

            // All reels start together and each stops a little after the one on its left.
            for (int i = 0; i < _reels.Length; i++)
            {
                float duration = _firstReelDuration + i * _delayBetweenReels;
                float slowDown = _normalSlowDown;
                int fullTurns = i == 0 ? 1 : 2;
                if (i == _reels.Length - 1 && AllButLastMatch(stops))
                {
                    duration += _suspenseDuration;
                    slowDown = _suspenseSlowDown;
                    fullTurns++;
                    StartCoroutine(BuildSuspense(_firstReelDuration + (i - 1) * _delayBetweenReels));
                }

                StartCoroutine(SpinReel(_reels[i], stops[i], fullTurns, duration, slowDown));
            }

            yield return new WaitUntil(() => _reelsSpinning == 0);
            _sounds.StopReelLoop();
        }

        private IEnumerator SpinReel(ReelView reel, int stop, int fullTurns, float duration, float slowDown)
        {
            _reelsSpinning++;
            yield return reel.Spin(stop, fullTurns, duration, slowDown);
            _sounds.PlayReelStop();
            _reelsSpinning--;
        }

        // Waits until the player can see that all reels but the last one match.
        private IEnumerator BuildSuspense(float delay)
        {
            yield return new WaitForSeconds(delay);
            _hud.ShowMessage("ONE MORE...");
            _sounds.PlaySuspense();
            _effects.Suspense(_suspenseDuration);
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

        private IEnumerator CelebrateWin(SpinResult result, long balanceBeforeWin)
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

            _effects.Celebrate((float)((double)result.Payout / result.Bet));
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

        private void AskToGoAllIn()
        {
            _sounds.PlayButtonClick();
            _popup.Ask($"Bet all {_machine.Balance:N0} chips on one spin?", isYes =>
            {
                _sounds.PlayButtonClick();
                if (isYes)
                {
                    StartCoroutine(PlayRound(isAllIn: true));
                }
            });
        }

        private void ToggleSound()
        {
            _sounds.Toggle();
            _hud.ShowSound(_sounds.IsOn);
            _sounds.PlayButtonClick();
        }

        private void AskForNewGame()
        {
            _sounds.PlayButtonClick();
            _popup.Ask($"Start again with {_machine.Rules.StartingBalance:N0} chips?", StartNewGameIfYes);
        }

        private void AskToRefill()
        {
            _popup.Ask(
                $"You are out of chips.\nPlay again with {_machine.Rules.StartingBalance:N0}?",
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
            _hud.ShowStreak(0);
            _hud.ClearNet();
            _hud.ShowMessage("PULL THE LEVER");
        }
    }
}
