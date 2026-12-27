using System.Collections.Generic;
using TMPro;
using UnityEngine;
using DungeonDACN.Inventory;

[DisallowMultipleComponent]
public sealed class TowerAscentManager : MonoBehaviour
{
    const string UnlockKey = "TowerUnlocked";
    public static bool IsUnlocked => PlayerPrefs.GetInt(UnlockKey, 0) == 1;

    public static void UnlockTowerMode()
    {
        if (IsUnlocked) return;
        PlayerPrefs.SetInt(UnlockKey, 1);
        PlayerPrefs.Save();
    }

    [Header("Dau truong va vi tri sinh quai")]
    [SerializeField, Min(1)] int totalFloors = 5;
    [SerializeField] Health playerHealth;
    [SerializeField] GameObject[] enemyPrefabs;
    [SerializeField] Transform[] spawnPoints;
    [SerializeField] GameObject bossPrefab;
    [SerializeField] Transform bossSpawnPoint;

    [Header("Giao dien thu thach")]
    [SerializeField] TMP_Text floorBanner;
    [SerializeField] GameObject bannerFrame;
    [SerializeField] HealthBarUI bossBar;
    [SerializeField] GraduationCertificateUI certificate;

    public int currentFloor { get; private set; }
    public float elapsedTime { get; private set; }
    public int enemiesDefeated { get; private set; }
    public int damageTakenCount { get; private set; }

    readonly List<Health> living = new();
    readonly List<GameObject> enemies = new();
    readonly List<Transform> points = new();
    EnemyCombatProfile normal, elite, boss;
    Projectile ammo;
    int expectedKills;
    float rest;
    bool finished;

    internal static float HealthScale(int floor) => 1.3f + (floor - 1) * .30f;
    internal static float DamageScale(int floor) => 1.25f + (floor - 1) * .20f;

    void Start()
    {
        totalFloors = Mathf.Max(1, totalFloors);
        if (!playerHealth)
        {
            var player = GameObject.Find("Player");
            if (player) player.TryGetComponent(out playerHealth);
        }
        if (!certificate) certificate = FindAnyObjectByType<GraduationCertificateUI>(FindObjectsInactive.Include);
        if (spawnPoints != null)
            foreach (var point in spawnPoints)
                if (point && !points.Contains(point)) points.Add(point);
        if (enemyPrefabs != null)
            foreach (var prefab in enemyPrefabs)
            {
                if (!prefab || !prefab.GetComponent<Health>()) continue;
                enemies.Add(prefab);
                if (prefab.TryGetComponent(out RangedEnemyAI bow)) ammo = bow.Ammunition;
            }

        if (!playerHealth || !bossPrefab || !bossPrefab.GetComponent<Health>() ||
            (!bossSpawnPoint && points.Count == 0) ||
            (totalFloors > 1 && (points.Count == 0 || enemies.Count == 0)))
        {
            Debug.LogError("Thieu Player, diem sinh hoac prefab co Health o goc.", this);
            enabled = false;
            return;
        }

        normal = Resources.Load<EnemyCombatProfile>("Combat/Normal");
        elite = Resources.Load<EnemyCombatProfile>("Combat/Elite");
        boss = Resources.Load<EnemyCombatProfile>("Combat/Boss");
        if (GridInventoryManager.Instance) GridInventoryManager.Instance.RecalculateStats();
        if (bossBar) bossBar.gameObject.SetActive(false);
        if (certificate) certificate.Hide();
        playerHealth.Damaged += OnPlayerHit;
        PrepareFloor();
    }

    void OnDestroy()
    {
        if (playerHealth) playerHealth.Damaged -= OnPlayerHit;
        foreach (var unit in living)
            if (unit) unit.Died -= OnEnemyDied;
    }

    void OnPlayerHit(DamageInfo hit)
    {
        if (!finished && hit.Amount > 0) damageTakenCount++;
    }

    void OnEnemyDied()
    {
        if (!finished) enemiesDefeated++;
    }

    void PrepareFloor()
    {
        currentFloor++;
        if (currentFloor > 1)
            playerHealth.Heal(Mathf.RoundToInt(playerHealth.MaxHealth * .30f));
        rest = 3f;
        if (bannerFrame) bannerFrame.SetActive(true);
        if (floorBanner)
        {
            floorBanner.text = $"TẦNG {currentFloor} / {totalFloors}  ·  CHẾ ĐỘ KHÓ";
            floorBanner.gameObject.SetActive(true);
        }
    }

    void Update()
    {
        if (finished || !playerHealth || playerHealth.Current <= 0 || Time.timeScale <= 0f) return;
        elapsedTime += Time.deltaTime;
        if (rest > 0)
        {
            rest -= Time.deltaTime;
            if (rest > 0) return;
            if (bannerFrame) bannerFrame.SetActive(false);
            if (floorBanner) floorBanner.gameObject.SetActive(false);
            SpawnFloor();
            return;
        }

        for (int i = living.Count - 1; i >= 0; i--)
        {
            var unit = living[i];
            if (unit && unit.Current > 0) continue;
            if (unit) unit.Died -= OnEnemyDied;
            living.RemoveAt(i);
        }
        if (living.Count != 0) return;
        // Khong trao chung chi neu quai bien mat ma chua bi danh bai.
        if (enemiesDefeated != expectedKills)
        {
            Debug.LogError("Quai bi huy ngoai luong chien dau. Kiem tra dau truong.", this);
            enabled = false;
            return;
        }
        if (currentFloor < totalFloors) PrepareFloor();
        else Graduate();
    }

    void SpawnFloor()
    {
        bool final = currentFloor == totalFloors;
        int count = final ? 1 : Mathf.Min(points.Count, currentFloor + 1);
        expectedKills += count;
        for (int i = 0; i < count; i++)
        {
            var point = final && bossSpawnPoint ? bossSpawnPoint : points[i];
            var prefab = final ? bossPrefab : enemies[i % enemies.Count];
            if (!prefab || !point)
            {
                Debug.LogError("Mat tham chieu diem sinh hoac prefab.", this);
                enabled = false;
                return;
            }
            bool veteran = i == 0 && (final || currentFloor >= 3);
            Health unit;
            if (!final && (prefab.GetComponent<EnemyAI>() || prefab.GetComponent<RangedEnemyAI>()))
                unit = NightGuard.Spawn(prefab, transform, point.position, playerHealth, ammo, veteran);
            else
            {
                var obj = Instantiate(prefab, point.position, prefab.transform.rotation);
                obj.SetActive(true);
                unit = obj.GetComponent<Health>();
            }
            if (!unit) continue;
            if (!unit.TryGetComponent(out EnemyStatsApplier stats))
                stats = unit.gameObject.AddComponent<EnemyStatsApplier>();
            var profile = final ? boss : veteran ? elite : normal;
            if (profile) stats.profile = profile;
            stats.ApplyScaling(HealthScale(currentFloor), DamageScale(currentFloor), veteran);
            if (final && unit.TryGetComponent(out BossAI lord) && !unit.GetComponent<NightArmor>())
                lord.EquipScythe();
            if (final && bossBar)
            {
                bossBar.gameObject.SetActive(true);
                bossBar.SetTarget(unit);
            }
            unit.Died += OnEnemyDied;
            living.Add(unit);
        }
    }

    void Graduate()
    {
        finished = true;
        if (bossBar) bossBar.gameObject.SetActive(false);
        if (!certificate)
        {
            Debug.LogWarning("Chua gan bang tot nghiep. Dung bang chien thang mac dinh.", this);
            if (GameManager.Instance) GameManager.Instance.TriggerVictory();
            return;
        }
        if (GameManager.Instance) GameManager.Instance.FinishTower();
        else Time.timeScale = 0f;
        certificate.Show(elapsedTime, enemiesDefeated, damageTakenCount);
    }
}
