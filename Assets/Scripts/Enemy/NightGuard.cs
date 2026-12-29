using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class NightGuard : MonoBehaviour
{
    public bool Captain { get; private set; }
    public bool Archer { get; private set; }
    public int Shots { get; private set; }
    public int Slashes { get; private set; }

    Rigidbody2D rb;
    Health player, hp, localHero;
    Projectile bolt;
    NightArmor art;
    Vector2 bounds;
    float next, stun, homeY, meleeReady;
    int facing = 1;
    bool engaged;
    Coroutine attack;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Install()
    {
        SceneManager.sceneLoaded -= Deploy;
        SceneManager.sceneLoaded += Deploy;
    }

    static void Deploy(Scene scene, LoadSceneMode mode)
    {
        if (scene.path != "Assets/Scenes/Level_01_GOTY.unity") return;
        var roots = scene.GetRootGameObjects();
        T[] All<T>() where T : Component => roots.SelectMany(r => r.GetComponentsInChildren<T>(true)).ToArray();
        var melee = All<EnemyAI>().OrderBy(e => e.transform.position.x).ToArray();
        var bow = All<RangedEnemyAI>().FirstOrDefault();
        var hero = All<PlayerMovement>().FirstOrDefault();
        var arena = All<EnemyArenaTrigger>().FirstOrDefault();
        var boss = All<BossAI>().FirstOrDefault();
        if(hero && bow && melee.Length>0 && boss && DungeonRun.Build(scene,hero,melee[0],bow,boss)) return;
        if (boss && !boss.GetComponent<NightArmor>()) boss.EquipScythe();
        if (!hero || !bow || melee.Length == 0 || melee[0].GetComponent<NightGuard>()) return;

        // Tao linh truoc khi gan trang bi de khong sao chep trang thai chien dau.
        GameObject Copy(Component original, float x, float y, string zone)
        {
            var group = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .FirstOrDefault(t => t.name.StartsWith(zone));
            var copy = Instantiate(original.gameObject, new Vector3(x,y,0), Quaternion.identity,
                group ? group : original.transform.parent);
            copy.name = original.name + " - " + zone;
            return copy;
        }
        var lookout = Copy(bow,32,10,"Zone_01");
        var sentry = Copy(melee[0],26,-9,"Zone_03");
        var sniper = Copy(bow,16.8f,-9,"Zone_03");
        var reserve = arena ? Copy(melee.Last(),95,7,"Zone_04") : null;
        void Assign(GameObject go, bool elite, float left, float right)
        {
            if (go.TryGetComponent(out EnemyAI sword)) sword.enabled = false;
            if (go.TryGetComponent(out RangedEnemyAI ranged)) ranged.enabled = false;
            var guard = go.AddComponent<NightGuard>();
            guard.Archer = ranged != null;
            guard.Captain = elite;
            guard.bounds = new Vector2(left,right);
            guard.homeY = go.transform.position.y - 0.5f;
            guard.player = hero.GetComponent<Health>();
            guard.bolt = bow.Ammunition;
            guard.hp = go.GetComponent<Health>();
            guard.hp.SetEncounterHealth(elite ? 65 : guard.Archer ? 30 : 40);
        }
        foreach (var e in melee)
        {
            float x = e.transform.position.x;
            if (x > 78) Assign(e.gameObject,true,85,97);
            else if (x > 30) Assign(e.gameObject,true,30,34);
            else Assign(e.gameObject,false,24,29);
        }
        Assign(bow.gameObject,true,98,101);
        Assign(lookout,false,29,34);
        Assign(sentry,false,24,29);
        Assign(sniper,false,16,18);
        lookout.SetActive(true);
        sniper.SetActive(true);
        sentry.SetActive(true);
        if (reserve)
        {
            reserve.SetActive(false);
            Assign(reserve,false,92,102);
            arena.AddGuard(reserve.GetComponent<Health>());
        }
    }

    internal static void Assign(GameObject go, bool elite, float left, float right, Health heroHealth, Projectile ammo)
    {
        if (go.TryGetComponent(out EnemyAI sword)) sword.enabled = false;
        if (go.TryGetComponent(out RangedEnemyAI ranged)) ranged.enabled = false;
        var guard = go.AddComponent<NightGuard>();
        guard.Archer = ranged != null;
        guard.Captain = elite;
        guard.bounds = new Vector2(left, right);
        guard.homeY = go.transform.position.y - 0.5f;
        guard.player = heroHealth;
        guard.bolt = ammo;
        guard.hp = go.GetComponent<Health>();
        guard.hp.SetEncounterHealth(elite ? 65 : guard.Archer ? 30 : 40);
    }

    internal static Health Spawn(GameObject source,Transform parent,Vector2 position,Health hero,Projectile ammo,bool captain)
    {
        var obj=Instantiate(source,position,Quaternion.identity,parent);
        if(obj.TryGetComponent<EnemyAI>(out var sword)) sword.enabled=false;
        if(obj.TryGetComponent<RangedEnemyAI>(out var bow)) bow.enabled=false;
        var g=obj.AddComponent<NightGuard>();
        g.Archer=bow!=null;
        g.Captain=captain;
        g.bounds=new Vector2(position.x-2,position.x+2);
        g.homeY=position.y-.5f;
        g.player=hero;
        g.bolt=ammo;
        g.hp=obj.GetComponent<Health>();
        obj.SetActive(true);
        g.hp.SetEncounterHealth(captain?55:g.Archer?25:32);
        return g.hp;
    }

    void Start()
    {
        if (!hp || hp.Current <= 0) { Destroy(gameObject); return; }
        localHero = player;
        rb = GetComponent<Rigidbody2D>();
        rb.constraints |= RigidbodyConstraints2D.FreezeRotation;
        rb.rotation = 0;
        art = gameObject.AddComponent<NightArmor>();
        art.Dress(false,Captain,Archer);
        gameObject.AddComponent<GuardHealthStrip>().Bind(hp,Captain);
        hp.Damaged += Hurt;
        hp.Died += Die;
        next = Time.time + (Archer ? 1.1f : 0.3f);
    }

    void Hurt(DamageInfo hit)
    {
        if (attack != null) StopCoroutine(attack);
        attack = null;
        art.Cancel();
        stun = Time.time + (Captain ? 0.14f : 0.24f);
        if (rb.bodyType == RigidbodyType2D.Kinematic) return;
        rb.linearVelocity = new Vector2(Archer ? 0 : hit.Knockback.x * (Captain ? 0.25f : 0.5f),hit.Knockback.y);
    }

    void Die() => Destroy(gameObject);

    // Chu phong chon nguoi song gan nhat. Giu nguyen muc tieu trong luc ra don.
    Health NearestHero(DungeonDACN.Networking.P2PNetworkManager net)
    {
        Health best = localHero && localHero.Current > 0 ? localHero : null;
        if (!net || !net.IsHost) return best;
        float distance = best ? (best.transform.position - transform.position).sqrMagnitude : float.PositiveInfinity;
        foreach (var peer in net.Peers.Values)
        {
            var avatar = peer.Avatar;
            if (!avatar || avatar.IsDead || !avatar.TryGetComponent(out Health candidate) || candidate.Current <= 0) continue;
            float d = (avatar.transform.position - transform.position).sqrMagnitude;
            if (d >= distance) continue;
            distance = d;
            best = candidate;
        }
        return best;
    }

    void FixedUpdate()
    {
        var net = DungeonDACN.Networking.P2PNetworkManager.Instance;
        if (net && net.IsClient) return;
        if (attack == null) player = NearestHero(net);
        if (!player || player.Current <= 0 || !hp || hp.Current <= 0 || !rb) return;
        float x = Mathf.Clamp(rb.position.x,bounds.x,bounds.y);
        // Ngan luc ep khi chen nhau day linh xuyen san mot chieu cua dau truong.
        if (bounds.x >= 85 && rb.position.y < homeY-.07f)
        {
            rb.position = new Vector2(x,homeY+.015f);
            rb.linearVelocity = new Vector2(rb.linearVelocity.x,0);
        }
        else if (x != rb.position.x) rb.position = new Vector2(x,rb.position.y);
        if (Time.time < stun) return;
        if (attack != null) { Walk(0); return; }
        Vector2 delta = (Vector2)player.transform.position - rb.position;
        float gap = Mathf.Abs(delta.x);
        bool alert = Mathf.Abs(player.transform.position.y-homeY) < 2.1f &&
            gap < (Archer ? 8 : Captain ? 6 : 5) &&
            !Physics2D.Linecast(rb.position,player.transform.position,LayerMask.GetMask("Ground"));
        if (!alert)
        {
            engaged = false;
            if (Archer) { Walk(0); return; }
            if (x <= bounds.x + 0.1f) facing = 1;
            if (x >= bounds.y - 0.1f) facing = -1;
            Walk(1.35f);
            return;
        }
        if (!engaged)
        {
            engaged = true;
            if (TryGetComponent(out EnemyAlertUI ui)) ui.ShowSymbol("!",Color.yellow);
            meleeReady = Mathf.Max(meleeReady,Time.time+.16f);
            next = Mathf.Max(next,Time.time + (Archer ? 0.48f : 0.18f));
        }
        facing = delta.x < 0 ? -1 : 1;
        bool close = gap <= 1.58f;
        bool atLimit = facing > 0 ? x >= bounds.y-.05f : x <= bounds.x+.05f;
        if (close ? Time.time >= Mathf.Min(meleeReady,next) :
            Time.time >= next && bolt && (Archer || gap > 3.5f || atLimit))
        {
            Walk(0);
            attack = StartCoroutine(Strike(close));
        }
        else if (!close && !Archer) Walk(Mathf.Clamp((gap-1.2f)*4,0,Captain ? 3.8f : 3.1f));
        else Walk(0);
    }

    void Walk(float speed)
    {
        var scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * facing;
        transform.localScale = scale;
        speed = EnemyStatsApplier.Speed(this, speed);
        float vx = Mathf.MoveTowards(rb.linearVelocity.x,speed*facing,Time.fixedDeltaTime*22);
        rb.linearVelocity = new Vector2(vx,rb.linearVelocity.y);
    }

    IEnumerator Strike(bool close)
    {
        float delay = close ? 0.37f : 0.56f;
        Vector2 Aim() => ((Vector2)player.transform.position - rb.position).normalized;
        var dir = Aim();
        art.Warn(delay,close ? 1.7f : 6f,close ? Vector2.right*facing : dir);
        yield return new WaitForSeconds(delay);
        if (player && player.Current > 0)
        {
            art.Swing(close ? 1.7f : 1f);
            if (close)
            {
                Slashes++;
                art.Cut(player,facing,1.7f,Captain ? 14 : 9);
            }
            else if (bolt)
            {
                int count = Captain && Archer ? 3 : 1;
                for (int i=0;i<count;i++)
                {
                    Vector2 ray = Quaternion.Euler(0,0,(i-(count-1)*0.5f)*12) * dir;
                    var p = Instantiate(bolt,rb.position + ray*0.6f,Quaternion.identity);
                    p.Launch(ray,gameObject);
                    art.Streak(p.gameObject);
                    Shots++;
                }
            }
        }
        yield return new WaitForSeconds(0.32f);
        next = Time.time + EnemyStatsApplier.Cooldown(this, close ? 0.65f : Archer ? 1.32f : 2.2f);
        meleeReady = close ? next : Time.time + EnemyStatsApplier.Cooldown(this, .23f);
        attack = null;
    }
}
