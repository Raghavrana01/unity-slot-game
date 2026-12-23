using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>Shows one symbol. Its Animator holds the pulse and glow played on a win.</summary>
    [RequireComponent(typeof(Animator))]
    public sealed class SymbolView : MonoBehaviour
    {
        private static readonly int WinningParameter = Animator.StringToHash("Winning");

        [SerializeField] private Image _picture;
        [SerializeField] private Animator _animator;

        public void Show(Sprite sprite)
        {
            _picture.sprite = sprite;
        }

        public void SetWinning(bool isWinning)
        {
            _animator.SetBool(WinningParameter, isWinning);
        }

        /// <param name="y">Height above the pay line.</param>
        /// <param name="flatness">1 when facing the player, less as the reel turns it away.</param>
        public void Place(float y, float flatness)
        {
            var rect = (RectTransform)transform;
            rect.anchoredPosition = new Vector2(0f, y);
            rect.localScale = new Vector3(1f, flatness, 1f);
        }
    }
}
