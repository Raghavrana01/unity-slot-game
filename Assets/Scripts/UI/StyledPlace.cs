using UnityEngine;

namespace SlotGame
{
    /// <summary>Where a part of the screen goes in each art style, because the two machines have different shapes.</summary>
    public sealed class StyledPlace : MonoBehaviour
    {
        [SerializeField] private Vector2 _casinoPosition;
        [SerializeField] private Vector2 _originalPosition;
        [SerializeField] private Vector2 _originalScale = Vector2.one;

        public void Show(ArtStyle style)
        {
            bool isOriginal = style == ArtStyle.Original;
            Vector2 scale = isOriginal ? _originalScale : Vector2.one;
            ((RectTransform)transform).anchoredPosition = isOriginal ? _originalPosition : _casinoPosition;
            transform.localScale = new Vector3(scale.x, scale.y, 1f);
        }
    }
}
