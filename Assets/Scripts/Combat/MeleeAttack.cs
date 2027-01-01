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
        if (gameObject.scene.path != "Assets/Scenes/Level_01_GOTY.unity" && gameObject.scene.name != MainMenuManager.Tower) return;
        movement = GetComponent<PlayerMovement>();
        hp = GetComponent<Health>();
        if (movement && hp && GetComponent<SpriteRenderer>())
            blade = GetComponent<HeroBlade>() ?? gameObject.AddComponent<HeroBlade>();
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
        if (input == null) input = GetComponent<PlayerInputReader>();
        if (movement == null) movement = GetComponent<PlayerMovement>();
        if (hp == null) hp = GetComponent<Health>();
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
        if (GameManager.Instance != null && GameManager.Instance.IsPausedOrEnded) return;
        if (DungeonDACN.UI.PauseMenuUI.BlocksGameplay) return;
        if (blade && (movement.IsDashing || hp.Current <= 0)) return;
        Vector3 hitPos = attackPoint != null
            ? attackPoint.position
            : transform.position + new Vector3((movement != null ? movement.FacingDirection : 1) * 0.8f, 0.1f, 0f);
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
        var bagMgr = DungeonDACN.Inventory.GridInventoryManager.Instance;
        var bagStats = bagMgr != null ? bagMgr.Stats : default;

        float effectiveCooldown = (blade ? heavy ? .46f : .23f : cooldown) * Mathf.Max(0.25f, 1f - bagStats.AttackSpeedPercent / 100f);
        _nextAttackTime = Time.time + effectiveCooldown;
        OnAttack?.Invoke();

        struck.Clear();
        var hits = Physics2D.OverlapCircleAll(hitPos, heavy ? radius + .48f : radius, targetLayers.value != 0 ? targetLayers : ~0);
        bool hitAny = false;

        bool staffActive = DungeonRun.Current || (HubProgressionManager.Instance && RealmMap.UsesHero(gameObject.scene));
        int finalDamage = damage + bagStats.BonusDamage + (staffActive ? RestHall.Power*3 : 0);
        finalDamage = Mathf.Max(1, Mathf.RoundToInt(finalDamage * 0.5f)); // Balanced melee (-50%) so magic skills shine
        if (bagStats.CritChancePercent > 0f && Random.Range(0f, 100f) < bagStats.CritChancePercent)
            finalDamage = Mathf.RoundToInt(finalDamage * 1.75f);

        float finalKnockback = knockbackForce + bagStats.KnockbackBonus;

        foreach (var hit in hits)
        {
            if (hit == null || hit.gameObject == gameObject || hit.transform.IsChildOf(transform) || hit.CompareTag("Player")) continue;
            var target = hit.GetComponentInParent<IDamageable>();
            if (target == null || (blade && !struck.Add(target))) continue;

            float dir = Mathf.Sign(hit.transform.position.x - transform.position.x);
            if (dir == 0f) dir = 1f;
            Vector2 knockback = new Vector2(dir * finalKnockback * (heavy ? 1.5f : blade ? .44f : 1f), heavy ? 5 : 3);

            int comboDamage = heavy ? finalDamage * 2 : ComboStep == 2 ? Mathf.RoundToInt(finalDamage * 1.3f) : finalDamage;
            int totalHitDmg = comboDamage + bagStats.LightningDamage;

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

            if (blade && !hitAny) blade.Impact(hit.bounds.center, heavy);
            hitAny = true;
        }

        if (hitAny && bagStats.LifeStealAmount > 0 && TryGetComponent(out Health selfHealth))
            selfHealth.Heal(bagStats.LifeStealAmount);

        if (hitAny && GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.DoHitstop(heavy ? .075f : .04f);
            GameFeelManager.Instance.DoCameraShake(heavy ? .34f : .18f);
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
