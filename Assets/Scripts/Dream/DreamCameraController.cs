using UnityEngine;

namespace Workaholic.Dream
{
    public class DreamCameraController : MonoBehaviour
    {
        [Header("Target & Offsets")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 3.8f, -6.5f);
        [SerializeField] private float smoothSpeedX = 10f;
        [SerializeField] private float smoothSpeedY = 12f;
        [SerializeField] private float pitchAngle = 14f;

        [Header("Dynamic FOV")]
        [SerializeField] private float baseFov = 60f;
        [SerializeField] private float nitroFov = 74f;
        [SerializeField] private float fovLerpSpeed = 6f;

        [Header("Shake")]
        private float _shakeDuration;
        private float _shakeMagnitude = 0.3f;
        private Vector3 _shakeOffset;
        private Camera _cam;
        private DreamPlayerController _playerController;

        private void Start()
        {
            _cam = GetComponent<Camera>();
            if (target == null)
            {
                var player = FindFirstObjectByType<DreamPlayerController>();
                if (player != null)
                {
                    target = player.transform;
                    _playerController = player;
                }
            }
            else
            {
                _playerController = target.GetComponent<DreamPlayerController>();
            }
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            _playerController = target != null ? target.GetComponent<DreamPlayerController>() : null;
        }

        public void Shake(float duration = 0.3f, float magnitude = 0.35f)
        {
            _shakeDuration = duration;
            _shakeMagnitude = magnitude;
        }

        private void LateUpdate()
        {
            if (target == null) return;

            // Handle Camera Shake
            if (_shakeDuration > 0)
            {
                _shakeOffset = Random.insideUnitSphere * _shakeMagnitude;
                _shakeDuration -= Time.deltaTime;
            }
            else
            {
                _shakeOffset = Vector3.zero;
            }

            // Smooth X position to dampen quick lane shifts
            float currentX = transform.position.x;
            float targetX = target.position.x + offset.x;
            float smoothX = Mathf.Lerp(currentX, targetX, smoothSpeedX * Time.deltaTime);

            // Smooth Y position
            float currentY = transform.position.y;
            float targetY = target.position.y + offset.y;
            float smoothY = Mathf.Lerp(currentY, targetY, smoothSpeedY * Time.deltaTime);

            // Rigid Z follow to keep distance
            float newZ = target.position.z + offset.z;

            transform.position = new Vector3(smoothX, smoothY, newZ) + _shakeOffset;

            // Look towards a point ahead on the track
            transform.rotation = Quaternion.Euler(pitchAngle, 0f, 0f);

            // Dynamic FOV boost on Nitro / high speed
            if (_cam != null && _playerController != null)
            {
                float targetFov = _playerController.IsNitroActive
                    ? nitroFov
                    : Mathf.Lerp(baseFov, baseFov + 6f, Mathf.Clamp01((_playerController.CurrentSpeed - 14f) / 16f));
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, fovLerpSpeed * Time.deltaTime);
            }
        }
    }
}
