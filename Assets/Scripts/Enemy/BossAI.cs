using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering.Universal;

[RequireComponent(typeof(Rigidbody2D), typeof(Health))]
public class BossAI : MonoBehaviour
{
    enum BossState { Idle, Chase, Attack, Dead }

    [Header("Tham chieu")]
    [SerializeField] Transform meleePoint;
    [SerializeField] Transform firePoint;
    [SerializeField] Projectile projectilePrefab;
    [SerializeField] SpriteRenderer sprite;
    [SerializeField] LayerMask playerLayer;
    [SerializeField] GameObject bossHealthBarUI;

    [Header("Di chuyen & Phat hien")]
    [SerializeField] float aggroRange = 10f;
    [SerializeField] float moveSpeed = 2.8f;
    [SerializeField] float meleeRange = 2.2f;

    [Header("Chieu 1: Can chien")]
    [SerializeField] float meleeRadius = 1.3f;
    [SerializeField] int meleeDamage = 20;
    [SerializeField] float meleeKnockback = 8f;
    [SerializeField] float meleeWindup = 0.45f;
    [SerializeField] float lungeSpeed = 6f;

    [Header("Chieu 2: Ban dan toa")]
    [SerializeField] float rangedWindup = 0.5f;
    [SerializeField] float spreadAngle = 15f;

    [Header("Hoi chieu")]
    [SerializeField] float attackCooldown = 1.6f;

    [Header("Hao quang & Lua Pha 2 (tuy chon)")]
    [SerializeField] Light2D bossAuraLight;
    [SerializeField] ParticleSystem phase2AuraVfx;
    [SerializeField] Color phase2AuraColor = new Color(1f, 0.16f, 0.12f, 1f);
    [SerializeField] float phase1AuraIntensity = 0.45f;
    [SerializeField] float phase2AuraIntensity = 2.6f;
    [SerializeField] float phase2AuraRadius = 4.8f;

    [Header("Su kien khi ha Boss")]
    [SerializeField] UnityEvent onBossDied;

    Rigidbody2D _rb;
    Health _health;
    Transform _target;
    BossState _state = BossState.Idle;
    Color _baseColor = Color.white;
    int _facing = 1;
    int _maxHealth;
    bool _isEnraged;
    float _nextAttackTime;

    void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _health = GetComponent<Health>();
        if (sprite == null) sprite = GetComponent<SpriteRenderer>();
        if (sprite != null) _baseColor = sprite.color;
    }

    void Start()
    {
        if (bossHealthBarUI != null) bossHealthBarUI.SetActive(false);

        if (bossAuraLight != null)
        {
            bossAuraLight.intensity = phase1AuraIntensity;
            if (bossAuraLight.TryGetComponent(out TorchFlicker2D flicker))
                flicker.SetBaseValues(phase1AuraIntensity, bossAuraLight.pointLightOuterRadius);
        }

        if (phase2AuraVfx != null)
            phase2AuraVfx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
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
        if (_health.Current > _maxHealth) _maxHealth = _health.Current;

        if (_state == BossState.Dead) return;

        if (_state == BossState.Idle)
        {
            if (FindPlayer()) WakeUp();
            else Move(0f);
            return;
        }

        if (_state == BossState.Chase) DoChase();
    }

    void WakeUp()
    {
        _state = BossState.Chase;
        if (bossHealthBarUI != null) bossHealthBarUI.SetActive(true);
    }

    void DoChase()
    {
        if (_target == null || !IsTargetAlive())
        {
            Move(0f);
            return;
        }

        float dx = _target.position.x - transform.position.x;
        if (Mathf.Abs(dx) > 0.1f && Mathf.Sign(dx) != _facing)
            Flip((int)Mathf.Sign(dx));

        float dist = Vector2.Distance(transform.position, _target.position);

        if (Time.time >= _nextAttackTime)
        {
            if (dist <= meleeRange)
                StartCoroutine(MeleeRoutine());
            else
                StartCoroutine(RangedRoutine());
            return;
        }

        float speed = _isEnraged ? moveSpeed * 1.25f : moveSpeed;
        Move(dist > meleeRange * 0.8f ? speed * _facing : 0f);
    }

    IEnumerator MeleeRoutine()
    {
        _state = BossState.Attack;
        Move(0f);

        if (sprite != null) sprite.color = Color.cyan;
        yield return new WaitForSeconds(meleeWindup);
        if (sprite != null) sprite.color = _baseColor;

        Move(lungeSpeed * _facing);

        if (meleePoint != null)
        {
            var hit = Physics2D.OverlapCircle(meleePoint.position, meleeRadius, playerLayer);
            if (hit != null)
            {
                var target = hit.GetComponentInParent<IDamageable>();
                if (target != null)
                {
                    target.TakeDamage(new DamageInfo
                    {
                        Amount = meleeDamage,
                        Knockback = new Vector2(_facing * meleeKnockback, 4f),
                        Source = gameObject
                    });
                }
            }
        }

        yield return new WaitForSeconds(0.25f);
        Move(0f);

        _nextAttackTime = Time.time + (_isEnraged ? attackCooldown * 0.7f : attackCooldown);
        if (_state != BossState.Dead) _state = BossState.Chase;
    }

    IEnumerator RangedRoutine()
    {
        _state = BossState.Attack;
        Move(0f);

        if (sprite != null) sprite.color = Color.yellow;
        yield return new WaitForSeconds(rangedWindup);
        if (sprite != null) sprite.color = _baseColor;

        if (_target != null && projectilePrefab != null && firePoint != null)
        {
            Vector2 baseDir = (_target.position - firePoint.position).normalized;
            int count = _isEnraged ? 5 : 3;
            float startAngle = -spreadAngle * (count - 1) * 0.5f;

            for (int i = 0; i < count; i++)
            {
                Vector2 dir = Rotate(baseDir, startAngle + spreadAngle * i);
                var proj = Instantiate(projectilePrefab, firePoint.position, Quaternion.identity);
                proj.Launch(dir, gameObject);
            }
        }

        yield return new WaitForSeconds(0.2f);

        _nextAttackTime = Time.time + (_isEnraged ? attackCooldown * 0.7f : attackCooldown);
        if (_state != BossState.Dead) _state = BossState.Chase;
    }

    void OnDamaged(DamageInfo info)
    {
        if (_state == BossState.Dead) return;

        if (_state == BossState.Idle)
        {
            if (info.Source != null) _target = info.Source.transform;
            WakeUp();
        }

        if (!_isEnraged && _maxHealth > 0 && _health.Current <= _maxHealth / 2)
        {
            EnterPhase2();
        }

        if (_state != BossState.Attack) StartCoroutine(Flash());
    }

    void EnterPhase2()
    {
        _isEnraged = true;
        _baseColor = new Color(1f, 0.3f, 0.3f);
        if (sprite != null) sprite.color = _baseColor;

        if (bossAuraLight != null)
        {
            bossAuraLight.enabled = true;
            bossAuraLight.color = phase2AuraColor;
            bossAuraLight.intensity = phase2AuraIntensity;
            bossAuraLight.pointLightOuterRadius = phase2AuraRadius;
            if (bossAuraLight.TryGetComponent(out TorchFlicker2D flicker))
                flicker.SetBaseValues(phase2AuraIntensity, phase2AuraRadius);
        }

        if (phase2AuraVfx != null && !phase2AuraVfx.isPlaying)
            phase2AuraVfx.Play();

        if (GameFeelManager.Instance != null)
        {
            GameFeelManager.Instance.DoHitstop(0.07f);
            GameFeelManager.Instance.DoCameraShake(0.5f);
        }
    }

    void OnDied()
    {
        _state = BossState.Dead;
        StopAllCoroutines();
        if (bossHealthBarUI != null) bossHealthBarUI.SetActive(false);
        onBossDied?.Invoke();
        Destroy(gameObject);
    }

    IEnumerator Flash()
    {
        if (sprite == null) yield break;
        sprite.color = Color.white;
        yield return new WaitForSeconds(0.08f);
        sprite.color = _baseColor;
    }

    bool FindPlayer()
    {
        var hit = Physics2D.OverlapCircle(transform.position, aggroRange, playerLayer);
        if (hit == null) return false;
        _target = hit.transform;
        return IsTargetAlive();
    }

    bool IsTargetAlive()
    {
        return _target != null &&
               _target.TryGetComponent(out Health h) && h.Current > 0;
    }

    void Move(float x) => _rb.linearVelocity = new Vector2(x, _rb.linearVelocity.y);

    void Flip(int dir)
    {
        _facing = dir;
        Vector3 s = transform.localScale;
        s.x = Mathf.Abs(s.x) * dir;
        transform.localScale = s;
    }

    static Vector2 Rotate(Vector2 v, float degrees)
    {
        float rad = degrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);
        return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, aggroRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, meleeRange);
        if (meleePoint != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(meleePoint.position, meleeRadius);
        }
    }
}
