using System;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>The settings screen, where the player picks the 3D art or the original art.</summary>
    public sealed class SettingsView : MonoBehaviour
    {
        [SerializeField] private Button _casinoButton;
        [SerializeField] private Button _originalButton;
        [SerializeField] private GameObject _casinoMark;
        [SerializeField] private GameObject _originalMark;
        [SerializeField] private Button _closeButton;

        public event Action<ArtStyle> ArtChosen;
        public event Action Closed;

        public bool IsOpen => gameObject.activeSelf;

        private void Awake()
        {
            _casinoButton.onClick.AddListener(() => Choose(ArtStyle.Casino3D));
            _originalButton.onClick.AddListener(() => Choose(ArtStyle.Original));
            _closeButton.onClick.AddListener(Close);
        }

        public void Open(ArtStyle current)
        {
            ShowChoice(current);
            gameObject.SetActive(true);
        }

        private void Choose(ArtStyle style)
        {
            ShowChoice(style);
            ArtChosen?.Invoke(style);
        }

        private void ShowChoice(ArtStyle style)
        {
            _casinoMark.SetActive(style == ArtStyle.Casino3D);
            _originalMark.SetActive(style == ArtStyle.Original);
        }

        private void Close()
        {
            gameObject.SetActive(false);
            Closed?.Invoke();
        }
    }
}
