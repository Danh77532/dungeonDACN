using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class KillZone : MonoBehaviour
{
    [Header("Cau hinh vuc sau")]
    [SerializeField, Range(0.01f, 1f)] float playerFallDamagePercent = 0.15f;
    [SerializeField] float respawnInvincibleTime = 1.0f;
    [SerializeField] int enemyLethalDamage = 99999;
    [SerializeField] LayerMask playerLayer;

    void Reset()
    {
        var col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;

        int pLayer = LayerMask.NameToLayer("Player");
        if (pLayer >= 0) playerLayer = 1 << pLayer;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null) return;

        bool isPlayer = other.CompareTag("Player") ||
                        other.GetComponentInParent<PlayerMovement>() != null ||
                        (playerLayer.value != 0
                            ? (playerLayer.value & (1 << other.gameObject.layer)) != 0
                            : other.gameObject.layer == LayerMask.NameToLayer("Player"));

        if (isPlayer)
        {
            var playerRoot = other.GetComponentInParent<PlayerMovement>()?.gameObject ?? other.transform.root.gameObject;
            var health = playerRoot.GetComponent<Health>() ?? other.GetComponentInParent<Health>();

            if (health != null)
            {
                int fallDamage = Mathf.Max(1, Mathf.RoundToInt(health.Max * playerFallDamagePercent));
                health.TakeDamage(new DamageInfo
                {
                    Amount = fallDamage,
                    Knockback = Vector2.zero,
                    Source = gameObject
                });

                if (health.Current > 0)
                {
                    Vector3 safePos = PitRespawnTracker.GetSafePosition(playerRoot);
                    playerRoot.transform.position = safePos + Vector3.up * 0.2f;
                    if (playerRoot.TryGetComponent(out Rigidbody2D rb))
                        rb.linearVelocity = Vector2.zero;
                    health.SetInvincible(respawnInvincibleTime);
                    DungeonDACN.UI.GameplayNotice.Show($"Rơi xuống vực! -{fallDamage} HP ({Mathf.RoundToInt(playerFallDamagePercent * 100f)}%)");
                }
                else if (GameManager.Instance != null)
                {
                    GameManager.Instance.TriggerGameOver();
                }
            }
            return;
        }

        // Enemies or other damageable objects still die immediately in pits
        var target = other.GetComponentInParent<IDamageable>();
        if (target != null)
        {
            target.TakeDamage(new DamageInfo
            {
                Amount = enemyLethalDamage,
                Knockback = Vector2.zero,
                Source = gameObject
            });
        }
    }
}

/// <summary>
/// Automatically tracks the player's last safe grounded ledge position in every scene
/// so falling into a pit teleports them right back to the nearest safe spot.
/// </summary>
public class PitRespawnTracker : MonoBehaviour
{
    static PitRespawnTracker _instance;
    PlayerMovement _movement;
    Transform _player;
    Vector3 _lastSafePos;
    bool _hasSafePos;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoBootstrap()
    {
        if (_instance != null) return;
        var go = new GameObject("PitRespawnTracker");
        _instance = go.AddComponent<PitRespawnTracker>();
        DontDestroyOnLoad(go);
    }

    void FixedUpdate()
    {
        if (_player == null)
        {
            var p = GameObject.Find("Player");
            if (p == null) return;
            _player = p.transform;
            _movement = p.GetComponent<PlayerMovement>();
            _lastSafePos = _player.position;
            _hasSafePos = true;
        }

        if (_movement != null && _movement.IsGrounded)
        {
            _lastSafePos = _player.position;
            _hasSafePos = true;
        }
    }

    public static Vector3 GetSafePosition(GameObject player)
    {
        if (_instance != null && _instance._hasSafePos && _instance._player == player.transform)
            return _instance._lastSafePos;
        return player != null ? player.transform.position : Vector3.zero;
    }
}
