using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Health))]
public class RangedEnemyAI : MonoBehaviour
{
    [Header("Tham chieu")]
    [SerializeField] Transform wallCheck;
    [SerializeField] Transform ledgeCheck;
    [SerializeField] Transform firePoint;
    [SerializeField] Projectile projectilePrefab;
    [SerializeField] SpriteRenderer sprite;
    [SerializeField] LayerMask groundLayer;
    [SerializeField] LayerMask playerLayer;

    [Header("Di chuyen & Phat hien")]
    [SerializeField] float patrolSpeed = 1.8f;
    [SerializeField] float detectRange = 8f;
    [SerializeField] float loseRange = 11f;

    [Header("Ban dan")]
    [SerializeField] float windupTime = 0.4f;
    [SerializeField] float fireCooldown = 1.8f;

    [Header("Bi danh")]
    [SerializeField] float hurtTime = 0.25f;

    [Header("Chi de xem khi Play")]
    [SerializeField] EnemyState _state = EnemyState.Patrol;

    internal Projectile Ammunition => projectilePrefab;
    public EnemyState CurrentState => _state;

    Rigidbody2D _rb;
    Health _health;
    Transform _target;
    Coroutine _shootRoutine;
    Color _baseColor = Color.white;
    int _facing = 1;
    float _hurtTimer;
    float _nextFireTime;

    void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _health = GetComponent<Health>();
        if (sprite == null) sprite = GetComponent<SpriteRenderer>();
        if (sprite != null) _baseColor = sprite.color;
    }

    void OnEnable()
    {
        _health.Damaged += OnDamaged;
        _health.Died += OnDied;
    }

    void OnDisable()
    {
        _health.Damaged -= OnDamaged;
        _health.Died -= OnDied;
    }

    void FixedUpdate()
    {
        switch (_state)
        {
            case EnemyState.Patrol: DoPatrol(); break;
            case EnemyState.Chase: DoAim(); break;
            case EnemyState.Attack: Move(0f); break;
            case EnemyState.Hurt: DoHurt(); break;
            case EnemyState.Dead: break;
        }
    }

    void DoPatrol()
    {
        if (FindPlayer()) { _state = EnemyState.Chase; return; }

        if (IsBlocked()) Flip(-_facing);
        Move(patrolSpeed * _facing);
    }

    void DoAim()
    {
        if (_target == null || !IsTargetAlive() ||
            Vector2.Distance(transform.position, _target.position) > loseRange)
        {
            _target = null;
            _state = EnemyState.Patrol;
            return;
        }

        Move(0f);

        float dx = _target.position.x - transform.position.x;
        if (Mathf.Abs(dx) > 0.1f && Mathf.Sign(dx) != _facing)
            Flip((int)Mathf.Sign(dx));

        if (Time.time >= _nextFireTime)
            _shootRoutine = StartCoroutine(ShootRoutine());
    }

    void DoHurt()
    {
        _hurtTimer -= Time.fixedDeltaTime;
        if (_hurtTimer <= 0f)
            _state = _target != null ? EnemyState.Chase : EnemyState.Patrol;
    }

    IEnumerator ShootRoutine()
    {
        _state = EnemyState.Attack;

        if (sprite != null) sprite.color = Color.yellow; // Nhay vang bao hieu sap ban
        yield return new WaitForSeconds(windupTime);
        if (sprite != null) sprite.color = _baseColor;

        if (_target != null && projectilePrefab != null && firePoint != null)
        {
            Vector2 dir = (_target.position - firePoint.position).normalized;
            var proj = Instantiate(projectilePrefab, firePoint.position, Quaternion.identity);
            proj.Launch(dir, gameObject);
        }

        _nextFireTime = Time.time + EnemyStatsApplier.Cooldown(this, fireCooldown);
        _shootRoutine = null;
        _state = EnemyState.Chase;
    }

    void OnDamaged(DamageInfo info)
    {
        if (_state == EnemyState.Dead) return;

        if (_shootRoutine != null)
        {
            StopCoroutine(_shootRoutine);
            _shootRoutine = null;
            if (sprite != null) sprite.color = _baseColor;
        }
        if (info.Source != null) _target = info.Source.transform;

        _rb.linearVelocity = info.Knockback;
        _hurtTimer = hurtTime;
        _state = EnemyState.Hurt;
        if (!TryGetComponent(out DamageFlash flash) || !flash.isActiveAndEnabled)
            StartCoroutine(Flash());
    }

    void OnDied()
    {
        _state = EnemyState.Dead;
        Destroy(gameObject);
    }

    IEnumerator Flash()
    {
        if (sprite != null) sprite.color = Color.red;
        yield return new WaitForSeconds(0.1f);
        if (sprite != null) sprite.color = _baseColor;
    }

    bool FindPlayer()
    {
        var hit = Physics2D.OverlapCircle(transform.position, detectRange, playerLayer);
        if (hit == null) return false;
        _target = hit.transform;
        return IsTargetAlive();
    }

    bool IsTargetAlive()
    {
        return _target != null &&
               _target.TryGetComponent(out Health h) && h.Current > 0;
    }

    bool IsBlocked()
    {
        bool wall = wallCheck != null && Physics2D.OverlapCircle(wallCheck.position, 0.1f, groundLayer);
        bool ground = ledgeCheck == null || Physics2D.Raycast(ledgeCheck.position, Vector2.down, 1f, groundLayer);
        return wall || !ground;
    }

    void Move(float x) => _rb.linearVelocity = new Vector2(EnemyStatsApplier.Speed(this, x), _rb.linearVelocity.y);

    void Flip(int dir)
    {
        _facing = dir;
        var scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * dir;
        transform.localScale = scale;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectRange);
        Gizmos.color = Color.gray;
        Gizmos.DrawWireSphere(transform.position, loseRange);
        if (firePoint != null)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(firePoint.position, 0.15f);
        }
    }
}