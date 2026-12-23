using UnityEngine;

namespace SlotGame
{
    /// <summary>Moves the casino behind the machine a little, slowly by itself and with the mouse, for depth.</summary>
    public sealed class BackgroundDrift : MonoBehaviour
    {
        [SerializeField] private float _idleDistance = 10f;
        [SerializeField] private float _idleSpeed = 0.22f;
        [SerializeField] private float _mouseDistance = 22f;
        [SerializeField] private float _followSpeed = 3f;

        private RectTransform _rect;
        private Vector2 _offset;

        private void Awake()
        {
            _rect = (RectTransform)transform;
        }

        private void Update()
        {
            var mouse = new Vector2(
                Mathf.Clamp(Input.mousePosition.x / Screen.width * 2f - 1f, -1f, 1f),
                Mathf.Clamp(Input.mousePosition.y / Screen.height * 2f - 1f, -1f, 1f));
            _offset = Vector2.Lerp(_offset, -mouse * _mouseDistance, Time.deltaTime * _followSpeed);

            float time = Time.time * _idleSpeed;
            _rect.anchoredPosition = _offset + new Vector2(Mathf.Sin(time), Mathf.Sin(time * 1.3f)) * _idleDistance;
        }
    }
}
