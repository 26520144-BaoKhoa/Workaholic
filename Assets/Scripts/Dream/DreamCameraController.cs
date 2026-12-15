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
        [SerializeField] private float turnSmoothSpeed = 8f;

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
        private float _yaw;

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
            if (target != null) _yaw = target.eulerAngles.y;
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            _playerController = target != null ? target.GetComponent<DreamPlayerController>() : null;
            if (target != null) _yaw = target.eulerAngles.y;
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

            _yaw = Mathf.LerpAngle(_yaw, target.eulerAngles.y, turnSmoothSpeed * Time.deltaTime);
            Quaternion yawRot = Quaternion.Euler(0f, _yaw, 0f);
            Vector3 right = yawRot * Vector3.right;
            Vector3 forward = yawRot * Vector3.forward;

            Vector3 desired = target.position + yawRot * offset;
            Vector3 delta = desired - transform.position;

            float lateral = Vector3.Dot(delta, right) * Mathf.Clamp01(smoothSpeedX * Time.deltaTime);
            float vertical = delta.y * Mathf.Clamp01(smoothSpeedY * Time.deltaTime);
            float depth = Vector3.Dot(delta, forward);

            transform.position = transform.position + right * lateral + Vector3.up * vertical + forward * depth + _shakeOffset;
            transform.rotation = Quaternion.Euler(pitchAngle, _yaw, 0f);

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
