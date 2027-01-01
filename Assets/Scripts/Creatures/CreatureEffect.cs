using UnityEngine;
using static UnityEngine.Mathf;

// Transient effects live independently of the caster. Clouds and airborne rocks
// complete their lifetimes even when the enemy that created them dies.
public sealed class CreatureEffect : MonoBehaviour
{
    enum Motion { Fade, Travel, Arc, Cloud, Burst, Line }
    Motion mode;
    CreatureArt art;
    CreatureFx sprite;
    SpriteRenderer view;
    Vector2 start, end, velocity;
    float age, duration, radius, rise, hitDelay;
    Health target;
    Collider2D hurtbox;
    int damage;
    // Cac vien cung mot loat chia se mot lan trung, khong anh huong don cua quai khac.
    public sealed class Volley { internal bool hit; }
    Volley volley;
    bool friendly;
    Color color;
    Vector3 size;
    static int Ground => LayerMask.GetMask("Ground");
    static int Enemies => LayerMask.GetMask("Enemy");

    static CreatureEffect New(CreatureArt art,CreatureFx sprite,Vector2 p,float life,Color tint,int order=10)
    {
        var go=new GameObject(sprite.ToString());
        go.transform.position=p;
        var fx=go.AddComponent<CreatureEffect>();
        fx.art=art;
        fx.sprite=sprite;
        fx.start=p;
        fx.duration=Max(life,.01f);
        fx.view=go.AddComponent<SpriteRenderer>();
        fx.view.sprite=art.effects[(int)sprite];
        fx.view.sharedMaterial=art.ink;
        fx.view.sortingOrder=order;
        fx.view.color=fx.color=tint;
        return fx;
    }

    void SetSize(float width,float height)
    {
        Vector2 unit=view.sprite.bounds.size;
        size=new Vector3(width/unit.x,height/unit.y,1);
        transform.localScale=size;
    }

    void Aim(Vector2 delta) => transform.rotation=Quaternion.Euler(0,0,Atan2(delta.y,delta.x)*Rad2Deg);

    public static void Flash(CreatureArt art,Vector2 p,Color tint,float width,CreatureFx icon=CreatureFx.Flash,float life=.32f)
    {
        var f=New(art,icon,p,life,tint,13);
        f.SetSize(width,width);
        f.velocity=Vector2.up*(icon==CreatureFx.Flash ? 0 : 1.5f);
    }

    public static void Line(CreatureArt art,Vector2 a,Vector2 b,Color tint,float thickness,float life,CreatureFx icon=CreatureFx.Dot)
    {
        var f=New(art,icon,(a+b)/2,life,tint,icon==CreatureFx.Dot ? 6 : 10);
        f.Aim(b-a);
        f.SetSize((b-a).magnitude,thickness);
        f.mode=Motion.Line;
    }

    public static void Mark(CreatureArt art,Vector2 p,float r,Color color,float time)
    {
        Line(art,p+Vector2.left*r,p+Vector2.right*r,color,.11f,time);
        var f=New(art,CreatureFx.Warning,p+Vector2.up*.45f,time,color,9);
        f.SetSize(.6f,.76f);
        f.mode=Motion.Line;
    }

    void Bind(Health player,int amount,float range)
    {
        target=player;
        if(player) hurtbox=player.GetComponent<Collider2D>();
        damage=amount;
        radius=range;
    }

    public static void Shot(CreatureArt art,CreatureFx icon,Vector2 p,Vector2 speed,Health player,int damage,float radius,float life,Volley volley=null)
    {
        var f=New(art,icon,p,life,Color.white);
        f.volley=volley;
        f.mode=Motion.Travel;
        f.friendly=!player;
        f.Bind(player,damage,radius);
        f.velocity=speed;
        f.Aim(speed);
        f.SetSize(icon==CreatureFx.Crescent ? 1.05f:radius*3.6f,radius*2.3f);
    }

    public static void Lob(CreatureArt art,Health player,Vector2 p,Vector2 ground,float time,float height,int amount,bool poison,float radius)
    {
        var fx=New(art,poison?CreatureFx.Poison:CreatureFx.Ember,p,time,Color.white);
        fx.mode=Motion.Arc;
        fx.end=ground;
        fx.rise=height;
        fx.Bind(player,amount,radius);
        fx.SetSize(.7f,.7f);
        Mark(art,ground,radius,poison?new Color(.57f,1,.14f):new Color(1,.38f,.12f),time);
    }

    public static void GroundZone(CreatureArt art,Health player,Vector2 p,float r,int amount,bool poison,float life)
    {
        var f=New(art,poison?CreatureFx.Smoke:CreatureFx.Flame,p+Vector2.up*.62f,life,Color.white,poison?5:9);
        f.mode=poison ? Motion.Cloud : Motion.Burst;
        f.Bind(player,amount,r);
        f.SetSize(r*2,1.52f);
        if(!poison) f.transform.rotation=Quaternion.Euler(0,0,90);
        if(!poison) f.SetSize(1.75f,r*2);
    }

    // Ignore one-way floors for lateral shots. The actual sweep prevents fast
    // rounds travelling through a thin wall or skipping an enemy at low FPS.
    readonly RaycastHit2D[] hits=new RaycastHit2D[16];
    void Travel(float dt)
    {
        Vector2 p=transform.position,step=velocity*dt;
        float dist=step.magnitude;
        var filter=new ContactFilter2D();
        filter.SetLayerMask(Ground | (friendly?Enemies:0));
        filter.useTriggers=false;
        int count=Physics2D.CircleCast(p,Min(radius,.16f),velocity.normalized,filter,hits,dist);
        for(int i=0;i<count;i++)
        {
            var hit=hits[i];
            if(hit.collider.usedByEffector) continue;
            if((Enemies & 1<<hit.collider.gameObject.layer)!=0)
            {
                var hp=hit.collider.GetComponentInParent<Health>();
                if(!hp || hp.Current<=0) continue;
                hp.TakeDamage(new DamageInfo{Amount=damage,Source=gameObject,Knockback=new Vector2(Sign(velocity.x)*2,1.4f)});
            }
            Flash(art,hit.point,friendly?Color.cyan:new Color(1,.55f,.2f),.86f);
            Destroy(gameObject);
            return;
        }
        if(!friendly && hurtbox && target && target.Current>0)
        {
            var c=(Vector2)hurtbox.bounds.center-p;
            var near=p+step*Clamp01(Vector2.Dot(c,step)/Max(.000001f,step.sqrMagnitude));
            if((hurtbox.ClosestPoint(near)-near).sqrMagnitude<=radius*radius)
            {
                if(!target.IsInvincible && (volley==null || !volley.hit))
                {
                    if(volley!=null)volley.hit=true;
                    Hurt(Sign(velocity.x));
                }
                Flash(art,near,new Color(1,.63f,.29f),.7f);
                Destroy(gameObject);
                return;
            }
        }
        transform.position=p+step;
        if(sprite==CreatureFx.Crescent) transform.localScale=size*(1+.12f*Sin(age*18));
    }

    public bool IsPlayerBolt => friendly && sprite==CreatureFx.Bolt;

    void Hurt(float dir)
    {
        target.TakeDamage(new DamageInfo{Amount=damage,Source=gameObject,Knockback=new Vector2(dir*3.2f,3.8f)});
    }

    void Update()
    {
        if(Time.deltaTime<=0)return;
        age+=Time.deltaTime;
        float u=Clamp01(age/duration);
        switch(mode)
        {
            case Motion.Fade:
                transform.position=start+velocity*age;
                transform.localScale=size*(.65f+.65f*Sin(u*PI*.7f));
                view.color=new Color(color.r,color.g,color.b,color.a*(1-u*u));
                break;
            case Motion.Line:
                view.color=new Color(color.r,color.g,color.b,color.a*(.69f+.29f*Sin(age*27)));
                break;
            case Motion.Travel:
                Travel(Time.deltaTime);
                break;
            case Motion.Arc:
                transform.position=Vector2.Lerp(start,end,u)+Vector2.up*(4*rise*u*(1-u));
                transform.Rotate(0,0,Time.deltaTime*410);
                if(u>=1)
                {
                    bool toxin=sprite==CreatureFx.Poison;
                    GroundZone(art,target,end,radius,damage,toxin,toxin?3.7f:.74f);
                    Flash(art,end+Vector2.up*.2f,toxin?Color.green:Color.yellow,1.4f);
                }
                break;
            default:
                bool cloud=mode==Motion.Cloud;
                view.flipY=!cloud && (int)(age*15)%2==0;
                view.flipX=cloud && (int)(age*3)%2==0;
                view.color=new Color(1,1,1,(cloud?.77f:.96f)*Min(1,(1-u)*5));
                transform.localScale=size*(1+.065f*Sin(age*13));
                if(target && hurtbox && target.Current>0 && age>=hitDelay)
                {
                    Vector2 delta=hurtbox.ClosestPoint(start)-start;
                    if(Abs(delta.x)<radius && Abs(delta.y)<.78f && !target.IsInvincible)
                    {
                        hitDelay=age+.9f;
                        if(cloud) CreaturePoison.Infect(target,art,damage);
                        else Hurt(Sign(target.transform.position.x-start.x));
                    }
                }
                break;
        }
        if(age>=duration)Destroy(gameObject);
    }
}
