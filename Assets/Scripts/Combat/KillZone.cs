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
            HandlePlayerFall(playerRoot, health, gameObject, playerFallDamagePercent, respawnInvincibleTime);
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

    static float _lastFallTime = -10f;

    /// <summary>
    /// Shared pit fall handler used by KillZone, GameManager, and RealmSession.
    /// Deals % max HP damage and teleports player back to the nearest safe ledge;
    /// only triggers Game Over when HP reaches 0.
    /// </summary>
    public static void HandlePlayerFall(GameObject playerRoot, Health health, GameObject source, float fallDamagePercent = 0.15f, float invincTime = 1.0f)
    {
        if (playerRoot == null || health == null || health.Current <= 0) return;
        if (Time.unscaledTime - _lastFallTime < 0.35f) return;
        _lastFallTime = Time.unscaledTime;

        int fallDamage = Mathf.Max(1, Mathf.RoundToInt(health.Max * fallDamagePercent));
        health.TakeDamage(new DamageInfo
        {
            Amount = fallDamage,
            Knockback = Vector2.zero,
            Source = source
        });

        if (health.Current > 0)
        {
            Vector3 safePos = PitRespawnTracker.GetSafePosition(playerRoot) + Vector3.up * 0.55f;
            playerRoot.transform.position = safePos;
            if (playerRoot.TryGetComponent(out Rigidbody2D rb))
            {
                rb.position = safePos;
                rb.linearVelocity = Vector2.zero;
            }
            health.SetInvincible(invincTime);
            DungeonDACN.UI.GameplayNotice.Show($"Rơi xuống vực! -{fallDamage} HP ({Mathf.RoundToInt(fallDamagePercent * 100f)}%)");
        }
        else if (RealmSession.Instance != null)
        {
            RealmSession.Instance.TriggerGameOver();
        }
        else if (GameManager.Instance != null)
        {
            GameManager.Instance.TriggerGameOver();
        }
    }
}

/// <summary>
/// Automatically tracks the player's last safe grounded position in every scene
/// (checking solid ground under center, left, and right feet so ledge overhangs are never saved).
/// </summary>
public class PitRespawnTracker : MonoBehaviour
{
    static PitRespawnTracker _instance;
    PlayerMovement _movement;
    Transform _player;
    Vector3 _lastSafePos;
    bool _hasSafePos;
    int _groundMask;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoBootstrap()
    {
        if (_instance != null) return;
        var go = new GameObject("PitRespawnTracker");
        _instance = go.AddComponent<PitRespawnTracker>();
        DontDestroyOnLoad(go);
    }

    void Awake()
    {
        int g = LayerMask.NameToLayer("Ground");
        _groundMask = g >= 0 ? (1 << g) : ~0;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        if (_instance == this)
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            _instance = null;
        }
    }

    void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        _player = null;
        _movement = null;
        _hasSafePos = false;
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

        if (_movement != null && _movement.IsGrounded && HasSolidFooting(_player.position))
        {
            _lastSafePos = _player.position;
            _hasSafePos = true;
        }
    }

    bool HasSolidFooting(Vector3 pos)
    {
        // Require solid ground under center, left (-0.4f), and right (+0.4f) so we never save a point hanging off a ledge.
        const float rayLen = 1.6f;
        Vector2 origin = pos;
        return Physics2D.Raycast(origin, Vector2.down, rayLen, _groundMask).collider != null &&
               Physics2D.Raycast(origin + new Vector2(-0.42f, 0f), Vector2.down, rayLen, _groundMask).collider != null &&
               Physics2D.Raycast(origin + new Vector2(0.42f, 0f), Vector2.down, rayLen, _groundMask).collider != null;
    }

    public static Vector3 GetSafePosition(GameObject player)
    {
        if (_instance != null && _instance._hasSafePos && _instance._player == player.transform)
            return _instance._lastSafePos;
        return player != null ? player.transform.position : Vector3.zero;
    }
}
