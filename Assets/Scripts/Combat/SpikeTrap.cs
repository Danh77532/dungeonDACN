using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

[RequireComponent(typeof(Collider2D))]
public class SpikeTrap : MonoBehaviour
{
    [Header("Thong so bay gai")]
    [SerializeField] int damage = 15;
    [SerializeField] float horizontalKnockback = 4f;
    [SerializeField] float upwardBounce = 11f;
    [FormerlySerializedAs("hitCooldown")]
    [SerializeField] float damageCooldown = 0.8f;
    [SerializeField] LayerMask targetLayers;

    static readonly Dictionary<IDamageable, float> _cooldownUntil = new Dictionary<IDamageable, float>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Init() => _cooldownUntil.Clear();

    void Reset()
    {
        var col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;

        int playerLayer = LayerMask.NameToLayer("Player");
        if (playerLayer >= 0) targetLayers = 1 << playerLayer;
    }

    void OnTriggerEnter2D(Collider2D other) => TryDamage(other);
    void OnTriggerStay2D(Collider2D other) => TryDamage(other);

    void TryDamage(Collider2D other)
    {
        if (other == null) return;
        if (targetLayers.value != 0 && (targetLayers.value & (1 << other.gameObject.layer)) == 0)
            return;

        // Ton trong trang thai bat tu (i-frames) khi Player dang Dash qua bay
        var health = other.GetComponentInParent<Health>();
        if (health != null && (health.Current <= 0 || health.IsInvincible))
            return;

        var target = other.GetComponentInParent<IDamageable>();
        if (target == null) return;

        if (_cooldownUntil.TryGetValue(target, out float readyTime) &&
            Time.time < readyTime &&
            readyTime <= Time.time + damageCooldown + 0.1f)
        {
            return;
        }

        _cooldownUntil[target] = Time.time + damageCooldown;

        float dirX = other.transform.position.x >= transform.position.x ? 1f : -1f;
        Vector2 knockback = new Vector2(dirX * horizontalKnockback, upwardBounce);

        target.TakeDamage(new DamageInfo
        {
            Amount = damage,
            Knockback = knockback,
            Source = gameObject
        });

        var rb = other.attachedRigidbody;
        if (rb != null)
            rb.linearVelocity = knockback;
    }
}
