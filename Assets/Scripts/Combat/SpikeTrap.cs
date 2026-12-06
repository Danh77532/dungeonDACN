using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class SpikeTrap : MonoBehaviour
{
    [Header("Sat thuong & Hat vang")]
    [SerializeField] int damage = 15;
    [SerializeField] float horizontalKnockback = 4f;
    [SerializeField] float upwardBounce = 11f;
    [SerializeField] float hitCooldown = 0.8f;
    [SerializeField] LayerMask targetLayers;

    static readonly Dictionary<IDamageable, float> _cooldownUntil = new Dictionary<IDamageable, float>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Init() => _cooldownUntil.Clear();

    void Reset()
    {
        var col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D other) => TryDamage(other);
    void OnTriggerStay2D(Collider2D other) => TryDamage(other);
    void OnCollisionEnter2D(Collision2D other) => TryDamage(other.collider);
    void OnCollisionStay2D(Collision2D other) => TryDamage(other.collider);

    void TryDamage(Collider2D other)
    {
        if (other == null) return;
        if ((targetLayers.value & (1 << other.gameObject.layer)) == 0) return;

        var target = other.GetComponentInParent<IDamageable>();
        if (target == null) return;

        if (_cooldownUntil.TryGetValue(target, out float readyTime) &&
            Time.time < readyTime &&
            readyTime <= Time.time + hitCooldown + 0.1f)
        {
            return;
        }

        _cooldownUntil[target] = Time.time + hitCooldown;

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
