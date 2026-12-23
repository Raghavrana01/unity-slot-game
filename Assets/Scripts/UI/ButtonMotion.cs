using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>Makes a button lift under the mouse and sink when pressed.</summary>
    [RequireComponent(typeof(Selectable))]
    public sealed class ButtonMotion : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        private const float Speed = 1.6f;

        [SerializeField] private Selectable _selectable;
        [SerializeField] private float _hoverScale = 1.05f;
        [SerializeField] private float _pressedScale = 0.95f;

        private bool _isHovered;
        private bool _isPressed;

        public void OnPointerEnter(PointerEventData eventData) => _isHovered = true;
        public void OnPointerExit(PointerEventData eventData) => _isHovered = false;
        public void OnPointerDown(PointerEventData eventData) => _isPressed = true;
        public void OnPointerUp(PointerEventData eventData) => _isPressed = false;

        private void OnDisable()
        {
            _isHovered = false;
            _isPressed = false;
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            float target = !_selectable.interactable ? 1f : _isPressed ? _pressedScale : _isHovered ? _hoverScale : 1f;
            float scale = Mathf.MoveTowards(transform.localScale.x, target, Time.unscaledDeltaTime * Speed);
            transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
