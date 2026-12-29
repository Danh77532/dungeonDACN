using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class Projectile : MonoBehaviour
{
    [SerializeField] float speed = 8f;
    [SerializeField] int damage = 10;
    [SerializeField] float knockbackForce = 5f;
    [SerializeField] float lifeTime = 4f;
    [SerializeField] LayerMask targetLayers;
    [SerializeField] LayerMask groundLayer;

    Rigidbody2D _rb;
    GameObject _owner;
    EnemyStatsApplier.Attack? _attack;
    Vector2 _dir;

    void Awake() => _rb = GetComponent<Rigidbody2D>();

    public void Launch(Vector2 direction, GameObject owner)
    {
        _owner = owner;
        _attack = owner && owner.TryGetComponent(out EnemyStatsApplier stats)
            ? new EnemyStatsApplier.Attack(stats, damage) : null;
        _dir = direction.normalized;
        _rb.linearVelocity = _dir * speed;

        float angle = Mathf.Atan2(_dir.y, _dir.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        Destroy(gameObject, lifeTime);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        int layerBit = 1 << other.gameObject.layer;

        if ((targetLayers.value & layerBit) != 0)
        {
            var health = other.GetComponentInParent<Health>();
            if (health != null && health.IsInvincible)
                return; // Cho phep Player luot xuyen qua dan khi dang co i-frames

            var target = other.GetComponentInParent<IDamageable>();
            if (target != null)
            {
                float dirX = _dir.x != 0 ? Mathf.Sign(_dir.x) : 1f;
                target.TakeDamage(new DamageInfo
                {
                    Amount = _attack?.Resolve(health) ?? damage,
                    Knockback = new Vector2(dirX * knockbackForce, 3f),
                    Source = _owner
                });
            }
            Destroy(gameObject);
            return;
        }

        if ((groundLayer.value & layerBit) != 0)
        {
            Destroy(gameObject);
        }
    }
}