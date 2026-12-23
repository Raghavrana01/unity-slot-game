using UnityEngine;

namespace SlotGame
{
    /// <summary>Plays the game's sounds. One source loops the reel noise, the other plays the rest.</summary>
    public sealed class SoundPlayer : MonoBehaviour
    {
        [SerializeField] private AudioSource _effects;
        [SerializeField] private AudioSource _reelLoop;

        [Header("Clips")]
        [SerializeField] private AudioClip _buttonClick;
        [SerializeField] private AudioClip _leverPull;
        [SerializeField] private AudioClip _reelStop;
        [SerializeField] private AudioClip _win;
        [SerializeField] private AudioClip _freeSpins;
        [SerializeField] private AudioClip _jackpot;

        public void PlayButtonClick() => _effects.PlayOneShot(_buttonClick);
        public void PlayLeverPull() => _effects.PlayOneShot(_leverPull);
        public void PlayReelStop() => _effects.PlayOneShot(_reelStop);
        public void PlayWin() => _effects.PlayOneShot(_win);
        public void PlayFreeSpins() => _effects.PlayOneShot(_freeSpins);
        public void PlayJackpot() => _effects.PlayOneShot(_jackpot);

        public void StartReelLoop() => _reelLoop.Play();
        public void StopReelLoop() => _reelLoop.Stop();
    }
}
