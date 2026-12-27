using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

[Serializable]
public sealed class WaveData
{
    [Header("Moi phan tu tao mot quai, dung luan phien cac diem sinh")]
    public GameObject[] enemyPrefabs = Array.Empty<GameObject>();
    public Transform[] spawnPoints = Array.Empty<Transform>();
    [Min(0.01f)] public float hpMultiplier = 1f;
    [Min(0f)] public float dmgMultiplier = 1f;
    public bool spawnAsElite;
    [NonSerialized] internal Health[] reserve;
    [Min(0f)] public float delayBeforeWave = 1.5f;
}

[DisallowMultipleComponent, RequireComponent(typeof(Collider2D))]
public sealed class MultiWaveArena : MonoBehaviour
{
    [Header("Vung kich hoat va cua chan")]
    [SerializeField] LayerMask playerLayer;
    [SerializeField] GameObject[] arenaDoors = Array.Empty<GameObject>();

    [Header("Cac dot quai")]
    [SerializeField] List<WaveData> waves = new List<WaveData>();
    [SerializeField] TMP_Text waveText;

    [Header("Phan thuong sau dot cuoi")]
    [SerializeField] GameObject rewardPrefab;
    [SerializeField] Transform rewardSpawnPoint;

    readonly List<Health> living = new List<Health>();
    int index = -1;
    float delay;
    bool waiting, cleared, spawned;

    DungeonRun campaign;
    Action onReward;
    GameObject entrance, exitBarrier;

    // 0 la cho vao. So le la dem nguoc, so chan la dang danh, 7 la da xong.
    internal byte Phase => (byte)(cleared ? 2 * waves.Count + 1 : index < 0 ? 0 : 2 * index + (waiting ? 1 : 2));
    internal bool Cleared => cleared;
    internal string Status => index < 0 || cleared ? "" :
        $"Đợt {index + 1}/{waves.Count}" + (waiting ? "  ·  Chuẩn bị" : "");

    internal void Configure(DungeonRun run, List<WaveData> rounds, GameObject entry, GameObject exit,
        bool completed, Action reward)
    {
        campaign = run;
        waves = rounds;
        entrance = entry;
        exitBarrier = exit;
        arenaDoors = new[] { entry, exit };
        cleared = completed;
        onReward = reward;
        SetDoors(false);
        RefreshBarriers();
    }

    // May khach chi hien dot ma chu phong da cho phep, ke ca khi vao muon.
    internal void SyncPhase(byte phase)
    {
        if (!campaign || !campaign.Client || cleared || phase <= Phase || phase > waves.Count * 2 + 1) return;
        if (phase == waves.Count * 2 + 1)
        {
            Complete();
            return;
        }
        index = (phase - 1) / 2;
        waiting = (phase & 1) != 0;
        living.Clear();
        SetDoors(true);
        if (!waiting) SpawnWave(waves[index]);
        else delay = waves[index].delayBeforeWave;
    }

    void Reset()
    {
        if (TryGetComponent(out Collider2D area)) area.isTrigger = true;
        playerLayer = LayerMask.GetMask("Player");
    }

    void OnEnable()
    {
        SetDoors(index >= 0 && !cleared);
        if (waveText) waveText.text = index >= 0 && !cleared ? WaveLabel() : "";
    }

    void OnDisable()
    {
        SetDoors(false);
        if (waveText) waveText.text = "";
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!isActiveAndEnabled || index >= 0 || cleared || !other || waves == null || waves.Count == 0) return;
        if (campaign && campaign.Client) return;
        if (playerLayer.value != 0 && (playerLayer.value & (1 << other.gameObject.layer)) == 0) return;
        bool remote = other.GetComponentInParent<DungeonDACN.Networking.RemotePlayerAvatar>();
        if (remote ? !campaign : !other.GetComponentInParent<PlayerMovement>() && !other.CompareTag("Player")) return;

        BeginNextWave();
        if (!cleared) SetDoors(true);
    }

    string WaveLabel() => $"Dot {index + 1}/{waves.Count}";

    void BeginNextWave()
    {
        while (++index < waves.Count)
        {
            var wave = waves[index];
            if (wave == null) continue;
            if (wave.reserve != null)
            {
                if (!Array.Exists(wave.reserve, h => h && h.Current > 0)) continue;
            }
            else if (wave.enemyPrefabs == null || wave.enemyPrefabs.Length == 0) continue;
            if (waveText) waveText.text = WaveLabel();
            delay = Mathf.Max(0f, wave.delayBeforeWave);
            waiting = true;
            return;
        }

        Complete();
    }

    void Complete()
    {
        if (cleared) return;
        cleared = true;
        SetDoors(false);
        if (waveText) waveText.text = "";
        onReward?.Invoke();
        if (!spawned) return;
        if (rewardPrefab)
        {
            Vector3 position = rewardSpawnPoint ? rewardSpawnPoint.position : transform.position;
            var reward = Instantiate(rewardPrefab, position, Quaternion.identity);
            if (reward.TryGetComponent(out PickupItem pickup)) pickup.LaunchPop(Vector2.up * 5f);
        }
        if (GameFeelManager.Instance) GameFeelManager.Instance.DoCameraShake(0.22f);
    }

    void Update()
    {
        if (cleared || Time.timeScale <= 0f) return;
        if (campaign) RefreshBarriers();
        if (index < 0) return;
        if (campaign && campaign.Client) return;
        if (waiting)
        {
            delay -= Time.deltaTime;
            if (delay > 0f) return;
            waiting = false;
            SpawnWave(waves[index]);
        }

        // Theo doi ca quai bi huy tu ben ngoai va quai da chet dang phat hoat anh.
        for (int i = living.Count - 1; i >= 0; --i)
            if (!living[i] || living[i].Current <= 0) living.RemoveAt(i);
        if (living.Count == 0) BeginNextWave();
    }

    void SpawnWave(WaveData wave)
    {
        if (wave == null) return;
        // Cac vi tri da duoc cap ma mang tu luc dung tang.
        if (wave.reserve != null)
        {
            foreach (var unit in wave.reserve)
            {
                if (!unit || unit.Current <= 0) continue;
                unit.gameObject.SetActive(true);
                living.Add(unit);
                spawned = true;
            }
            return;
        }
        if (wave.enemyPrefabs == null) return;
        var points = wave.spawnPoints;
        for (int i = 0; i < wave.enemyPrefabs.Length; ++i)
        {
            var prefab = wave.enemyPrefabs[i];
            if (!prefab || !prefab.TryGetComponent(out Health template))
            {
                Debug.LogWarning($"Dot {index + 1}: thieu prefab hoac Health o goc tai o {i}.", this);
                continue;
            }

            Transform point = points != null && points.Length > 0 ? points[i % points.Length] : null;
            Vector3 position = point ? point.position : transform.position;
            var enemy = Instantiate(template, position, prefab.transform.rotation);
            if (!enemy.gameObject.activeSelf) enemy.gameObject.SetActive(true);
            if (!enemy.TryGetComponent(out EnemyStatsApplier stats))
                stats = enemy.gameObject.AddComponent<EnemyStatsApplier>();
            stats.ApplyScaling(wave.hpMultiplier, wave.dmgMultiplier, wave.spawnAsElite);
            living.Add(enemy);
            spawned = true;
        }
    }

    // Nguoi den muon hoac tai diem luu cu o phia ben kia cua van vao duoc.
    void RefreshBarriers()
    {
        if (!campaign || !campaign.hero || cleared) return;
        float x = campaign.hero.transform.position.x;
        if (entrance) Toggle(entrance, index >= 0 && (x > entrance.transform.position.x + 1.2f || entrance.activeSelf && x > entrance.transform.position.x - 1.2f));
        if (exitBarrier) Toggle(exitBarrier, x < exitBarrier.transform.position.x - 1.2f || exitBarrier.activeSelf && x < exitBarrier.transform.position.x + 1.2f);

        static void Toggle(GameObject gate, bool close)
        {
            if (gate.activeSelf != close) gate.SetActive(close);
        }
    }

    void SetDoors(bool locked)
    {
        if (locked && campaign) { RefreshBarriers(); return; }
        if (arenaDoors == null) return;
        foreach (var door in arenaDoors)
            if (door && !transform.IsChildOf(door.transform)) door.SetActive(locked);
    }
}
