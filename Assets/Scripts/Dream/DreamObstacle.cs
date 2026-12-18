using UnityEngine;

namespace Workaholic.Dream
{
    public enum ObstaclePassType
    {
        MustDodge,   // Bus, Car, Ba Gác - blocks lane entirely
        MustJump,    // Road barrier, plate, low object - can be jumped over
        MustSlide    // Overhead barrier or high sign - can be slid under
    }

    public class DreamObstacle : MonoBehaviour
    {
        [Header("Obstacle Configuration")]
        [SerializeField] private ObstaclePassType obstacleType = ObstaclePassType.MustDodge;
        [SerializeField] private float forwardSpeed = 0f; // Moves forward (+Z) slower than player
        [SerializeField] private GameObject visualModel;
        [SerializeField] private GameObject brokenFxPrefab;

        public ObstaclePassType ObstacleType => obstacleType;

        private Rigidbody _rb;
        private bool _isSmashed;
        private Transform _playerTransform;
        private const float TRAFFIC_ACTIVATE_DISTANCE = 50f;

        public void Configure(ObstaclePassType type, float speed = 0f)
        {
            obstacleType = type;
            forwardSpeed = speed;
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            var playerGo = GameObject.FindGameObjectWithTag("Player");
            if (playerGo != null) _playerTransform = playerGo.transform;
        }

        private void Update()
        {
            if (_isSmashed) return;

            if (_playerTransform != null)
            {
                Vector3 toObstacle = transform.position - _playerTransform.position;
                float dz = Vector3.Dot(toObstacle, transform.forward); // khoảng cách theo trục chạy của chính xe này
                float dist = toObstacle.magnitude;

                if (dz < -25f)
                {
                    Destroy(gameObject);
                    return;
                }
                if (forwardSpeed > 0f && dist <= TRAFFIC_ACTIVATE_DISTANCE && dz >= -10f)
                {
                    transform.Translate(Vector3.forward * (forwardSpeed * Time.deltaTime), Space.Self);
                }
            }
            else if (forwardSpeed > 0f)
            {
                transform.Translate(Vector3.forward * (forwardSpeed * Time.deltaTime), Space.Self);
            }
        }

        public void Smash()
        {
            Vector3 fallbackOrigin = _playerTransform != null
                ? _playerTransform.position
                : transform.position - transform.forward * 2f;
            Vector3 fallbackForward = _playerTransform != null
                ? _playerTransform.forward
                : Vector3.forward;
            Smash(fallbackOrigin, fallbackForward);
        }

        public void Smash(Vector3 impactOrigin, Vector3 playerForward)
        {
            if (_isSmashed) return;
            _isSmashed = true;

            // Disable colliders
            var colliders = GetComponentsInChildren<Collider>();
            foreach (var col in colliders) col.enabled = false;

            // If we have a rigidbody, launch it dramatically
            if (_rb == null) _rb = gameObject.AddComponent<Rigidbody>();
            _rb.isKinematic = false;
            _rb.useGravity = true;

            Vector3 lateral = transform.position - impactOrigin;
            lateral.y = 0f;
            if (lateral.sqrMagnitude < 0.05f)
            {
                lateral = (Random.value < 0.5f ? -1f : 1f) * Vector3.right;
            }
            lateral.Normalize();

            Vector3 fwd = playerForward.sqrMagnitude > 0.01f ? playerForward.normalized : Vector3.forward;
            Vector3 blastDir = lateral * Random.Range(10f, 18f)
                             + Vector3.up * Random.Range(14f, 22f)
                             + fwd * Random.Range(20f, 32f);

            _rb.AddForce(blastDir, ForceMode.Impulse);
            _rb.AddTorque(new Vector3(Random.Range(-1f, 1f), Random.Range(-0.6f, 0.6f), Random.Range(-1f, 1f)).normalized * Random.Range(35f, 60f), ForceMode.Impulse);

            if (brokenFxPrefab != null)
            {
                Instantiate(brokenFxPrefab, transform.position + Vector3.up * 1f, Quaternion.identity);
            }
            else
            {
                Vector3 fxPos = transform.position + Vector3.up * 0.9f;
                DreamVfxHelper.SpawnBurst(fxPos, new Color(1f, 0.92f, 0.35f, 1f), new Color(1f, 0.35f, 0.05f, 1f), 22, 6f, 14f, 0.14f, 0.32f, 0.45f, true, 1.2f);
                DreamVfxHelper.SpawnBurst(fxPos, new Color(0.55f, 0.55f, 0.58f, 0.65f), new Color(0.25f, 0.25f, 0.28f, 0.4f), 10, 2f, 6f, 0.35f, 0.7f, 0.6f, false, -0.2f);
            }

            Destroy(gameObject, 2.5f);
        }
    }
}
