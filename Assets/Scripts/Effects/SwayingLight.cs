using UnityEngine;

namespace SlotGame
{
    /// <summary>A spotlight beam that swings slowly from side to side.</summary>
    public sealed class SwayingLight : MonoBehaviour
    {
        [SerializeField] private float _centreAngle;
        [SerializeField] private float _swingAngle = 14f;
        [SerializeField] private float _speed = 0.5f;

        private void Update()
        {
            float angle = _centreAngle + _swingAngle * Mathf.Sin(Time.time * _speed + _centreAngle);
            transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
