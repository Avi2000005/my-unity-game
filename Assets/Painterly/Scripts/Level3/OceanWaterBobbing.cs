using UnityEngine;

namespace Echoes.Painterly.Level3
{
    /// <summary>
    /// OceanWaterBobbing - Adds gentle ocean wave bobbing and pitching to floating objects (ships, boats, rafts).
    /// </summary>
    [AddComponentMenu("Echoes/Level 3/Ocean Water Bobbing")]
    public class OceanWaterBobbing : MonoBehaviour
    {
        [Header("Bobbing Settings")]
        [SerializeField] private float bobHeight = 0.25f;
        [SerializeField] private float bobSpeed = 1.2f;
        [SerializeField] private float tiltAngle = 3.5f;
        [SerializeField] private float tiltSpeed = 0.9f;

        private Vector3 _initialPosition;
        private Quaternion _initialRotation;
        private float _offset;

        private void Start()
        {
            _initialPosition = transform.position;
            _initialRotation = transform.rotation;
            _offset = (transform.position.x * 0.35f + transform.position.z * 0.25f);
        }

        private void Update()
        {
            float time = Time.time * bobSpeed + _offset;
            float newY = _initialPosition.y + Mathf.Sin(time) * bobHeight;
            transform.position = new Vector3(_initialPosition.x, newY, _initialPosition.z);

            float pitch = Mathf.Sin(Time.time * tiltSpeed + _offset) * tiltAngle;
            float roll = Mathf.Cos(Time.time * (tiltSpeed * 0.8f) + _offset) * (tiltAngle * 0.6f);
            transform.rotation = _initialRotation * Quaternion.Euler(pitch, 0f, roll);
        }
    }
}
