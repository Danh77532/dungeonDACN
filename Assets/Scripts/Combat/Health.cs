using System;
using UnityEngine;

public class Health : MonoBehaviour, IDamageable
{
    [SerializeField] PlayerStats playerStats;
    [SerializeField] int maxHealth = 100;
    [SerializeField] float invincibleTime = 0f; // 0 = khong co i-frame

    [Header("Hieu ung trung don (tuy chon)")]
    [SerializeField] GameObject hitVfxPrefab;
    [SerializeField] float hitVfxLifetime = 0.5f;

    [Header("So sat thuong bay len (tuy chon)")]
    [SerializeField] GameObject damageTextPrefab;
    [SerializeField] Vector3 damageTextOffset = Vector3.up * 1.3f;
    [SerializeField, Min(1)] int strongHitThreshold = 20;

    float _invincibleUntil;

    public int Current { get; private set; }
    public int Max => maxHealth;
    public int MaxHealth => maxHealth;
    public float InvincibleTime => invincibleTime;
    public bool IsInvincible => Time.time < _invincibleUntil;

    public event Action<int, int> Changed;
    public event Action<DamageInfo> Damaged;
    public event Action Died;
    public event Func<DamageInfo, bool> DamageFilter;


    void Awake() { if (playerStats != null) maxHealth = Mathf.Max(1, playerStats.maxHealth); Current = maxHealth; }

#if UNITY_EDITOR
    [ContextMenu("Test lethal damage")]
    void TestLethalDamage() { if (Application.isPlaying) TakeDamage(new DamageInfo { Amount = Current }); }
#endif

    internal void SetEncounterHealth(int amount)
    {
        Current = maxHealth = Mathf.Max(1, amount);
    }

    public void SetInvincible(float duration)
    {
        float until = Time.time + duration;
        if (until > _invincibleUntil)
            _invincibleUntil = until;
    }

    public void Heal(int amount)
    {
        if (amount <= 0 || Current <= 0) return;
        int prev = Current;
        Current = Mathf.Min(maxHealth, Current + amount);
        if (Current != prev)
        {
            DungeonDACN.UI.CombatFeelFX.SpawnNumber(transform.position + Vector3.up * 0.45f, Current - prev, DungeonDACN.UI.DamageNumberKind.Heal);
            if (TryGetComponent<PlayerMovement>(out _))
                DungeonDACN.UI.GameplayNotice.Show($"+{Current-prev} HP",true);
            Changed?.Invoke(Current, maxHealth);
        }
    }

    public void SetMaxHealth(int newMax, bool refillHealth = true)
    {
        int previousMax = maxHealth;
        int previousHealth = Current;
        maxHealth = Mathf.Max(1, newMax);
        Current = refillHealth ? maxHealth : Mathf.Clamp(Current, 0, maxHealth);
        if (previousMax != maxHealth || previousHealth != Current)
            Changed?.Invoke(Current, maxHealth);
    }

    // Nap chi so khi doi canh, khong kich hoat don danh hoac hoi mau gia.
    internal void RestoreVitals(int current, int maximum)
    {
        maxHealth = Mathf.Max(1, maximum);
        Current = Mathf.Clamp(current, 1, maxHealth);
        Changed?.Invoke(Current, maxHealth);
    }

    public void TakeDamage(DamageInfo info)
    {
        if (Current <= 0) return;
        if (IsInvincible) return;

        if (DamageFilter != null)
        {
            foreach (Func<DamageInfo, bool> filter in DamageFilter.GetInvocationList())
            {
                if (!filter(info))
                    return;
            }
        }

        ApplyHit(info);
    }

    // Ap dung mau tuyet doi tu chu phong, tranh tru hai lan neu goi tin den tre.
    internal void SyncHealth(int remaining, Vector2 knockback = default)
    {
        remaining = Mathf.Max(0, remaining);
        if (remaining >= Current || !gameObject.activeInHierarchy) return;
        ApplyHit(new DamageInfo { Amount = Current - remaining, Knockback = knockback, Source = gameObject });
    }

    void ApplyHit(DamageInfo info)
    {
        if (!info.IsPoison) _invincibleUntil = Time.time + invincibleTime;

        // Scale enemy damage onto Player when "Ấn Ký Học Viện" relics have been claimed
        int finalAmount = info.Amount;
        bool isPlayer = CompareTag("Player") || GetComponent<PlayerMovement>() != null;
        if (isPlayer && finalAmount > 0 && info.Source != null && !info.Source.CompareTag("Player") &&
            DungeonDACN.Core.AcademyRelicSystem.Instance != null && DungeonDACN.Core.AcademyRelicSystem.Instance.EnemyBuffStacks > 0)
        {
            finalAmount = Mathf.Max(1, Mathf.RoundToInt(finalAmount * DungeonDACN.Core.AcademyRelicSystem.Instance.EnemyDamageMultiplier));
        }

        Current = Mathf.Max(0, Current - finalAmount);

        if (hitVfxPrefab != null)
        {
            var vfx = Instantiate(hitVfxPrefab, transform.position, Quaternion.identity);
            Destroy(vfx, hitVfxLifetime);
        }

        if (finalAmount > 0)
        {
            var kind = info.IsMagic
                ? DungeonDACN.UI.DamageNumberKind.Magic
                : (finalAmount >= strongHitThreshold ? DungeonDACN.UI.DamageNumberKind.Crit : DungeonDACN.UI.DamageNumberKind.Physical);
            DungeonDACN.UI.CombatFeelFX.SpawnNumber(transform.position + damageTextOffset, finalAmount, kind);
        }

        Changed?.Invoke(Current, maxHealth);
        Damaged?.Invoke(info);
        if (info.Amount > 0 && TryGetComponent(out DamageFlash flash))
            flash.Flash();
        if (Current == 0)
        {
            var creature = GetComponent<CreatureEnemy>();
            bool isBoss = (creature != null && creature.Boss) || GetComponent<BossAI>() != null;
            bool isEnemy = isBoss ||
                           creature != null ||
                           GetComponent<EnemyAI>() != null ||
                           GetComponent<RangedEnemyAI>() != null ||
                           GetComponent<DummyEnemy>() != null;

            if (isEnemy)
            {
                bool isElite = !isBoss && (maxHealth >= 100 || gameObject.name.IndexOf("Elite", StringComparison.OrdinalIgnoreCase) >= 0);

                // Balanced gold reward matching Owl Shop (25g/SP)
                int goldReward = isBoss
                    ? UnityEngine.Random.Range(60, 91)
                    : isElite
                        ? UnityEngine.Random.Range(15, 26)
                        : UnityEngine.Random.Range(4, 9);

                var playerObj = GameObject.Find("Player");
                if (playerObj != null && playerObj.TryGetComponent(out PlayerInventory wallet))
                {
                    wallet.AddCoins(goldReward);
                    DungeonDACN.UI.CombatFeelFX.SpawnNumber(transform.position + Vector3.up * 0.7f, goldReward, DungeonDACN.UI.DamageNumberKind.Crit);
                }

                // Balanced item drop chance & tier distribution
                if (DungeonDACN.Inventory.GridInventoryManager.Instance != null)
                {
                    if (isBoss)
                    {
                        int dropCount = UnityEngine.Random.value < 0.5f ? 2 : 1;
                        for (int d = 0; d < dropCount; d++)
                        {
                            int targetTier = UnityEngine.Random.value < 0.60f ? 2 : 3; // 60% Blue, 40% Gold
                            var def = PickItemByTier(targetTier);
                            if (def != null)
                                DungeonDACN.Inventory.BagItemDrop.Spawn(def, transform.position + new Vector3((d - 0.5f) * 0.6f, 0.35f, 0f));
                        }
                    }
                    else
                    {
                        float dropChance = isElite ? 0.55f : 0.22f;
                        if (UnityEngine.Random.value <= dropChance)
                        {
                            float roll = UnityEngine.Random.value;
                            int targetTier;
                            if (isElite)
                                targetTier = roll < 0.45f ? 0 : (roll < 0.85f ? 1 : 2); // 45/40/15
                            else
                                targetTier = roll < 0.75f ? 0 : (roll < 0.97f ? 1 : 2); // 75/22/3

                            var def = PickItemByTier(targetTier);
                            if (def != null)
                                DungeonDACN.Inventory.BagItemDrop.Spawn(def, transform.position + Vector3.up * 0.25f);
                        }
                    }
                }
            }
            Died?.Invoke();
        }
    }

    static DungeonDACN.Inventory.BagItemDefinition PickItemByTier(int targetTier)
    {
        var all = DungeonDACN.Inventory.BagItemCatalog.All;
        if (all == null || all.Count == 0) return DungeonDACN.Inventory.BagItemCatalog.GetRandom();

        var matches = new System.Collections.Generic.List<DungeonDACN.Inventory.BagItemDefinition>();
        for (int i = 0; i < all.Count; i++)
        {
            var d = all[i];
            if (d == null) continue;
            int score = d.BonusDamage * 4 + d.BonusMaxHp + Mathf.RoundToInt(d.CritChancePercent * 3f + d.AttackSpeedPercent * 2f + d.BonusMoveSpeed * 12f)
                      + (d.OnHitValue > 0 ? 18 : 0) + (d.ProcValue > 0 ? 18 : 0);
            int tier = score >= 42 ? 3 : (score >= 28 ? 2 : (score >= 16 ? 1 : 0));
            if (tier == targetTier) matches.Add(d);
        }
        return matches.Count > 0 ? matches[UnityEngine.Random.Range(0, matches.Count)] : DungeonDACN.Inventory.BagItemCatalog.GetRandom();
    }
}
