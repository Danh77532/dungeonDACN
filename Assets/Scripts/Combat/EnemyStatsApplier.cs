using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(Health))]
public sealed class EnemyStatsApplier : MonoBehaviour
{
    [Header("Ho so quai va do kho")]
    public EnemyCombatProfile profile;
    [Min(0f)] public float difficultyMultiplier = 1f;

    [Header("Hien thi tinh anh")]
    [SerializeField] SpriteRenderer body;
    [SerializeField] Color eliteTint = new Color(1f, 0.24f, 0.68f);

    internal const float EliteScale = 1.15f;
    public bool IsElite { get; private set; }
    public int CalculatedDamage { get; private set; }
    public float MoveSpeedMultiplier => profile ? Mathf.Max(0f, profile.moveSpeedMultiplier) : 1f;
    public float AttackCooldownMultiplier => profile ? Mathf.Max(0.05f, profile.attackCooldownMultiplier) : 1f;

    Health health;
    int originalMax;
    float damageScale = 1f;
    bool applied;
    Color originalTint;
    Material originalMaterial;
    bool hasTint;

    void Start()
    {
        if (!applied) ApplyScaling(1f, 1f);
    }

    public void ApplyScaling(float hpMult, float dmgMult, bool forceElite = false)
    {
        if (!health && !TryGetComponent(out health)) return;
        if (!applied) originalMax = health.MaxHealth;
        applied = true;

        int baseHp = profile ? profile.baseMaxHealth : originalMax;
        damageScale = Mathf.Max(0f, difficultyMultiplier) * Mathf.Max(0f, dmgMult);
        health.SetMaxHealth(Mathf.RoundToInt(baseHp * Mathf.Max(0f, hpMult)));
        // Chua co muc tieu nen chi luu phan co dinh. Khong dung so da lam tron de tinh don danh.
        CalculatedDamage = profile ? DamageCalculator.CalculateDamage(profile.baseFlatDamage, 0f, 0f, damageScale) : 0;

        bool elite = forceElite || (profile && profile.isElite);
        if (elite != IsElite)
        {
            transform.localScale *= elite ? EliteScale : 1f / EliteScale;
            IsElite = elite;
        }
        RefreshTint();
    }

    void LateUpdate()
    {
        if (IsElite) RefreshTint();
    }

    void RefreshTint()
    {
        if (!body)
        {
            hasTint = false;
            if (!IsElite) return;
            var visual = transform.Find("Visual");
            if (visual) body = visual.GetComponent<SpriteRenderer>();
            if (!body) body = GetComponentInChildren<SpriteRenderer>(true);
            if (!body) return;
        }

        if (!hasTint)
        {
            if (!IsElite) return;
            originalTint = body.color;
            originalMaterial = body.sharedMaterial;
            hasTint = true;
        }

        // Khong ghi de nhay trung don hay tin hieu bao truoc don cua Boss.
        Color current = body.color;
        if (body.sharedMaterial != originalMaterial) return;
        Color restore = originalTint;
        restore.a = current.a;
        Color tint = eliteTint;
        tint.a = current.a;
        if (IsElite)
        {
            if (current == restore || current == new Color(1f, 1f, 1f, current.a)) body.color = tint;
        }
        else
        {
            if (current == tint) body.color = restore;
            hasTint = false;
        }
    }

    // Dan giu thong so luc roi nong, ke ca khi nguoi ban da bi huy.
    internal readonly struct Attack
    {
        readonly EnemyStatsApplier owner;
        readonly float flat, percent, multiplier;

        internal Attack(EnemyStatsApplier stats, int fallback)
        {
            owner = stats;
            var data = stats ? stats.profile : null;
            flat = data ? data.baseFlatDamage : fallback;
            percent = data ? Mathf.Clamp(data.percentMaxHpDamage, 0f, 0.25f) : 0f;
            multiplier = stats ? (stats.applied ? stats.damageScale : stats.difficultyMultiplier) : 1f;
        }

        internal int Resolve(Health target)
        {
            int value = DamageCalculator.CalculateDamage(flat, percent, target ? target.MaxHealth : 0, multiplier);
            if (owner) owner.CalculatedDamage = value;
            return value;
        }
    }

    internal static int Hit(Component attacker, IDamageable target, int fallback)
    {
        if (!attacker || !attacker.TryGetComponent(out EnemyStatsApplier stats)) return fallback;
        return new Attack(stats, fallback).Resolve(target as Health);
    }

    internal static float Speed(Component ai, float value) =>
        ai.TryGetComponent(out EnemyStatsApplier stats) ? value * stats.MoveSpeedMultiplier : value;

    internal static float Cooldown(Component ai, float value) =>
        ai.TryGetComponent(out EnemyStatsApplier stats) ? value * stats.AttackCooldownMultiplier : value;
}
