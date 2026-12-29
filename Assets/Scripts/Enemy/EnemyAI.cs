using System.Collections;
using UnityEngine;

public enum EnemyState { Patrol, Chase, Attack, Hurt, Dead }

[RequireComponent(typeof(Rigidbody2D), typeof(Health))]
public class EnemyAI : MonoBehaviour
{
    [Header("Tham chieu")]
    [SerializeField] Transform wallCheck;
    [SerializeField] Transform ledgeCheck;
    [SerializeField] Transform attackPoint;
    [SerializeField] SpriteRenderer sprite;
    [SerializeField] LayerMask groundLayer;
    [SerializeField] LayerMask playerLayer;

    [Header("Di chuyen")]
    [SerializeField] float patrolSpeed = 2f;
    [SerializeField] float chaseSpeed = 4f;

    [Header("Gioi han di chuyen ngang (bo trong neu khong dung)")]
    [SerializeField] Vector2 horizontalLimits;

    [Header("Phat hien")]
    [SerializeField] float detectRange = 6f;   // thay Player trong tam nay thi duoi
    [SerializeField] float loseRange = 9f;     // Player chay xa hon thi bo cuoc
    [SerializeField] float attackRange = 1.2f; // vao tam nay thi danh

    [Header("Tan cong")]
    [SerializeField] int attackDamage = 10;
    [SerializeField] float attackRadius = 0.7f;
    [SerializeField] float windupTime = 0.35f;
    [SerializeField] float recoverTime = 0.5f;
    [SerializeField] float attackCooldown = 1f;
    [SerializeField] float knockbackForce = 7f;

    [Header("Bi danh")]
    [SerializeField] float hurtTime = 0.3f;

    [Header("Bien the Khien chan truoc (Dead Cells)")]
    [SerializeField] bool hasFrontShield;
    [SerializeField] float shieldTurnDelay = 0.45f;
    [SerializeField] GameObject shieldVisual;
    [SerializeField] ParticleSystem shieldSparks;

    [Header("Chi de xem khi Play")]
    [SerializeField] EnemyState _state = EnemyState.Patrol;
    public EnemyState CurrentState => _state;

    public EnemyState CurrentState => _state;
    public bool HasFrontShield => hasFrontShield;

    Rigidbody2D _rb;
    Health _health;
    Transform _target;
    Coroutine _attackRoutine;
    int _facing = 1;
    float _hurtTimer;
    float _nextAttackTime;
    float _turnTimer;
    EnemyAlertUI _alertUI;

    void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _health = GetComponent<Health>();
        _alertUI = GetComponent<EnemyAlertUI>();
        if (sprite == null) sprite = GetComponent<SpriteRenderer>();
        if (shieldVisual != null) shieldVisual.SetActive(hasFrontShield);
    }

    void OnEnable()
    {
        _health.DamageFilter += FilterFrontShieldDamage;
        _health.Damaged += OnDamaged;
        _health.Died += OnDied;
    }

    void OnDisable()
    {
        _health.DamageFilter -= FilterFrontShieldDamage;
        _health.Damaged -= OnDamaged;
        _health.Died -= OnDied;
    }

    void FixedUpdate()
    {
        switch (_state)
        {
            case EnemyState.Patrol: DoPatrol(); break;
            case EnemyState.Chase:  DoChase();  break;
            case EnemyState.Attack: Move(0f);   break;
            case EnemyState.Hurt:   DoHurt();   break;
            case EnemyState.Dead:   break;
        }
    }

    // ---------- Cac trang thai ----------

    void DoPatrol()
    {
        if (FindPlayer()) { _state = EnemyState.Chase; return; }

        if (IsBlocked()) Flip(-_facing);
        Move(patrolSpeed * _facing);
    }

    void DoChase()
    {
        if (_target == null || !IsTargetAlive() ||
            Vector2.Distance(transform.position, _target.position) > loseRange)
        {
            _target = null;
            _state = EnemyState.Patrol;
            return;
        }

        float dx = _target.position.x - transform.position.x;
        if (Mathf.Abs(dx) > 0.1f && Mathf.Sign(dx) != _facing)
        {
            if (hasFrontShield)
            {
                _turnTimer += Time.fixedDeltaTime;
                if (_turnTimer >= shieldTurnDelay)
                {
                    _turnTimer = 0f;
                    Flip((int)Mathf.Sign(dx));
                }
            }
            else
            {
                Flip((int)Mathf.Sign(dx));
            }
        }
        else
        {
            _turnTimer = 0f;
        }

        if (Mathf.Abs(dx) <= attackRange)
        {
            Move(0f);
            if (Time.time >= _nextAttackTime)
                _attackRoutine = StartCoroutine(AttackRoutine());
            return;
        }

        if (IsBlocked()) Move(0f);
        else Move(chaseSpeed * _facing);
    }

    void DoHurt()
    {
        _hurtTimer -= Time.fixedDeltaTime;
        if (_hurtTimer <= 0f)
            _state = _target != null ? EnemyState.Chase : EnemyState.Patrol;
    }

    IEnumerator AttackRoutine()
    {
        _state = EnemyState.Attack;

        if (sprite != null) sprite.color = Color.yellow;               // bao hieu cho nguoi choi ne
        yield return new WaitForSeconds(windupTime);
        if (sprite != null) sprite.color = Color.white;

        var hits = attackPoint != null
            ? Physics2D.OverlapCircleAll(attackPoint.position, attackRadius, playerLayer)
            : System.Array.Empty<Collider2D>();
        foreach (var hit in hits)
        {
            if (!hit.TryGetComponent(out IDamageable target)) continue;
            float dir = Mathf.Sign(hit.transform.position.x - transform.position.x);
            target.TakeDamage(new DamageInfo
            {
                Amount = EnemyStatsApplier.Hit(this, target, attackDamage),
                Knockback = new Vector2(dir * knockbackForce, 4f),
                Source = gameObject
            });
        }

        yield return new WaitForSeconds(recoverTime);
        _nextAttackTime = Time.time + EnemyStatsApplier.Cooldown(this, attackCooldown);
        _attackRoutine = null;
        _state = EnemyState.Chase;
    }

    // ---------- Su kien tu Health ----------

    bool FilterFrontShieldDamage(DamageInfo info)
    {
        if (!hasFrontShield || _state == EnemyState.Dead) return true;
        if (info.Amount >= 9999 || info.Source == null) return true;

        float attackerDx = info.Source.transform.position.x - transform.position.x;
        bool hitFromFront = (attackerDx * _facing) > -0.05f;
        if (!hitFromFront) return true;

        // Chan don truc dien tu phia truoc -> bat nguoc nhe & bao BLOCK de Player Dash ra sau lung
        _target = info.Source.transform;
        _turnTimer = 0f;
        if (_rb != null)
            _rb.linearVelocity = new Vector2(-_facing * 2.2f, _rb.linearVelocity.y);

        if (shieldSparks != null)
        {
            shieldSparks.gameObject.SetActive(true);
            shieldSparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            shieldSparks.Play(true);
        }

        if (_alertUI == null) _alertUI = GetComponent<EnemyAlertUI>();
        if (_alertUI != null)
            _alertUI.ShowSymbol("BLOCK!", new Color(0.35f, 0.92f, 1f, 1f));

        if (GameFeelManager.Instance != null)
            GameFeelManager.Instance.DoCameraShake(0.12f);

        return false;
    }

    void OnDamaged(DamageInfo info)
    {
        if (_state == EnemyState.Dead) return;

        if (_attackRoutine != null)
        {
            StopCoroutine(_attackRoutine);
            _attackRoutine = null;
            if (sprite != null && sprite.color == Color.yellow) sprite.color = Color.white;
        }
        if (info.Source != null) _target = info.Source.transform; // bi danh thi quay lai duoi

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
        if (sprite != null) sprite.color = Color.white;
    }

    // ---------- Ham phu ----------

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
        if (horizontalLimits.x < horizontalLimits.y &&
            (_facing < 0 ? _rb.position.x <= horizontalLimits.x : _rb.position.x >= horizontalLimits.y))
            return true;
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
        if (attackPoint != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(attackPoint.position, attackRadius);
        }
        if (ledgeCheck != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(ledgeCheck.position, ledgeCheck.position + Vector3.down);
        }
        if (wallCheck != null)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(wallCheck.position, 0.1f);
        }
    }
}
