using UnityEngine;
using static UnityEngine.Mathf;
using static CreatureKind;

// Root pivot is at the feet. No scene name, spawn table or world coordinate is
// needed. A RealmMap can optionally reserve an instance for a specific wave.
[DisallowMultipleComponent,RequireComponent(typeof(Health),typeof(Rigidbody2D),typeof(BoxCollider2D))]
public sealed partial class CreatureEnemy : MonoBehaviour
{
    [Header("Loài và chỉ số")]
    public CreatureKind kind;
    [Min(1)] public int maxHealth=55;
    [Min(1)] public int damage=12;
    [Min(0)] public float moveSpeed=2;
    [Min(1)] public float sight=10;
    [Min(.2f)] public float cooldown=2;
    [Min(.15f)] public float warning=.65f;
    [Min(0)] public float patrolRadius=4;
    [Header("Tham gia đấu trường khi đặt giữa hai cửa")]
    [Tooltip("Tắt để hoạt động tự do. Bật để chờ đợt quái và giữ cửa cho đến khi bị hạ.")]
    public bool joinArena=true;
    [Range(1,3)] public int wave=1;
    [Header("Kỹ năng")]
    [Min(.5f),Tooltip("Chiều dài luồng lửa, tầm cuộn hoặc phạm vi hồi máu của cú.")] public float reach=6;
    [Min(1),Tooltip("Tốc độ lăn hoặc vận tốc đạn.")] public float attackSpeed=8;
    [Min(1),Tooltip("Lượng máu cú hồi cho một đồng minh.")] public int healing=18;
    [HideInInspector] public CreatureArt art;
    [HideInInspector] public SpriteRenderer visual;
    [HideInInspector] public SpriteRenderer life,trail,frame;
    [HideInInspector] public SpriteRenderer emblem;

    public enum Mode { Idle, Chase, Telegraph, Strike, Recover, Dead }
    public Mode State { get; private set; }
    public static bool IsBoss(CreatureKind k) => k==Caldera || k==FurnaceDrake || (int)k>=(int)BriarKing;
    public bool Boss => IsBoss(kind);
    public bool Academy => (int)kind>=(int)Pike;
    public bool Enraged => Boss && hp && hp.Current*2<=hp.Max;
    internal int room=-1;
    internal int round;
    Rigidbody2D body;
    BoxCollider2D box;
    PlayerMovement hero;
    Health hp,victim,ally;
    Collider2D playerBox;
    Vector2 origin,aim,spawn;
    float ready,until,hitTime,flashUntil,pulse,castTime,rollAngle,lag=1,scanTime,heat;
    int facing=1,turn,pattern,shots;
    bool grounded,wasEnraged,rolling;
    static int Ground => LayerMask.GetMask("Ground");
    Vector2 Feet => body.position;
    Vector2 Center => box.bounds.center;
    Vector2 Target => playerBox.bounds.center;
    Vector2 Forward => new Vector2(facing,0);
    float Radius => box.bounds.extents.x;
    static readonly Color Fire=new(1,.32f,.08f), Gold=new(1,.78f,.19f), Mint=new(.32f,1,.63f), Violet=new(.87f,.38f,1);
    Color Signal => kind switch { TwinReaper=>Violet, PlagueCap=>Color.green,DuskOwl=>Mint,Thornback=>Gold,Grimoire or Clock or Eclipse=>Violet,Scarab or Mantis or BriarKing=>Mint,
        MoonMoth or Prism=>Color.cyan,Pike or Bell or Forge=>Gold,_=>Fire };

    void Awake()
    {
        hp=GetComponent<Health>();
        body=GetComponent<Rigidbody2D>();
        box=GetComponent<BoxCollider2D>();
    }

    bool _hovering;
    float _hoverBaseY;
    float _hoverPhase;

    internal void HoverAtAnchor()
    {
        _hovering = true;
        _hoverPhase = Random.Range(0f, Mathf.PI * 2f);
        if (body == null) body = GetComponent<Rigidbody2D>();
        if (body != null)
        {
            body.gravityScale = 0f;
            body.linearVelocity = Vector2.zero;
            spawn = body.position;
            _hoverBaseY = body.position.y;
        }
        else
        {
            spawn = transform.position;
            _hoverBaseY = transform.position.y;
        }
    }

    void OnEnable()
    {
        hp.DamageFilter+=AllowDamage;
        hp.Damaged+=Hit;
        hp.Died+=Die;
        if(body) spawn=body.position;
        ready=Time.time+.65f;
    }

    void OnDisable()
    {
        if(!hp)return;
        hp.DamageFilter-=AllowDamage;
        hp.Damaged-=Hit;
        hp.Died-=Die;
    }

    void Start()
    {
        hp.SetMaxHealth(maxHealth);
        FindHero();
    }

    void FindHero()
    {
        scanTime=Time.time+.65f;
        foreach(var p in FindObjectsByType<PlayerMovement>())
        {
            if(!p.isActiveAndEnabled || p.gameObject.scene!=gameObject.scene ||
               !p.TryGetComponent(out Health health) || !p.TryGetComponent(out Collider2D col))continue;
            hero=p; victim=health; playerBox=col;
            if(!p.TryGetComponent(out RuneShot spell)) spell=p.gameObject.AddComponent<RuneShot>();
            spell.art=art;
            break;
        }
    }

    bool AllowDamage(DamageInfo hit)
    {
        if(kind!=Thornback) return true;
        bool magic=hit.IsMagic || (hit.Source && hit.Source.TryGetComponent(out CreatureEffect fx) && fx.IsPlayerBolt);
        if(!magic && Time.time>=pulse)
        {
            pulse=Time.time+.24f;
            CreatureEffect.Flash(art,Center+Vector2.up*.45f,Color.white,.85f,CreatureFx.Shield,.52f);
        }
        return magic;
    }

    void Hit(DamageInfo info)
    {
        flashUntil=Time.time+.13f;
        if(Boss || rolling || !grounded)return;
        body.linearVelocity=new Vector2(info.Knockback.x*.3f,Min(2,info.Knockback.y));
    }

    void Die()
    {
        State=Mode.Dead;
        CreatureEffect.Flash(art,Center,Signal,Boss?4:1.8f,CreatureFx.Ring,.5f);
        CreatureEffect.Flash(art,Center,Color.white,Boss?2.7f:1.4f);
        Destroy(gameObject);
    }

    internal static bool Blocked(Vector2 from,Vector2 delta)
    {
        var hit=Physics2D.Raycast(from,delta.normalized,delta.magnitude,Ground);
        return hit.collider && !hit.collider.usedByEffector && !hit.collider.isTrigger;
    }

    bool Safe(float speed)
    {
        Vector2 ahead=Forward*(Radius+.13f+speed*Time.fixedDeltaTime);
        if(Blocked(Feet+Vector2.up*.35f,ahead))return false;
        return Physics2D.Raycast(Feet+ahead+Vector2.up*.38f,Vector2.down,.94f,Ground).collider;
    }

    void Walk(float speed)
    {
        if(speed>0 && (!grounded || !Safe(speed)))speed=0;
        body.linearVelocity=new Vector2(speed*facing,body.linearVelocity.y);
    }

    void Hurt(int power,float horizontal,float vertical)
    {
        if(Time.time<hitTime || !victim || victim.Current<=0 || victim.IsInvincible || hero.IsDashing)return;
        hitTime=Time.time+.7f;
        victim.TakeDamage(new DamageInfo{Amount=power,Source=gameObject,
            Knockback=new Vector2(Sign(Target.x-Center.x)*horizontal,vertical)});
    }

    void FixedUpdate()
    {
        if(State==Mode.Dead || !art || !visual || hp.Current<=0)return;
        if(!hero || !victim || !playerBox || !hero.gameObject.activeInHierarchy)
        {
            if(Time.time>=scanTime) FindHero();
            Walk(0);return;
        }
        if(victim.Current<=0){Walk(0);return;}
        if(Feet.y<spawn.y-8)
        {
            body.position=spawn; body.linearVelocity=Vector2.zero;
            rolling=false; State=Mode.Idle;
        }
        grounded=Physics2D.Raycast(Feet+Vector2.up*.14f,Vector2.down,.36f,Ground).collider;
        Vector2 d=Target-Center;
        float gap=Abs(d.x);
        if(kind==Thornback && box.Distance(playerBox).distance<.36f && !Blocked(Center,d))
            Hurt(damage,7,6);
        if(Enraged && !wasEnraged)
        {
            wasEnraged=true;
            CreatureEffect.Flash(art,Center,Fire,4,CreatureFx.Ring,.74f);
        }
        if(State==Mode.Telegraph)
        {
            Walk(0);
            if(Time.time>=until)BeginStrike();
            return;
        }
        if(State==Mode.Strike){Strike();return;}
        if(State==Mode.Recover && Time.time<until){Walk(0);return;}
        bool sees=d.sqrMagnitude<=sight*sight && Abs(d.y)<(Boss?6:4.5f) && !Blocked(Center,d);
        if(!sees)
        {
            State=Mode.Idle;
            if(grounded && (Abs(Feet.x-spawn.x)>patrolRadius && Sign(Feet.x-spawn.x)==facing || !Safe(moveSpeed*.45f)))
                facing=-facing;
            Walk(patrolRadius>0 && !Boss ? moveSpeed*.45f:0);
            return;
        }
        State=Mode.Chase;
        if(gap>.08f)facing=d.x>0?1:-1;
        if(kind==Thornback)
        {
            Walk(gap>Radius+.24f?moveSpeed:0);
            return;
        }
        float engage=Academy ? reach : kind==IronRoller ? reach+.85f : kind==FurnaceDrake ? reach+.25f : sight;
        if(Time.time>=ready && grounded && gap<=engage && (kind!=IronRoller || Abs(d.y)<1.65f))
        {
            Prepare();
            return;
        }
        float desired=Academy ? Min(engage*.68f,Boss?3.8f:4) : kind==IronRoller ? 2 : Boss ? reach*.57f : 4;
        Walk(gap>desired?moveSpeed:0);
    }

    Health InjuredAlly()
    {
        Health best=null;
        float value=1;
        foreach(var c in Physics2D.OverlapCircleAll(Center,reach,LayerMask.GetMask("Enemy")))
        {
            if(!c.TryGetComponent(out Health other) || other==hp || other.Current<=0 ||
                !(other.GetComponent<CreatureEnemy>() || other.GetComponent<NightGuard>() || other.GetComponent<EnemyAI>() ||
                  other.GetComponent<RangedEnemyAI>() || other.GetComponent<BossAI>())) continue;
            float fraction=other.Current/(float)other.Max;
            if(fraction>=value || Blocked(Center,(Vector2)c.bounds.center-Center))continue;
            value=fraction;best=other;
        }
        return best;
    }

    void Prepare()
    {
        Walk(0);
        State=Mode.Telegraph;
        aim=Target; origin=Center;
        pattern=turn++%3;
        castTime=warning*(Enraged?.78f:1);
        until=Time.time+castTime;
        CreatureEffect.Flash(art,Center+Vector2.up*(box.bounds.extents.y+.42f),Signal,.8f,CreatureFx.Warning,castTime);
        if(Academy){WarnAcademy();return;}
        switch(kind)
        {
            case TwinReaper:
                for(int i=-1;i<=1;i+=2)
                {
                    Vector2 at=Center+Vector2.up*(.41f+i*.4f);
                    CreatureEffect.Line(art,at,at+Forward*reach,Violet,.055f,castTime);
                }
                break;
            case IronRoller:
                CreatureEffect.Line(art,Feet+Vector2.up*.16f,Feet+Forward*reach+Vector2.up*.16f,Gold,.15f,castTime);
                break;
            case DuskOwl:
                ally=InjuredAlly();
                CreatureEffect.Line(art,Center,ally?(Vector2)ally.transform.position:aim,ally?Mint:Violet,.07f,castTime);
                break;
            case Caldera:
                if(pattern==1) CreatureEffect.Mark(art,Feet+Vector2.up*.1f,reach,Fire,castTime);
                break;
            case FurnaceDrake:
                if(pattern!=1) CreatureEffect.Line(art,Muzzle(),Muzzle()+Forward*reach,Fire,.14f,castTime);
                break;
        }
    }

    Vector2 Muzzle() => Center+Forward*(Radius*.82f)+Vector2.up*.07f;
    Vector2 Landing(float x)
    {
        // Only target the floor below the intended landing point. Avoid jumping
        // the blast up to an unrelated platform above the player.
        var hit=Physics2D.Raycast(new Vector2(x,aim.y+.36f),Vector2.down,6,Ground);
        return hit.collider ? hit.point+Vector2.up*.08f : new Vector2(x,aim.y-.72f);
    }

    void BeginStrike()
    {
        State=Mode.Strike;
        shots=0;
        pulse=Time.time;
        until=Time.time+.45f;
        if(Academy){StartAcademy();Strike();return;}
        switch(kind)
        {
            case TwinReaper:
                until=Time.time+.58f;
                break;
            case PlagueCap:
                for(int i=-1;i<=1;i++)
                    CreatureEffect.Lob(art,victim,Muzzle(),Landing(aim.x+2.6f*i),.78f+.12f*(i+1),1.9f,damage,true,1.22f);
                break;
            case DuskOwl:
                if(ally && ally.Current>0 && Vector2.Distance(Center,ally.transform.position)<reach+1)
                {
                    ally.Heal(healing);
                    CreatureEffect.Flash(art,ally.transform.position+Vector3.up,Mint,1.2f,CreatureFx.Plus,.65f);
                }
                else
                {
                    var dir=(aim-Center).normalized;
                    if(dir==Vector2.zero)dir=Forward;
                    for(int j=-1;j<=1;j++)
                    {
                        Vector2 v=Quaternion.Euler(0,0,j*15)*dir;
                        CreatureEffect.Shot(art,CreatureFx.Feather,Center,v*attackSpeed,victim,damage,.26f,1.7f);
                    }
                }
                break;
            case IronRoller:
                rolling=true; origin=Feet;
                until=Time.time+reach/Max(1,attackSpeed);
                break;
            case Caldera:
                if(pattern==1)
                {
                    CreatureEffect.Flash(art,Feet,Fire,reach*2,CreatureFx.Ring,.54f);
                    if(Abs(Target.x-Feet.x)<reach && Abs(playerBox.bounds.min.y-Feet.y)<1 && !Blocked(Center,Target-Center))
                        Hurt(damage+4,6,9);
                    for(int i=-1;i<=1;i+=2)
                        CreatureEffect.Shot(art,CreatureFx.Ember,Feet+Vector2.up*.38f,Vector2.right*i*attackSpeed,victim,damage,.37f,1.45f);
                }
                else until=Time.time+1.45f;
                break;
            case FurnaceDrake:
                until=Time.time+(pattern==1?1.1f:Enraged?2:1.65f);
                heat=Time.time;
                break;
        }
        Strike();
    }

    void Strike()
    {
        float now=Time.time;
        if(rolling)
        {
            if(box.Distance(playerBox).distance<.18f)
            {
                Hurt(damage,9,6);
                until=now;
            }
            if(!grounded || !Safe(attackSpeed) || Abs(Feet.x-origin.x)>=reach)until=now;
            if(now<until)
            {
                Walk(attackSpeed);
                rollAngle-=facing*attackSpeed*Time.fixedDeltaTime*80;
                if(now>=pulse)
                {
                    CreatureEffect.Flash(art,Feet-Forward*.45f,Gold,.51f);
                    pulse=now+.09f;
                }
                return;
            }
        }
        if(now>=until)
        {
            rolling=false;rollAngle=0;
            Walk(0);
            State=Mode.Recover;
            until=now+(kind==FurnaceDrake?1.14f:kind==IronRoller?.86f:.36f);
            ready=until+cooldown*(Enraged?.66f:1);
            return;
        }
        if(Academy){TickAcademy();return;}
        if(now<pulse)return;
        if(kind==TwinReaper && shots<2)
        {
            Vector2 delta=aim-Center;
            var speed=new Vector2(facing,Clamp(delta.y/Max(3,Abs(delta.x)),-.35f,.35f)).normalized*attackSpeed;
            CreatureEffect.Shot(art,CreatureFx.Crescent,Center+Vector2.up*(shots==0?.04f:.86f),
                speed,victim,damage,.76f,reach/attackSpeed);
            shots++;pulse=now+.29f;
        }
        else if(kind==Caldera && pattern!=1 && shots<(Enraged?7:5))
        {
            int i=shots==0?0:(shots+1)/2*(shots%2==1?1:-1);
            float x=pattern==0?aim.x+i*1.85f:Feet.x+i*2.3f;
            Vector2 start=Center+Vector2.up*(box.bounds.extents.y*.82f);
            CreatureEffect.Lob(art,victim,start,Landing(x),1.02f+.08f*Abs(i),3.5f+.43f*(shots%3),damage,false,1.04f);
            shots++;pulse=now+.18f;
        }
        else if(kind==FurnaceDrake)
        {
            if(pattern==1 && shots<3)
            {
                CreatureEffect.Lob(art,victim,Muzzle(),Landing(aim.x+(shots-1)*2.55f),.85f,1.2f,damage,false,1.18f);
                pulse=now+.28f;shots++;
            }
            else if(pattern!=1)
            {
                Vector2 start=Muzzle();
                float length=Min(reach,1+(now-heat)*reach*1.55f);
                float slope=pattern==0 ? -.07f : Lerp(.31f,-.22f,Clamp01((now-heat)/1.5f));
                Vector2 dir=new Vector2(facing,slope).normalized;
                var obstacle=Physics2D.Raycast(start,dir,length,Ground);
                if(obstacle.collider && !obstacle.collider.usedByEffector)length=obstacle.distance;
                Vector2 end=start+dir*length;
                CreatureEffect.Line(art,start,end,Color.white,1.37f+.28f*Sin(now*30),.125f,CreatureFx.Flame);
                Vector2 near=start+dir*Clamp(Vector2.Dot(Target-start,dir),0,length);
                if(Vector2.Distance(playerBox.ClosestPoint(near),near)<.61f && !Blocked(start,Target-start))
                    Hurt(damage,4,4);
                pulse=now+.087f;
            }
        }
    }

    void LateUpdate()
    {
        if(!visual || !art || !hp || hp.Current<=0)return;
        if(_hovering && body!=null)
        {
            float targetY=_hoverBaseY+Sin(Time.time*2.2f+_hoverPhase)*0.35f;
            float clampedY=Clamp(targetY,_hoverBaseY-0.55f,_hoverBaseY+0.85f);
            float smoothY=MoveTowards(transform.position.y,clampedY,Time.deltaTime*2.5f);
            transform.position=new Vector3(transform.position.x,smoothY,transform.position.z);
        }
        float t=Time.time;
        float move=Abs(body.linearVelocity.x);
        int pose=State==Mode.Telegraph?2:State==Mode.Strike?3:((int)(t*(move>.15f?8:2))&1);
        visual.sprite=art.Pose(kind,pose);
        visual.flipX=facing<0;
        visual.transform.localRotation=Quaternion.Euler(0,0,rollAngle);
        float floatY=kind==DuskOwl?.17f*Sin(4*t):0;
        float height=box.size.y*.5f;
        visual.transform.localPosition=new Vector3(0,height+floatY,0);
        visual.color=Time.time<flashUntil ? new Color(1,.36f,.4f):
            State==Mode.Telegraph ? Color.Lerp(Color.white,Signal,.36f+.19f*Sin(35*t)):
            Enraged?new Color(1,.76f,.66f):Color.white;
        float ratio=hp.Current/(float)hp.Max;
        bool visible=Boss || hp.Current<hp.Max || State==Mode.Telegraph;
        life.enabled=trail.enabled=frame.enabled=visible;
        emblem.enabled=Enraged;
        if(!visible)return;
        lag=MoveTowards(lag,ratio,Time.deltaTime*.6f);
        float width=Boss?3.5f:1.65f;
        Bar(frame,width+.13f,.22f,1);
        Bar(trail,width,.12f,lag);
        Bar(life,width,.12f,ratio);
        void Bar(SpriteRenderer sr,float w,float h,float fraction)
        {
            sr.transform.localPosition=new Vector3(w*(fraction-1)*.5f,box.size.y+.55f,0);
            sr.transform.localScale=new Vector3(w*fraction,h,1);
        }
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        Gizmos.color=new Color(.4f,1,.8f,.7f);
        Gizmos.DrawWireSphere(transform.position,sight);
        Gizmos.color=new Color(1,.7f,.1f);
        Gizmos.DrawLine(transform.position-Vector3.right*patrolRadius,transform.position+Vector3.right*patrolRadius);
    }
#endif
}
