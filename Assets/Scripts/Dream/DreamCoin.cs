using UnityEngine;

namespace Workaholic.Dream
{
    public class DreamCoin : MonoBehaviour
    {
        [Header("Coin Animation")]
        [SerializeField] private float rotateSpeed = 160f;
        [SerializeField] private float floatSpeed = 3f;
        [SerializeField] private float floatHeight = 0.15f;
        [SerializeField] private GameObject collectEffectPrefab;

        private Vector3 _startLocalPos;
        private bool _isCollected;
        private bool _isBeingPulled;
        private Transform _playerTransform;
        private DreamPlayerController _player;
        private const float MAGNET_PULL_RADIUS = 18f;
        private const float MIN_MAGNET_ATTRACT_SPEED = 36f;

        private void Start()
        {
            _startLocalPos = transform.localPosition;
            var playerGo = GameObject.FindGameObjectWithTag("Player");
            if (playerGo != null)
            {
                _playerTransform = playerGo.transform;
                _player = playerGo.GetComponent<DreamPlayerController>();
            }
        }

        private void Update()
        {
            if (_isCollected) return;

            if (_player == null)
            {
                var found = FindFirstObjectByType<DreamPlayerController>();
                if (found != null)
                {
                    _player = found;
                    _playerTransform = found.transform;
                }
            }

            // Constant rotation
            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);

            // Check if player magnet is active and within range
            if (_player != null && !_player.IsDead && _player.IsMagnetActive && _playerTransform != null)
            {
                Vector3 targetPos = _playerTransform.position + Vector3.up * 0.85f;
                float distSq = (transform.position - targetPos).sqrMagnitude;
                if (_isBeingPulled || distSq <= MAGNET_PULL_RADIUS * MAGNET_PULL_RADIUS)
                {
                    _isBeingPulled = true;
                    float pullSpeed = Mathf.Max(MIN_MAGNET_ATTRACT_SPEED, _player.CurrentSpeed * (_player.IsNitroActive ? 2.4f : 2.0f) + 12f);
                    transform.position = Vector3.MoveTowards(transform.position, targetPos, pullSpeed * Time.deltaTime);

                    if ((transform.position - targetPos).sqrMagnitude <= 1.35f * 1.35f)
                    {
                        Collect();
                        _player.NotifyCoinCollected(1);
                    }
                    return;
                }
            }

            // Gentle hover (only when not being pulled by magnet)
            float newY = _startLocalPos.y + Mathf.Sin(Time.time * floatSpeed) * floatHeight;
            transform.localPosition = new Vector3(_startLocalPos.x, newY, _startLocalPos.z);
        }

        public void Collect()
        {
            if (_isCollected) return;
            _isCollected = true;

            var cols = GetComponentsInChildren<Collider>();
            for (int i = 0; i < cols.Length; i++) cols[i].enabled = false;

            if (collectEffectPrefab != null)
            {
                Instantiate(collectEffectPrefab, transform.position, Quaternion.identity);
            }
            else
            {
                SpawnCollectBurst();
            }

            Destroy(gameObject);
        }

        private void SpawnCollectBurst()
        {
            DreamVfxHelper.SpawnBurst(
                transform.position + Vector3.up * 0.25f,
                new Color(1f, 0.95f, 0.45f, 1f),
                new Color(1f, 0.72f, 0.1f, 1f),
                count: 10,
                minSpeed: 3f,
                maxSpeed: 6.5f,
                minSize: 0.12f,
                maxSize: 0.26f,
                lifetime: 0.35f,
                additive: true,
                gravity: 0.4f
            );
        }
    }
}
