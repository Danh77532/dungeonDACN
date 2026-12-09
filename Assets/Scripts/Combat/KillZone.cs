using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class KillZone : MonoBehaviour
{
    [Header("Cau hinh vuc sau")]
    [SerializeField] int lethalDamage = 99999;
    [SerializeField] LayerMask playerLayer;

    void Reset()
    {
        var col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;

        int pLayer = LayerMask.NameToLayer("Player");
        if (pLayer >= 0) playerLayer = 1 << pLayer;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null) return;

        var target = other.GetComponentInParent<IDamageable>();
        if (target != null)
        {
            target.TakeDamage(new DamageInfo
            {
                Amount = lethalDamage,
                Knockback = Vector2.zero,
                Source = gameObject
            });
        }

        bool isPlayer = playerLayer.value != 0
            ? (playerLayer.value & (1 << other.gameObject.layer)) != 0
            : other.gameObject.layer == LayerMask.NameToLayer("Player");

        if (isPlayer && GameManager.Instance != null)
            GameManager.Instance.TriggerGameOver();
    }
}
