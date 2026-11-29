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
        private Transform _playerTransform;
        private DreamPlayerController _player;
        private const float MAGNET_ATTRACT_SPEED = 22f;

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

            // Constant rotation
            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);

            // Gentle hover
            float newY = _startLocalPos.y + Mathf.Sin(Time.time * floatSpeed) * floatHeight;
            transform.localPosition = new Vector3(_startLocalPos.x, newY, _startLocalPos.z);

            // Check if player magnet is active and within range
            if (_player != null && _player.IsMagnetActive && _playerTransform != null)
            {
                float distSq = (transform.position - _playerTransform.position).sqrMagnitude;
                if (distSq < 14f * 14f) // 14 meter magnet pull radius
                {
                    Vector3 targetPos = _playerTransform.position + Vector3.up * 0.8f;
                    transform.position = Vector3.MoveTowards(transform.position, targetPos, MAGNET_ATTRACT_SPEED * Time.deltaTime);

                    if (distSq < 1.2f)
                    {
                        Collect();
                        _player.NotifyCoinCollected(1);
                    }
                }
            }
        }

        public void Collect()
        {
            if (_isCollected) return;
            _isCollected = true;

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
            var burstGo = new GameObject("CoinBurstFX");
            burstGo.transform.position = transform.position;
            var ps = burstGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.4f;
            main.loop = false;
            main.startLifetime = 0.35f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.24f);
            main.startColor = new Color(1f, 0.88f, 0.2f, 1f);
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 8) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.2f;
            Destroy(burstGo, 0.6f);
        }
    }
}
