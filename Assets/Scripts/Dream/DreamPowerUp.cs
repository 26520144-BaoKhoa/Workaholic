using UnityEngine;

namespace Workaholic.Dream
{
    public enum DreamPowerUpType
    {
        Magnet,
        Shield,
        Nitro
    }

    public class DreamPowerUp : MonoBehaviour
    {
        [Header("Power-Up Settings")]
        [SerializeField] private DreamPowerUpType powerUpType = DreamPowerUpType.Magnet;
        [SerializeField] private float duration = 8f;
        [SerializeField] private float rotateSpeed = 90f;
        [SerializeField] private float hoverSpeed = 2.5f;
        [SerializeField] private float hoverHeight = 0.2f;

        private Vector3 _startPos;
        private bool _isCollected;

        public void SetPowerUpType(DreamPowerUpType type, float customDuration = -1f)
        {
            powerUpType = type;
            if (customDuration > 0f) duration = customDuration;
        }

        private void Start()
        {
            _startPos = transform.position;
        }

        private void Update()
        {
            if (_isCollected) return;

            // Rotation and hover
            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
            float offset = Mathf.Sin(Time.time * hoverSpeed) * hoverHeight;
            transform.position = new Vector3(_startPos.x, _startPos.y + offset, _startPos.z);
        }

        public void Collect(DreamPlayerController player)
        {
            if (_isCollected || player == null) return;
            _isCollected = true;

            switch (powerUpType)
            {
                case DreamPowerUpType.Magnet:
                    player.ActivateMagnet(duration);
                    break;
                case DreamPowerUpType.Shield:
                    player.ActivateShield();
                    break;
                case DreamPowerUpType.Nitro:
                    player.ActivateNitro(duration);
                    break;
            }

            Destroy(gameObject);
        }
    }
}
