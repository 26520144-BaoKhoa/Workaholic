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
            if (_isSmashed) return;
            _isSmashed = true;

            // Disable colliders
            var colliders = GetComponentsInChildren<Collider>();
            foreach (var col in colliders) col.enabled = false;

            // If we have a rigidbody, launch it
            if (_rb == null) _rb = gameObject.AddComponent<Rigidbody>();
            _rb.isKinematic = false;
            _rb.useGravity = true;

            Vector3 blastDir = new Vector3(
                Random.Range(-8f, 8f),
                Random.Range(8f, 15f),
                Random.Range(10f, 25f)
            );
            _rb.AddForce(blastDir, ForceMode.Impulse);
            _rb.AddTorque(Random.insideUnitSphere * 40f, ForceMode.Impulse);

            if (brokenFxPrefab != null)
            {
                Instantiate(brokenFxPrefab, transform.position + Vector3.up * 1f, Quaternion.identity);
            }

            Destroy(gameObject, 2.5f);
        }
    }
}
