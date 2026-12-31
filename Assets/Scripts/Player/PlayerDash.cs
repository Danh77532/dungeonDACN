using System.Collections;
using UnityEngine;

[RequireComponent(typeof(PlayerMovement), typeof(Rigidbody2D), typeof(Health))]
public class PlayerDash : MonoBehaviour
{
    [Header("Tham chieu")]
    [SerializeField] PlayerInputReader input;
    [SerializeField] SpriteRenderer sprite;
    [SerializeField] Animator animator;

    [Header("Thong so Dash / Roll")]
    [SerializeField] float dashSpeed = 20f;
    [SerializeField] float dashDuration = 0.18f;
    [SerializeField] float iFrameDuration = 0.25f;
    [SerializeField] float dashCooldown = 0.6f;

    [Header("Hieu ung mo Sprite & Bong mo")]
    [Range(0.2f, 1f)] [SerializeField] float dashAlpha = 0.55f;
    [SerializeField] Color ghostColor = new Color(0.35f, 0.85f, 1f, 0.55f);
    [SerializeField] float ghostInterval = 0.045f;
    [SerializeField] float ghostFadeTime = 0.16f;

    static readonly int SlideHash = Animator.StringToHash("Player_Slide");
    static readonly int IdleHash = Animator.StringToHash("Player_Idle");

    PlayerMovement _movement;
    Rigidbody2D _rb;
    Health _health;
    float _baseGravity;
    float _nextDashTime;
    int _playerLayer;
    int _enemyLayer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetLayerCollision()
    {
        int p = LayerMask.NameToLayer("Player");
        int e = LayerMask.NameToLayer("Enemy");
        if (p >= 0 && e >= 0)
            Physics2D.IgnoreLayerCollision(p, e, false);
    }

    void Awake()
    {
        _movement = GetComponent<PlayerMovement>();
        _rb = GetComponent<Rigidbody2D>();
        _health = GetComponent<Health>();
        _baseGravity = _rb.gravityScale;

        if (input == null) input = GetComponent<PlayerInputReader>();
        if (sprite == null) sprite = GetComponentInChildren<SpriteRenderer>();
        if (animator == null) animator = GetComponentInChildren<Animator>();

        _playerLayer = LayerMask.NameToLayer("Player");
        _enemyLayer = LayerMask.NameToLayer("Enemy");
    }

    void OnEnable()
    {
        if (input != null) input.DashPressed += TryDash;
    }

    void OnDisable()
    {
        if (input != null) input.DashPressed -= TryDash;
        ForceEndDash();
    }

    public float EffectiveCooldown
    {
        get
        {
            var hub = HubProgressionManager.Instance;
            return dashCooldown * (hub && RealmMap.UsesHero(gameObject.scene) ? 1f - .08f * hub.DashLevel : 1f);
        }
    }

    void TryDash()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsPausedOrEnded) return;
        if (_movement.IsDashing || _health.Current <= 0) return;
        if (Time.time < _nextDashTime) return;

        StartCoroutine(DashRoutine());
    }

    IEnumerator DashRoutine()
    {
        _movement.IsDashing = true;
        _nextDashTime = Time.time + EffectiveCooldown;

        _health.SetInvincible(iFrameDuration);
        SetEnemyPassThrough(true);
        SetSpriteAlpha(dashAlpha);

        int dir = Mathf.Abs(input.Move) > 0.01f
            ? (input.Move > 0f ? 1 : -1)
            : _movement.FacingDirection;

        _baseGravity = _rb.gravityScale > 0f ? _rb.gravityScale : _baseGravity;
        _rb.gravityScale = 0f;

        if (animator != null && animator.HasState(0, SlideHash))
            animator.Play(SlideHash, 0, 0f);

        float elapsed = 0f;
        float nextGhost = 0f;
        var waitFixed = new WaitForFixedUpdate();

        while (elapsed < dashDuration && _health.Current > 0)
        {
            _rb.linearVelocity = new Vector2(dir * dashSpeed, 0f);

            if (elapsed >= nextGhost)
            {
                SpawnGhost();
                nextGhost += ghostInterval;
            }

            elapsed += Time.fixedDeltaTime;
            yield return waitFixed;
        }

        if (animator != null && animator.HasState(0, IdleHash))
            animator.Play(IdleHash, 0, 0f);

        _rb.gravityScale = _baseGravity;
        _rb.linearVelocity = new Vector2(dir * 6f, 0f);
        SetSpriteAlpha(1f);
        SetEnemyPassThrough(false);
        _movement.IsDashing = false;
    }

    void ForceEndDash()
    {
        if (_rb != null && _baseGravity > 0f)
            _rb.gravityScale = _baseGravity;
        SetSpriteAlpha(1f);
        SetEnemyPassThrough(false);
        if (_movement != null)
            _movement.IsDashing = false;
    }

    void SetSpriteAlpha(float alpha)
    {
        if (sprite == null) return;
        Color c = sprite.color;
        c.a = alpha;
        sprite.color = c;
    }

    void SetEnemyPassThrough(bool ignore)
    {
        if (_playerLayer >= 0 && _enemyLayer >= 0)
            Physics2D.IgnoreLayerCollision(_playerLayer, _enemyLayer, ignore);
    }

    void SpawnGhost()
    {
        if (sprite == null || sprite.sprite == null) return;

        var ghostGo = new GameObject("DashGhost");
        ghostGo.transform.SetPositionAndRotation(sprite.transform.position, sprite.transform.rotation);
        ghostGo.transform.localScale = sprite.transform.lossyScale;

        var sr = ghostGo.AddComponent<SpriteRenderer>();
        sr.sprite = sprite.sprite;
        sr.flipX = sprite.flipX;
        sr.flipY = sprite.flipY;
        sr.sortingLayerID = sprite.sortingLayerID;
        sr.sortingOrder = sprite.sortingOrder - 1;
        sr.color = ghostColor;

        StartCoroutine(FadeGhost(sr));
    }

    IEnumerator FadeGhost(SpriteRenderer sr)
    {
        float t = 0f;
        Color startCol = sr.color;
        while (t < ghostFadeTime && sr != null)
        {
            t += Time.deltaTime;
            float a = Mathf.Lerp(startCol.a, 0f, t / ghostFadeTime);
            sr.color = new Color(startCol.r, startCol.g, startCol.b, a);
            yield return null;
        }
        if (sr != null)
            Destroy(sr.gameObject);
    }
}
