using System.Collections.Generic;
using UnityEngine;
using Workaholic.Dream;

/// <summary>
/// Gắn vào nhân vật (DreamPlayer). Khi Magnet đang bật, mọi DreamCoin trong bán kính
/// sẽ bị hút bay về phía nhân vật. Khi coin chạm vào nhân vật, script DreamCoin có sẵn
/// sẽ tự thu thập như bình thường (vì coin có Sphere Collider dạng Trigger).
/// </summary>
public class CoinMagnet : MonoBehaviour
{
    [Header("Magnet")]
    public float radius = 8f;                 // coin trong bán kính này sẽ bị hút
    public float pullSpeed = 40f;             // phải lớn hơn tốc độ chạy của nhân vật
    public float defaultDuration = 12f;       // thời gian hiệu lực nếu không truyền vào
    public Vector3 targetOffset = new Vector3(0f, 0.8f, 0f); // coin bay về điểm cách chân nhân vật bấy nhiêu
    public LayerMask coinLayers = ~0;         // layer của coin (mặc định: tất cả)

    [Header("Chạy thử")]
    public bool activeFromStart = false;      // tick để thử ngay mà không cần nhặt Magnet

    float timeLeft;
    public bool IsActive { get { return timeLeft > 0f; } }

    class PulledCoin
    {
        public Transform t;
        public Vector3 pos;
    }

    readonly List<PulledCoin> pulled = new List<PulledCoin>();
    readonly HashSet<Transform> pulledSet = new HashSet<Transform>();
    readonly Collider[] buffer = new Collider[128];

    /// <summary>Gọi hàm này khi nhặt power-up Magnet.</summary>
    public void Activate(float duration = -1f)
    {
        timeLeft = duration > 0f ? duration : defaultDuration;
    }

    void Start()
    {
        if (activeFromStart) Activate();
    }

    void Update()
    {
        if (timeLeft <= 0f) return;

        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f)
        {
            pulled.Clear();
            pulledSet.Clear();
        }
    }

    // Dùng LateUpdate để việc hút chạy SAU script DreamCoin (coin tự xoay/nhấp nhô trong Update)
    void LateUpdate()
    {
        if (!IsActive) return;

        Vector3 target = transform.position + targetOffset;

        // 1) Tìm coin mới lọt vào bán kính
        int count = Physics.OverlapSphereNonAlloc(
            target, radius, buffer, coinLayers, QueryTriggerInteraction.Collide);

        for (int i = 0; i < count; i++)
        {
            DreamCoin coin = buffer[i].GetComponent<DreamCoin>();
            if (coin == null) continue;

            Transform t = coin.transform;
            if (pulledSet.Add(t))
            {
                pulled.Add(new PulledCoin { t = t, pos = t.position });
            }
        }

        // 2) Kéo các coin đang bị hút về phía nhân vật
        for (int i = pulled.Count - 1; i >= 0; i--)
        {
            PulledCoin p = pulled[i];

            // Coin đã bị huỷ (đã nhặt xong hoặc chunk bị xoá) thì bỏ khỏi danh sách
            if (p.t == null)
            {
                pulledSet.Remove(p.t);
                pulled.RemoveAt(i);
                continue;
            }

            p.pos = Vector3.MoveTowards(p.pos, target, pullSpeed * Time.deltaTime);
            p.t.position = p.pos;
        }
    }

    void OnDrawGizmosSelected()
    {
        // Vẽ vòng tròn bán kính hút trong cửa sổ Scene khi chọn nhân vật
        Gizmos.color = new Color(1f, 0.6f, 0f, 0.6f);
        Gizmos.DrawWireSphere(transform.position + targetOffset, radius);
    }
}
