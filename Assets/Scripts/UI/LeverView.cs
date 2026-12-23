using System;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>The lever on the side of the machine. Clicking it asks for a spin.</summary>
    public sealed class LeverView : MonoBehaviour
    {
        private static readonly int PullTrigger = Animator.StringToHash("Pull");

        [SerializeField] private Button _button;
        [SerializeField] private Animator _animator;

        public event Action Pulled;

        private void Awake()
        {
            _button.onClick.AddListener(() => Pulled?.Invoke());
        }

        public void SetInteractable(bool isInteractable)
        {
            _button.interactable = isInteractable;
        }

        public void PlayPull()
        {
            // Each art style has its own lever, and the hidden one has nothing to play.
            if (isActiveAndEnabled)
            {
                _animator.SetTrigger(PullTrigger);
            }
        }
    }
}
