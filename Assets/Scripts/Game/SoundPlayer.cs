using UnityEngine;

namespace SlotGame
{
    /// <summary>Plays the game's sounds and turns them on or off.</summary>
    public sealed class SoundPlayer : MonoBehaviour
    {
        [SerializeField] private AudioSource _effects;
        [SerializeField] private AudioSource _reelLoop;

        [Header("Reels")]
        [SerializeField] private AudioClip _buttonClick;
        [SerializeField] private AudioClip _leverPull;
        [SerializeField] private AudioClip _reelStop;
        [SerializeField] private AudioClip _suspense;
        [SerializeField] private AudioClip _nearMiss;

        [Header("Wins")]
        [SerializeField] private AudioClip _win;
        [SerializeField] private AudioClip _freeSpins;
        [SerializeField] private AudioClip _jackpot;
        [SerializeField] private AudioClip _coins;
        [SerializeField] private AudioClip _cheer;

        [Header("Risk")]
        [SerializeField] private AudioClip _allIn;
        [SerializeField] private AudioClip _coinFlip;
        [SerializeField] private AudioClip _bust;

        public bool IsOn { get; private set; } = true;

        public void PlayButtonClick() => _effects.PlayOneShot(_buttonClick);
        public void PlayLeverPull() => _effects.PlayOneShot(_leverPull);
        public void PlayReelStop() => _effects.PlayOneShot(_reelStop);
        public void PlaySuspense() => _effects.PlayOneShot(_suspense);
        public void PlayNearMiss() => _effects.PlayOneShot(_nearMiss);
        public void PlayWin() => _effects.PlayOneShot(_win);
        public void PlayFreeSpins() => _effects.PlayOneShot(_freeSpins);
        public void PlayJackpot() => _effects.PlayOneShot(_jackpot);
        public void PlayCoins() => _effects.PlayOneShot(_coins);
        public void PlayCheer() => _effects.PlayOneShot(_cheer);
        public void PlayAllIn() => _effects.PlayOneShot(_allIn);
        public void PlayCoinFlip() => _effects.PlayOneShot(_coinFlip);
        public void PlayBust() => _effects.PlayOneShot(_bust);

        public void StartReelLoop() => _reelLoop.Play();
        public void StopReelLoop() => _reelLoop.Stop();

        public void Toggle()
        {
            IsOn = !IsOn;
            AudioListener.volume = IsOn ? 1f : 0f;
        }
    }
}
