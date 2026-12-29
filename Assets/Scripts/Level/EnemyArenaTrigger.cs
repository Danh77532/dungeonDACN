using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class EnemyArenaTrigger : MonoBehaviour
{
    [Header("Danh sach quai & cua khoa")]
    [SerializeField] List<Health> arenaEnemies = new List<Health>();
    [SerializeField] GameObject[] arenaDoors;
    [SerializeField] LayerMask playerLayer;

    [Header("Phan thuong khi quet sach phong")]
    [SerializeField] GameObject rewardPrefab;
    [SerializeField] Transform rewardSpawnPoint;

    bool _started;
    bool _cleared;

    internal void AddGuard(Health guard)
    {
        if (guard && !arenaEnemies.Contains(guard)) arenaEnemies.Add(guard);
    }

    void Reset()
    {
        var col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;

        int pLayer = LayerMask.NameToLayer("Player");
        if (pLayer >= 0) playerLayer = 1 << pLayer;
    }

    void Start()
    {
        if (playerLayer.value == 0)
        {
            int pLayer = LayerMask.NameToLayer("Player");
            if (pLayer >= 0) playerLayer = 1 << pLayer;
        }

        SetDoorsActive(false);
    }

    void Update()
    {
        if (!_started || _cleared) return;

        if (AreAllEnemiesDefeated())
            CompleteArena();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (_started || _cleared || other == null) return;
        if (playerLayer.value != 0 && (playerLayer.value & (1 << other.gameObject.layer)) == 0)
            return;

        StartArena();
    }

    void StartArena()
    {
        _started = true;

        foreach (var enemy in arenaEnemies)
        {
            if (enemy != null && !enemy.gameObject.activeSelf)
                enemy.gameObject.SetActive(true);
        }

        if (AreAllEnemiesDefeated())
        {
            CompleteArena();
            return;
        }

        SetDoorsActive(true);
    }

    bool AreAllEnemiesDefeated()
    {
        for (int i = 0; i < arenaEnemies.Count; i++)
        {
            var e = arenaEnemies[i];
            if (e != null && e.Current > 0)
                return false;
        }
        return true;
    }

    void CompleteArena()
    {
        if (_cleared) return;
        _cleared = true;

        SetDoorsActive(false);

        if (rewardPrefab != null)
        {
            Vector3 spawnPos = rewardSpawnPoint != null
                ? rewardSpawnPoint.position
                : transform.position;

            var reward = Instantiate(rewardPrefab, spawnPos, Quaternion.identity);
            if (reward.TryGetComponent(out PickupItem pickup))
                pickup.LaunchPop(new Vector2(0f, 5f));
        }

        if (GameFeelManager.Instance != null)
            GameFeelManager.Instance.DoCameraShake(0.22f);
    }

    void SetDoorsActive(bool active)
    {
        if (arenaDoors == null) return;
        foreach (var door in arenaDoors)
        {
            if (door != null)
                door.SetActive(active);
        }
    }
}
