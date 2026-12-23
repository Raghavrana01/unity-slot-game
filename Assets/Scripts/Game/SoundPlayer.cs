using UnityEngine;

namespace SlotGame
{
    /// <summary>Plays the game's sounds and keeps the player's volume, also between visits.</summary>
    public sealed class SoundPlayer : MonoBehaviour
    {
        private const string VolumeKey = "Volume";
        private const float DefaultVolume = 0.7f;
        // Sounds heard on every spin change pitch a little each time, so they do not wear on the ear.
        private const float PitchChange = 0.05f;
        private const float ReelFadeSeconds = 0.2f;

        [SerializeField] private AudioSource _effects;
        [SerializeField] private AudioSource _repeated;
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
        [SerializeField] private AudioClip _cardSlide;
        [SerializeField] private AudioClip _cardFlip;

        private float _reelTarget;

        public bool IsOn { get; private set; } = true;

        /// <summary>From 0 to 1.</summary>
        public float Volume { get; private set; } = DefaultVolume;

        public void PlayButtonClick() => _effects.PlayOneShot(_buttonClick);
        public void PlayLeverPull() => PlayRepeated(_leverPull);
        public void PlayReelStop() => PlayRepeated(_reelStop);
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
        public void PlayCardSlide() => PlayRepeated(_cardSlide);
        public void PlayCardFlip() => _effects.PlayOneShot(_cardFlip);

        public void StartReelLoop()
        {
            _reelTarget = 1f;
            if (!_reelLoop.isPlaying)
            {
                _reelLoop.volume = 0f;
                _reelLoop.Play();
            }
        }

        public void StopReelLoop() => _reelTarget = 0f;

        public void Toggle()
        {
            IsOn = !IsOn;
            if (IsOn && Volume <= 0f)
            {
                Volume = DefaultVolume;
            }

            Apply();
        }

        /// <summary>Moving the slider also turns the sound on, or off at zero.</summary>
        public void SetVolume(float volume)
        {
            Volume = Mathf.Clamp01(volume);
            IsOn = Volume > 0f;
            Apply();
        }

        private void Awake()
        {
            SetVolume(PlayerPrefs.GetFloat(VolumeKey, DefaultVolume));
        }

        private void Update()
        {
            // The reels fade in and out instead of cutting off.
            _reelLoop.volume = Mathf.MoveTowards(_reelLoop.volume, _reelTarget, Time.deltaTime / ReelFadeSeconds);
            if (_reelLoop.isPlaying && _reelTarget <= 0f && _reelLoop.volume <= 0f)
            {
                _reelLoop.Stop();
            }
        }

        private void PlayRepeated(AudioClip clip)
        {
            _repeated.pitch = Random.Range(1f - PitchChange, 1f + PitchChange);
            _repeated.PlayOneShot(clip);
        }

        private void Apply()
        {
            // Squared, because the ear hears equal steps of the slider as equal steps of loudness that way.
            AudioListener.volume = IsOn ? Volume * Volume : 0f;
            PlayerPrefs.SetFloat(VolumeKey, IsOn ? Volume : 0f);
        }
    }
}
