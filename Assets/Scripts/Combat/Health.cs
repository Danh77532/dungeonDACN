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
        Current = Mathf.Max(0, Current - info.Amount);

        if (hitVfxPrefab != null)
        {
            var vfx = Instantiate(hitVfxPrefab, transform.position, Quaternion.identity);
            Destroy(vfx, hitVfxLifetime);
        }

        if (info.Amount > 0 && damageTextPrefab != null &&
            damageTextPrefab.TryGetComponent(out FloatingDamageText template))
        {
            var text = Instantiate(template, transform.position + damageTextOffset, Quaternion.identity);
            text.Show(info.Amount, info.Amount >= strongHitThreshold);
        }

        else if (info.Amount > 0 && (GetComponent<CreatureEnemy>() || (DungeonRun.Current && (GetComponent<NightGuard>() || GetComponent<BossAI>()))))
            FloatingDamageText.Spawn(transform.position + damageTextOffset, info.Amount, info.Amount >= strongHitThreshold);

        Changed?.Invoke(Current, maxHealth);
        Damaged?.Invoke(info);
        if (info.Amount > 0 && TryGetComponent(out DamageFlash flash))
            flash.Flash();
        if (Current == 0)
        {
            if (DungeonDACN.Inventory.GridInventoryManager.Instance != null &&
                (GetComponent<EnemyAI>() != null ||
                 GetComponent<RangedEnemyAI>() != null ||
                 GetComponent<BossAI>() != null ||
                 GetComponent<DummyEnemy>() != null ||
                 GetComponent<CreatureEnemy>() != null))
            {
                var def = DungeonDACN.Inventory.BagItemCatalog.GetRandom();
                if (def != null)
                    DungeonDACN.Inventory.BagItemDrop.Spawn(def, transform.position + Vector3.up * 0.25f);
            }
            Died?.Invoke();
        }
    }
}
