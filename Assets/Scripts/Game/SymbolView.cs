using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>Shows one symbol. Its Animator holds the pulse played on a win.</summary>
    [RequireComponent(typeof(Image), typeof(Animator))]
    public sealed class SymbolView : MonoBehaviour
    {
        private static readonly int WinningParameter = Animator.StringToHash("Winning");

        [SerializeField] private Image _image;
        [SerializeField] private Animator _animator;

        public void Show(Sprite sprite)
        {
            _image.sprite = sprite;
        }

        public void SetWinning(bool isWinning)
        {
            _animator.SetBool(WinningParameter, isWinning);
        }

        public void SetVerticalPosition(float y)
        {
            _image.rectTransform.anchoredPosition = new Vector2(0f, y);
        }
    }
}
