using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering.Universal;
using UnityEngine.Serialization;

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

    [Header("Hao quang & VFX Pha 2 (tuy chon)")]
    [FormerlySerializedAs("bossAuraLight")]
    [SerializeField] Light2D phase2Light;
    [FormerlySerializedAs("phase2AuraVfx")]
    [SerializeField] ParticleSystem phase2Vfx;
    [SerializeField] Color phase2LightColor = new Color(1f, 0.16f, 0.12f, 1f);
    [SerializeField] float phase2LightIntensity = 2.6f;

    [Header("Su kien khi ha Boss")]
    [SerializeField] UnityEvent onBossDied;

    Rigidbody2D _rb;
    Health _health;
    Transform _target;
    BossState _state = BossState.Idle;
    Color _baseColor = Color.white;
    int _facing = 1;
    bool _isEnraged;
    float _nextAttackTime;

    NightArmor scythe;
    public int Spins { get; private set; }
    public int Slams { get; private set; }
    int pattern;
    public int Sweeps { get; private set; }
    public int Lunges { get; private set; }

    int attackIndex;
    internal void EquipScythe()
    {
        _rb = GetComponent<Rigidbody2D>();
        _rb.constraints |= RigidbodyConstraints2D.FreezeRotation;
        _rb.angularVelocity = 0;
        _rb.rotation = 0;
        _rb.mass = 5;
        if (TryGetComponent(out BoxCollider2D box))
        {
            box.size = new Vector2(1.22f,1.62f);
            box.offset = new Vector2(0,.31f);
        }
        if(DungeonRun.Current)
        {
            int id=DungeonRun.Floor;
            if (TryGetComponent(out EnemyStatsApplier stats) && stats.profile)
                stats.ApplyScaling(.6f + .1f * id, .8f + .05f * id);
            else _health.SetEncounterHealth(110+35*id);
            meleeDamage=10+2*id;
            aggroRange=18;
            attackCooldown=1.85f-id*.13f;
            spreadAngle=10+id*3;
        }
        scythe = gameObject.AddComponent<NightArmor>();
        scythe.Dress(true,true,false);
    }

    // Xoay hai phia hoac nhay bo xuong, cho phep ne bang Dash.
    IEnumerator Special(bool leap)
    {
        _state = BossState.Attack;
        Move(0);
        float radius = leap ? 4.3f : 3.4f;
        float windup = leap ? .48f : .75f;
        float floor = _rb.position.y;
        scythe.WarnArea(windup,radius,leap);
        yield return Telegraph(windup,leap ? Color.yellow : Color.red);
        if (leap && IsTargetAlive())
        {
            float g = Mathf.Max(1,Mathf.Abs(Physics2D.gravity.y)*_rb.gravityScale);
            float vy = Mathf.Sqrt(2*g*2.4f);
            float air = 2*vy/g;
            // Chot diem dap truoc mat Player, tranh dung tren dau nhan vat.
            float dx = _target.position.x-_rb.position.x;
            float travel = Mathf.Sign(dx)*Mathf.Clamp(Mathf.Abs(dx)-2.1f,0,4);
            _rb.linearVelocity = new Vector2(travel/air,vy);
            float timeout = Time.time + air + .35f;
            do
            {
                yield return new WaitForFixedUpdate();
                if (_rb.linearVelocity.y<=0 && _rb.position.y>floor+.2f && _target &&
                    Mathf.Abs(_rb.position.x-_target.position.x)<1.75f)
                    Move(_rb.position.x < _target.position.x ? -4 : 4);
            }
            while (Time.time < timeout && (_rb.linearVelocity.y > .1f || _rb.position.y > floor+.12f));
            Move(0);
        }
        if (IsTargetAlive() && (!leap || _rb.position.y < floor+.25f))
        {
            if (leap) Slams++; else Spins++;
            scythe.AreaStrike(radius,leap);
            var delta = _target.position - transform.position;
            if (Mathf.Abs(delta.x) <= radius && Mathf.Abs(delta.y) <= (leap ? 1.1f : 1.75f) &&
                _target.TryGetComponent(out Health victim))
                victim.TakeDamage(new DamageInfo {
                    Source=gameObject, Amount=EnemyStatsApplier.Hit(this, victim, leap ? 24 : 17),
                    Knockback=new Vector2(Mathf.Sign(delta.x)*8,leap ? 7 : 4)
                });
            if (GameFeelManager.Instance) GameFeelManager.Instance.DoCameraShake(leap ? .36f : .19f);
        }
        scythe.Cancel();
        yield return new WaitForSeconds(.48f);
        _nextAttackTime = Time.time + EnemyStatsApplier.Cooldown(this, _isEnraged ? .62f : .9f);
        _state = BossState.Chase;
    }

    IEnumerator Reap(bool charge)
    {
        _state = BossState.Attack;
        Move(0);
        int swings = _isEnraged ? 2 : 1;
        for (int i=0; i<swings && IsTargetAlive(); i++)
        {
            float dx = _target.position.x-transform.position.x;
            if (Mathf.Abs(dx) > .1f) Flip(dx < 0 ? -1 : 1);
            float dash = charge && i == 0 ? Mathf.Clamp(Mathf.Abs(dx)-1.8f,0,5.2f) : 0;
            float reach = i == 0 ? 2.65f : 2.95f;
            float delay = dash > 0 ? .67f : i == 0 ? .5f : .38f;
            scythe.Warn(delay,reach+dash,Vector2.right*_facing);
            yield return Telegraph(delay,dash > 0 ? Color.yellow : Color.red);
            if (!IsTargetAlive()) break;
            if (dash > 0)
            {
                Lunges++;
                float duration = dash/16f;
                while (duration > 0)
                {
                    Move(_facing*16*Mathf.Min(1,duration/Time.fixedDeltaTime));
                    yield return new WaitForFixedUpdate();
                    duration -= Time.fixedDeltaTime;
                }
                Move(0);
            }
            scythe.Swing(reach);
            Sweeps++;
            if (IsTargetAlive()) scythe.Cut(_target.GetComponent<Health>(),_facing,reach,i == 0 ? meleeDamage : 14);
            if (GameFeelManager.Instance) GameFeelManager.Instance.DoCameraShake(.12f);
            yield return new WaitForSeconds(.3f);
        }
        scythe.Cancel();
        _nextAttackTime = Time.time + EnemyStatsApplier.Cooldown(this, _isEnraged ? .76f : 1.08f);
        _state = BossState.Chase;
    }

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

        if (phase2Light != null)
            phase2Light.enabled = false;

        if (phase2Vfx != null)
            phase2Vfx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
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
        if (DungeonRun.Current && DungeonDACN.Networking.P2PNetworkManager.Instance?.IsClient == true) return;
        if (scythe && Mathf.Abs(Mathf.DeltaAngle(_rb.rotation,0)) > .01f)
        {
            _rb.angularVelocity = 0;
            _rb.rotation = 0;
        }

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

        if (scythe)
        {
            int action = pattern % 4;
            if (Time.time >= _nextAttackTime && dist <= (action == 2 ? 3.25f : 7.5f))
            {
                int id = DungeonRun.Current ? DungeonRun.Floor : 0;
                bool volley = (id == 1 || id == 3) && attackIndex % (id == 1 ? 2 : 3) == 0;
                attackIndex++;
                if (volley)
                {
                    StartCoroutine(RangedRoutine());
                    return;
                }
                pattern++;
                if (action >= 2) StartCoroutine(Special(action == 3));
                else StartCoroutine(Reap(dist > 2.65f || (id == 2 && action == 1)));
            }
            else
            {
                float chaseLimit = _isEnraged ? 5.3f : 4.1f;
                float desired = Mathf.Clamp((Mathf.Abs(dx)-1.95f)*3.6f,0,chaseLimit);
                Move(Mathf.MoveTowards(_rb.linearVelocity.x,_facing*EnemyStatsApplier.Speed(this, desired),24*Time.fixedDeltaTime));
            }
            return;
        }

        if (Time.time >= _nextAttackTime)
        {
            if (dist <= meleeRange)
                StartCoroutine(MeleeRoutine());
            else
                StartCoroutine(RangedRoutine());
            return;
        }

        float speed = _isEnraged ? moveSpeed * 1.25f : moveSpeed;
        Move(dist > meleeRange * 0.8f ? EnemyStatsApplier.Speed(this, speed) * _facing : 0f);
    }

    IEnumerator Telegraph(float windup, Color warning)
    {
        const float duration = 0.25f;
        float start = Time.time;
        float end = start + Mathf.Max(duration, windup);
        while (Time.time < end)
        {
            float remaining = end - Time.time;
            if (sprite != null && remaining <= duration)
            {
                float pulse = Mathf.Sin(Mathf.PI * remaining / duration);
                Color tint = Color.Lerp(_baseColor, warning, 0.35f + 0.45f * pulse);
                tint.a = sprite.color.a;
                sprite.color = tint;
            }
            yield return null;
        }
        if (sprite != null)
            sprite.color = new Color(_baseColor.r, _baseColor.g, _baseColor.b, sprite.color.a);
    }

    IEnumerator MeleeRoutine()
    {
        _state = BossState.Attack;
        Move(0f);

        yield return Telegraph(meleeWindup, Color.red);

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
                        Amount = EnemyStatsApplier.Hit(this, target, meleeDamage),
                        Knockback = new Vector2(_facing * meleeKnockback, 4f),
                        Source = gameObject
                    });
                }
            }
        }

        yield return new WaitForSeconds(0.25f);
        Move(0f);

        _nextAttackTime = Time.time + EnemyStatsApplier.Cooldown(this, _isEnraged ? attackCooldown * 0.7f : attackCooldown);
        if (_state != BossState.Dead) _state = BossState.Chase;
    }

    IEnumerator RangedRoutine()
    {
        _state = BossState.Attack;
        Move(0f);

        yield return Telegraph(rangedWindup, Color.yellow);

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

        _nextAttackTime = Time.time + EnemyStatsApplier.Cooldown(this, _isEnraged ? attackCooldown * 0.7f : attackCooldown);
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

        if (!_isEnraged && _health && _health.Current <= _health.MaxHealth / 2)
        {
            EnterPhase2();
        }

        if (_state != BossState.Attack && (!TryGetComponent(out DamageFlash flash) || !flash.isActiveAndEnabled))
            StartCoroutine(Flash());
    }

    void EnterPhase2()
    {
        _isEnraged = true;
        _baseColor = new Color(1f, 0.3f, 0.3f);
        if (sprite != null) sprite.color = _baseColor;

        if (phase2Light != null)
        {
            if (!phase2Light.gameObject.activeSelf)
                phase2Light.gameObject.SetActive(true);
            phase2Light.enabled = true;
            phase2Light.color = phase2LightColor;
            phase2Light.intensity = phase2LightIntensity;
            if (phase2Light.TryGetComponent(out TorchFlicker2D flicker))
                flicker.SetBaseValues(phase2LightIntensity, phase2Light.pointLightOuterRadius);
        }

        if (phase2Vfx != null)
        {
            if (!phase2Vfx.gameObject.activeSelf)
                phase2Vfx.gameObject.SetActive(true);
            if (!phase2Vfx.isPlaying)
                phase2Vfx.Play();
        }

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
        if(!DungeonRun.Current && gameObject.scene.name != MainMenuManager.Tower) onBossDied?.Invoke();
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
