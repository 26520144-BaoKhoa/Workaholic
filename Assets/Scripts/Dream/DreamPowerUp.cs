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

        private Vector3 _startLocalPos;
        private Vector3 _baseScale;
        private bool _isCollected;

        public void SetPowerUpType(DreamPowerUpType type, float customDuration = -1f)
        {
            powerUpType = type;
            if (customDuration > 0f) duration = customDuration;
        }

        private void Start()
        {
            _startLocalPos = transform.localPosition;
            _baseScale = transform.localScale;
        }

        private void Update()
        {
            if (_isCollected) return;

            // Rotation, hover, and subtle breathing pulse
            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
            float offset = Mathf.Sin(Time.time * hoverSpeed) * hoverHeight;
            transform.localPosition = new Vector3(_startLocalPos.x, _startLocalPos.y + offset, _startLocalPos.z);

            float pulse = 1f + Mathf.Sin(Time.time * 4.5f) * 0.08f;
            transform.localScale = _baseScale * pulse;
        }

        public void Collect(DreamPlayerController player)
        {
            if (_isCollected || player == null) return;
            _isCollected = true;

            var cols = GetComponentsInChildren<Collider>();
            for (int i = 0; i < cols.Length; i++) cols[i].enabled = false;

            Color c1 = new Color(1f, 0.85f, 0.2f, 1f);
            Color c2 = new Color(1f, 0.55f, 0.1f, 1f);

            var gm = DreamGameManager.Instance;
            float powerUpMult = gm != null ? gm.GetPowerUpMultiplier() : 1f;

            switch (powerUpType)
            {
                case DreamPowerUpType.Magnet:
                    float magDur = (gm != null ? gm.GetMagnetDuration() : duration) * powerUpMult;
                    player.ActivateMagnet(magDur);
                    c1 = new Color(1f, 0.9f, 0.25f, 1f);
                    c2 = new Color(1f, 0.55f, 0.1f, 1f);
                    break;
                case DreamPowerUpType.Shield:
                    player.ActivateShield();
                    c1 = new Color(0.35f, 0.95f, 1f, 1f);
                    c2 = new Color(0.1f, 0.55f, 1f, 1f);
                    break;
                case DreamPowerUpType.Nitro:
                    float nitroDur = (gm != null ? gm.GetNitroDuration() : duration) * powerUpMult;
                    player.ActivateNitro(nitroDur);
                    c1 = new Color(1f, 0.5f, 0.15f, 1f);
                    c2 = new Color(1f, 0.15f, 0.05f, 1f);
                    break;
            }

            DreamVfxHelper.SpawnBurst(transform.position + Vector3.up * 0.3f, c1, c2, 20, 4f, 11f, 0.16f, 0.36f, 0.45f, true, 0.2f);
            StartCoroutine(CollectPopCoroutine());
        }

        private System.Collections.IEnumerator CollectPopCoroutine()
        {
            Vector3 startPos = transform.position;
            Vector3 startScale = transform.localScale;
            const float animTime = 0.18f;
            float elapsed = 0f;

            while (elapsed < animTime)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / animTime);
                transform.position = startPos + Vector3.up * (t * 0.75f);
                transform.Rotate(Vector3.up, 540f * Time.deltaTime, Space.World);
                float scaleFactor = t < 0.35f
                    ? Mathf.Lerp(1f, 1.35f, t / 0.35f)
                    : Mathf.Lerp(1.35f, 0f, (t - 0.35f) / 0.65f);
                transform.localScale = startScale * scaleFactor;
                yield return null;
            }

            Destroy(gameObject);
        }
    }
}
