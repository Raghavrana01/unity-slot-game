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
        [SerializeField] private LeverView[] _levers;
        [SerializeField] private HudView _hud;
        [SerializeField] private PaytableView _paytable;
        [SerializeField] private ConfirmPopup _popup;
        [SerializeField] private SettingsView _settings;
        [SerializeField] private RecordsView _recordsView;
        [SerializeField] private OddsTestView _oddsTest;
        [SerializeField] private ArtSwitcher _art;
        [SerializeField] private DoubleOrNothingView _double;
        [SerializeField] private AceChallengeView _ace;
        [SerializeField] private WheelView _wheel;
        [SerializeField] private CasinoEffects _effects;
        [SerializeField] private SoundPlayer _sounds;

        [Header("Timing, in seconds")]
        [SerializeField, Min(0.1f)] private float _firstReelDuration = 0.7f;
        [Tooltip("How much longer each reel spins than the one before it.")]
        [SerializeField, Min(0f)] private float _delayBetweenReels = 0.38f;
        [Tooltip("Extra time on the last reel when the others already match.")]
        [SerializeField, Min(0f)] private float _suspenseDuration = 1.7f;
        [SerializeField, Min(0f)] private float _winCountDuration = 0.7f;
        [SerializeField, Min(0f)] private float _pauseBetweenFreeSpins = 0.6f;
        [SerializeField, Min(0.1f)] private float _coinFlipDuration = 0.9f;
        [Tooltip("Each double in a row makes the next coin flip this much longer.")]
        [SerializeField, Min(0f)] private float _coinFlipSuspense = 0.35f;

        [Header("Follow the Ace")]
        [SerializeField, Min(0.1f)] private float _aceLookSeconds = 1.3f;
        [Tooltip("How long one swap takes in each round.")]
        [SerializeField] private float[] _aceSwapSeconds = { 0.46f, 0.34f, 0.26f };

        [Header("Share of the spin spent slowing down")]
        [SerializeField, Range(0.1f, 0.85f)] private float _normalSlowDown = 0.35f;
        [SerializeField, Range(0.1f, 0.85f)] private float _suspenseSlowDown = 0.8f;

        private CryptoRandomSource _random;
        private SlotMachine _machine;
        private PlayerRecords _records;
        private int _highestPayout;
        private bool _isPlaying;
        private int _reelsSpinning;

        private bool IsAsking => _popup.IsOpen || _settings.IsOpen || _recordsView.IsOpen;

        private void Start()
        {
            _random = new CryptoRandomSource();
            _machine = new SlotMachine(_config.CreateRules(_reels.Length), _random);
            _records = SavedRecords.Load();

            foreach (SymbolRule symbol in _machine.Rules.Symbols)
            {
                _highestPayout = Mathf.Max(_highestPayout, symbol.PayoutMultiplier);
            }

            foreach (ReelView reel in _reels)
            {
                reel.Initialise(_config.ReelStrip, _random.Next(_config.ReelStrip.Count));
            }

            _paytable.Initialise(_config.Symbols);
            _oddsTest.Initialise(_machine.Rules, _random);
            _wheel.Initialise(_machine.Rules.Wheel.SpinsPerTurn, _machine.Rules.Wheel.Slices);
            ShowArt();

            foreach (LeverView lever in _levers)
            {
                lever.Pulled += TryPlay;
            }

            _hud.LowerBetClicked += LowerBet;
            _hud.RaiseBetClicked += RaiseBet;
            _hud.SpinClicked += TryPlay;
            _hud.AllInClicked += AskToGoAllIn;
            _hud.NewGameClicked += AskForNewGame;
            _hud.SettingsClicked += OpenSettings;
            _hud.RecordsClicked += OpenRecords;
            _recordsView.Closed += _sounds.PlayButtonClick;
            _oddsTest.Started += _sounds.PlayButtonClick;
            _wheel.PegPassed += _sounds.PlayWheelTick;
            _settings.ArtChosen += ChooseArt;
            _settings.Closed += _sounds.PlayButtonClick;
            _hud.SoundClicked += ToggleSound;
            _hud.VolumeChanged += ChangeVolume;

            _hud.ShowSound(_sounds.IsOn, _sounds.Volume);
            ShowNewGame();
        }

        private void OnDestroy()
        {
            foreach (LeverView lever in _levers)
            {
                lever.Pulled -= TryPlay;
            }

            _hud.LowerBetClicked -= LowerBet;
            _hud.RaiseBetClicked -= RaiseBet;
            _hud.SpinClicked -= TryPlay;
            _hud.AllInClicked -= AskToGoAllIn;
            _hud.NewGameClicked -= AskForNewGame;
            _hud.SettingsClicked -= OpenSettings;
            _hud.RecordsClicked -= OpenRecords;
            _recordsView.Closed -= _sounds.PlayButtonClick;
            _oddsTest.Started -= _sounds.PlayButtonClick;
            _wheel.PegPassed -= _sounds.PlayWheelTick;
            _settings.ArtChosen -= ChooseArt;
            _settings.Closed -= _sounds.PlayButtonClick;
            _hud.SoundClicked -= ToggleSound;
            _hud.VolumeChanged -= ChangeVolume;
            _random?.Dispose();
        }

        private void Update()
        {
            // Holding Space keeps spinning, one round after another.
            if (Input.GetKey(KeyCode.Space) && !_isPlaying && !IsAsking && _machine.CanSpin)
            {
                TryPlay();
            }
        }

        private void TryPlay()
        {
            if (_isPlaying || IsAsking)
            {
                return;
            }

            StartCoroutine(_machine.CanSpin ? PlayRound(isAllIn: false) : PlayForNewChips());
        }

        /// <summary>One paid spin, any free spins it wins, the chance to double the win, and the wheel if it is due.</summary>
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

            SavedRecords.Save(_records);
            if (_machine.IsWheelReady)
            {
                yield return TurnWheel(balanceAtStart);
            }

            if (_machine.IsOutOfCredits)
            {
                yield return new WaitForSeconds(1f);
                yield return PlayForNewChips();
            }

            SetPlaying(false);
        }

        private IEnumerator TurnWheel(long balanceAtStart)
        {
            yield return new WaitForSeconds(0.8f);
            SetReelsWinning(false);
            long balanceBefore = _machine.Balance;
            WheelResult result = _machine.SpinWheel();
            yield return _wheel.WaitForStart();
            _sounds.PlayButtonClick();
            yield return _wheel.Turn(result.Slice);

            int multiple = _machine.Rules.Wheel.Slices[result.Slice];
            _wheel.ShowPrize(multiple, result.Prize);
            _effects.WheelPrize(multiple);
            yield return _hud.CountUpWin(balanceBefore, result.Prize, _winCountDuration);
            yield return new WaitForSeconds(1.8f);

            _wheel.Close();
            _hud.ShowNet(_machine.Balance - balanceAtStart);
            ShowWheelProgress();
            _hud.ShowMessage($"THE WHEEL PAID {result.Prize:N0}");
        }

        /// <summary>Out of chips: the player wins a new stack by following the ace for three rounds.</summary>
        private IEnumerator PlayForNewChips()
        {
            SetPlaying(true);
            SetReelsWinning(false);
            _ace.Open();
            var shuffle = new AceShuffle(_random);
            bool isRight = true;
            while (!shuffle.IsWon)
            {
                yield return PlayAceRound(shuffle, isRight);
                isRight = shuffle.Guess(_ace.PickedPlace);
                yield return _ace.Reveal();
                _ace.ShowRoundsWon(shuffle.RoundsWon);
                if (isRight)
                {
                    _sounds.PlayWin();
                    _ace.ShowMessage("YOU FOUND IT!", $"{shuffle.RoundsWon} of {AceShuffle.RoundCount}");
                }
                else
                {
                    _sounds.PlayNearMiss();
                    _ace.ShowMessage("NOT THAT ONE", "Same round, one more try");
                }

                yield return new WaitForSeconds(1.5f);
            }

            _ace.Close();
            _machine.Reset();
            ShowNewGame();
            _effects.Comeback();
            _hud.ShowMessage($"{_machine.Balance:N0} NEW CHIPS");
        }

        private IEnumerator PlayAceRound(AceShuffle shuffle, bool isNewRound)
        {
            int round = shuffle.RoundsWon;
            shuffle.Deal();
            int acePlace = shuffle.AcePlace;
            IReadOnlyList<CardSwap> swaps = shuffle.Shuffle();

            _ace.ShowRoundsWon(round);
            _ace.ShowMessage(
                "FOLLOW THE ACE",
                round == 0 && isNewRound
                    ? $"Out of chips! Find the ace {AceShuffle.RoundCount} times to win {_machine.Rules.StartingBalance:N0} back"
                    : "Watch the ace...");
            yield return _ace.Deal(acePlace, round == 0 && isNewRound ? _aceLookSeconds * 2f : _aceLookSeconds);
            _sounds.PlayCardFlip();
            _ace.ShowMessage("FOLLOW THE ACE", "Keep your eyes on it...");
            foreach (CardSwap swap in swaps)
            {
                _sounds.PlayCardSlide();
                yield return _ace.Swap(swap, _aceSwapSeconds[Mathf.Min(round, _aceSwapSeconds.Length - 1)]);
            }

            _ace.ShowMessage("WHERE IS THE ACE?", "Click a card, or press 1, 2 or 3");
            yield return _ace.WaitForPick();
            _sounds.PlayCardFlip();
        }

        private IEnumerator PlaySpin(bool isAllIn)
        {
            SetReelsWinning(false);
            _hud.ShowWin(0);

            // The balance already includes the win here, but the player must not see it yet.
            SpinResult result = _machine.Spin(isAllIn);
            _records.AddSpin(result);
            ShowWheelProgress();
            long balanceBeforeWin = _machine.Balance - result.Payout;
            _hud.ShowBalance(balanceBeforeWin);
            _hud.ShowBet(result.Bet);
            _hud.ShowMessage(result.WasFreeSpin
                ? $"FREE SPIN  X{_config.FreeSpinMultiplier}"
                : "GOOD LUCK!");

            foreach (LeverView lever in _levers)
            {
                lever.PlayPull();
            }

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

            if (_records.AddRound(_machine.Pot))
            {
                _hud.ShowMessage("NEW BIGGEST WIN!");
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

                StartCoroutine(SpinReel(i, stops[i], fullTurns, duration, slowDown));
            }

            yield return new WaitUntil(() => _reelsSpinning == 0);
            _sounds.StopReelLoop();
        }

        private IEnumerator SpinReel(int reel, int stop, int fullTurns, float duration, float slowDown)
        {
            _reelsSpinning++;
            yield return _reels[reel].Spin(stop, fullTurns, duration, slowDown);
            _sounds.PlayReelStop(reel);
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

        private void ShowWheelProgress()
        {
            if (_machine.Rules.Wheel.SpinsPerTurn > 0)
            {
                _hud.ShowSpinsToWheel(_machine.SpinsToWheel);
            }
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
            foreach (LeverView lever in _levers)
            {
                lever.SetInteractable(!isPlaying);
            }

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

        private void OpenSettings()
        {
            _sounds.PlayButtonClick();
            _settings.Open(_art.Style);
        }

        private void OpenRecords()
        {
            _sounds.PlayButtonClick();
            _recordsView.Open(_records);
        }

        private void ChooseArt(ArtStyle style)
        {
            _sounds.PlayButtonClick();
            _art.Choose(style);
            ShowArt();
        }

        private void ShowArt()
        {
            _art.Show();
            _paytable.ShowArt(_art.Style);
            foreach (ReelView reel in _reels)
            {
                reel.ShowArt(_art.Style);
            }
        }

        private void ToggleSound()
        {
            _sounds.Toggle();
            _hud.ShowSound(_sounds.IsOn, _sounds.Volume);
            _sounds.PlayButtonClick();
        }

        private void ChangeVolume(float volume)
        {
            _sounds.SetVolume(volume);
            _hud.ShowSound(_sounds.IsOn, _sounds.Volume);
        }

        private void AskForNewGame()
        {
            _sounds.PlayButtonClick();
            _popup.Ask($"Start again with {_machine.Rules.StartingBalance:N0} chips?", StartNewGameIfYes);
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
            ShowWheelProgress();
            _hud.ClearNet();
            _hud.ShowMessage("PULL THE LEVER OR HOLD SPACE");
        }
    }
}
