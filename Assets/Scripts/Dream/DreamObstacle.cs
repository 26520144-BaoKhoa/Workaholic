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
        [SerializeField] private float oncomingSpeed = 0f; // If > 0, moves towards player on lane
        [SerializeField] private GameObject visualModel;
        [SerializeField] private GameObject brokenFxPrefab;

        public ObstaclePassType ObstacleType => obstacleType;

        private Rigidbody _rb;
        private bool _isSmashed;

        public void Configure(ObstaclePassType type, float speed = 0f)
        {
            obstacleType = type;
            oncomingSpeed = speed;
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
        }

        private void Update()
        {
            if (_isSmashed) return;

            if (oncomingSpeed > 0f)
            {
                transform.Translate(Vector3.back * (oncomingSpeed * Time.deltaTime), Space.World);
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
