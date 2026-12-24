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
        if (GameManager.Instance != null && GameManager.Instance.IsPausedOrEnded) return;
        if (Time.time < _nextAttackTime) return;

        var bagMgr = DungeonDACN.Inventory.GridInventoryManager.Instance;
        var bagStats = bagMgr != null ? bagMgr.Stats : default;

        float effectiveCooldown = cooldown * Mathf.Max(0.25f, 1f - bagStats.AttackSpeedPercent / 100f);
        _nextAttackTime = Time.time + effectiveCooldown;
        OnAttack?.Invoke();

        var hits = Physics2D.OverlapCircleAll(attackPoint.position, radius, targetLayers);
        bool hitAny = false;

        int finalDamage = damage + bagStats.BonusDamage + (DungeonRun.Current ? RestHall.Power*3 : 0);
        if (bagStats.CritChancePercent > 0f && Random.Range(0f, 100f) < bagStats.CritChancePercent)
            finalDamage = Mathf.RoundToInt(finalDamage * 1.75f);

        float finalKnockback = knockbackForce + bagStats.KnockbackBonus;

        foreach (var hit in hits)
        {
            var target = hit.GetComponentInParent<IDamageable>();
            if (target == null) continue;

            float dir = Mathf.Sign(hit.transform.position.x - transform.position.x);
            if (dir == 0f) dir = 1f;
            Vector2 knockback = new Vector2(dir * finalKnockback, 3f);

            int totalHitDmg = finalDamage + bagStats.LightningDamage;

            var enemyTag = hit.GetComponentInParent<DungeonDACN.Networking.NetworkEnemyTag>();
            var net = DungeonDACN.Networking.P2PNetworkManager.Instance;
            if (net != null && net.IsClient && enemyTag != null && enemyTag.IsClientControlled)
            {
                net.SendToHost(DungeonDACN.Networking.P2PPacketType.EnemyHitRequest, true, bw =>
                {
                    bw.Write(enemyTag.NetId);
                    bw.Write(totalHitDmg);
                    bw.Write(knockback.x);
                    bw.Write(knockback.y);
                });
            }
            else
            {
                target.TakeDamage(new DamageInfo
                {
                    Amount = totalHitDmg,
                    Knockback = knockback,
                    Source = gameObject
                });

                if (bagStats.BurnDamage > 0 && target is Health targetHealth)
                    StartCoroutine(ApplyBurnRoutine(targetHealth, bagStats.BurnDamage));
            }

            hitAny = true;
        }

        if (hitAny && bagStats.LifeStealAmount > 0 && TryGetComponent(out Health selfHealth))
            selfHealth.Heal(bagStats.LifeStealAmount);

        if (hitAny && GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.DoHitstop(0.04f);
            GameFeelManager.Instance.DoCameraShake(0.18f);
        }
    }

    System.Collections.IEnumerator ApplyBurnRoutine(Health target, int burnDamage)
    {
        for (int i = 0; i < 3; i++)
        {
            yield return new WaitForSeconds(0.6f);
            if (target == null || target.Current <= 0) yield break;
            target.TakeDamage(new DamageInfo
            {
                Amount = burnDamage,
                Knockback = Vector2.zero,
                Source = gameObject
            });
        }
    }

    void OnDrawGizmosSelected()
    {
        if (attackPoint == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(attackPoint.position, radius);
    }
}
