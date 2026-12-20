using System.Collections;
using UnityEngine;

public sealed class NightGuard : MonoBehaviour
{
    public bool Captain { get; private set; }
    public bool Archer { get; private set; }
    public int Shots { get; private set; }
    public int Slashes { get; private set; }

    Rigidbody2D rb;
    Health player, hp;
    Projectile bolt;
    NightArmor art;
    Vector2 bounds;
    float next, stun, homeY, meleeReady;
    int facing = 1;
    bool engaged;
    Coroutine attack;

    internal static NightGuard Assign(GameObject go, bool elite, float left, float right, Health hero, Projectile ammo)
    {
        if (go.TryGetComponent(out EnemyAI sword)) sword.enabled = false;
        if (go.TryGetComponent(out RangedEnemyAI ranged)) ranged.enabled = false;
        var guard = go.AddComponent<NightGuard>();
        guard.Archer = ranged != null;
        guard.Captain = elite;
        guard.bounds = new Vector2(left,right);
        guard.homeY = go.transform.position.y - 0.5f;
        guard.player = hero;
        guard.bolt = ammo;
        guard.hp = go.GetComponent<Health>();
        guard.hp.SetEncounterHealth(elite ? 65 : guard.Archer ? 30 : 40);
        return guard;
    }

    void Start()
    {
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
        rb.linearVelocity = new Vector2(Archer ? 0 : hit.Knockback.x * (Captain ? 0.25f : 0.5f),hit.Knockback.y);
    }

    void Die() => Destroy(gameObject);

    void FixedUpdate()
    {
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
        transform.localScale = new Vector3(facing,1,1);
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
        next = Time.time + (close ? 0.65f : Archer ? 1.32f : 2.2f);
        meleeReady = close ? next : Time.time + .23f;
        attack = null;
    }
}
