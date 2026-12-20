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
    float expires, bufferedUntil;
    HeroBlade blade;
    PlayerMovement movement;
    Health hp;
    readonly System.Collections.Generic.HashSet<IDamageable> struck = new();
    public int ComboStep { get; private set; }

    void Awake()
    {
        var stats = GetComponent<Health>()?.BaseStats;
        if (stats != null) { damage = stats.damage; cooldown = stats.attackCooldown; }
        if (!RealmMap.UsesHero(gameObject.scene)) return;
        movement = GetComponent<PlayerMovement>();
        hp = GetComponent<Health>();
        if (movement && hp && GetComponent<SpriteRenderer>())
            blade = gameObject.AddComponent<HeroBlade>();
    }

    void ResetChain()
    {
        ComboStep = 0;
        bufferedUntil = expires = 0;
    }

    void Interrupted(DamageInfo hit) => ResetChain();

    void Update()
    {
        if (!blade) return;
        if (movement.IsDashing || hp.Current <= 0) { ResetChain(); return; }
        if (ComboStep > 0 && Time.time > expires) ResetChain();
        if (bufferedUntil > 0 && Time.time <= bufferedUntil && Time.time >= _nextAttackTime)
            Attack();
    }
    public event System.Action OnAttack;

    void OnEnable()
    {
        if (input) input.AttackPressed += Attack;
        if (hp) hp.Damaged += Interrupted;
    }

    void OnDisable()
    {
        if (input) input.AttackPressed -= Attack;
        if (hp) hp.Damaged -= Interrupted;
        ResetChain();
    }

    void Attack()
    {
        if (RealmSession.Instance != null && RealmSession.Instance.IsPausedOrEnded) return;
        if (!blade && GameManager.Instance != null && GameManager.Instance.State != GameState.Playing) return;
        if (!attackPoint) return;
        if (blade && (movement.IsDashing || hp.Current <= 0)) return;
        if (Time.time < _nextAttackTime)
        {
            if (blade && _nextAttackTime - Time.time <= .14f) bufferedUntil = _nextAttackTime + .12f;
            return;
        }
        bufferedUntil = 0;
        if (blade)
        {
            ComboStep = Time.time > expires || ComboStep >= 3 ? 1 : ComboStep + 1;
            expires = Time.time + .76f;
            blade.Slash(ComboStep, movement.FacingDirection);
        }
        bool heavy = ComboStep == 3;
        _nextAttackTime = Time.time + (blade ? heavy ? .46f : .23f : cooldown);
        OnAttack?.Invoke();

        struck.Clear();
        var hits = Physics2D.OverlapCircleAll(attackPoint.position, heavy ? radius + .48f : radius, targetLayers);
        bool hitAny = false;

        foreach (var hit in hits)
        {
            var target = hit.GetComponentInParent<IDamageable>();
            if (target == null || (blade && !struck.Add(target))) continue;

            float dir = Mathf.Sign(hit.transform.position.x - transform.position.x);
            if (dir == 0f) dir = 1f;

            target.TakeDamage(new DamageInfo
            {
                Amount = heavy ? damage * 2 : ComboStep == 2 ? Mathf.RoundToInt(damage * 1.3f) : damage,
                Knockback = new Vector2(dir * knockbackForce * (heavy ? 1.5f : blade ? .44f : 1f), heavy ? 5 : 3),
                Source = gameObject
            });

            if (blade && !hitAny) blade.Impact(hit.bounds.center, heavy);
            hitAny = true;
        }

        if (hitAny && GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.DoHitstop(heavy ? .075f : .04f);
            GameFeelManager.Instance.DoCameraShake(heavy ? .34f : .18f);
        }
    }

    void OnDrawGizmosSelected()
    {
        if (attackPoint == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(attackPoint.position, radius);
    }
}
