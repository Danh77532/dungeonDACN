using UnityEngine;

public class MeleeAttack : MonoBehaviour
{
    [SerializeField] PlayerInputReader input;
    [SerializeField] Transform attackPoint;
    [SerializeField] float radius = 0.6f;
    [SerializeField] int damage = 10;
    [SerializeField] float knockbackForce = 6f;
    [SerializeField] float cooldown = 0.35f;
    [SerializeField] LayerMask targetLayers;

    float _nextAttackTime;
    public event System.Action OnAttack;

    void OnEnable()  => input.AttackPressed += Attack;
    void OnDisable() => input.AttackPressed -= Attack;

    void Attack()
    {
        if (Time.timeScale <= 0f) return;
        if (Time.time < _nextAttackTime) return;
        _nextAttackTime = Time.time + cooldown;
        OnAttack?.Invoke();

        var hits = Physics2D.OverlapCircleAll(attackPoint.position, radius, targetLayers);
        bool hitAny = false;

        foreach (var hit in hits)
        {
            var target = hit.GetComponentInParent<IDamageable>();
            if (target == null) continue;

            float dir = Mathf.Sign(hit.transform.position.x - transform.position.x);
            if (dir == 0f) dir = 1f;

            target.TakeDamage(new DamageInfo
            {
                Amount = damage,
                Knockback = new Vector2(dir * knockbackForce, 3f),
                Source = gameObject
            });

            hitAny = true;
            if (CombatFeedback.Instance != null)
            {
                Vector3 sparkPos = hit.bounds.ClosestPoint(attackPoint.position);
                CombatFeedback.Instance.SpawnSparks(sparkPos);
            }
        }

        if (hitAny && CombatFeedback.Instance != null)
            CombatFeedback.Instance.PlayMeleeImpact();
    }

    void OnDrawGizmosSelected()
    {
        if (attackPoint == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(attackPoint.position, radius);
    }
}
