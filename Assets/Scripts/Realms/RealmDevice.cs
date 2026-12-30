using UnityEngine;
using static RealmLayout;
using static UnityEngine.Mathf;

// Physics and warning art share the same clock, including during pause and hit-stop.
internal sealed class RealmDevice
{
    readonly Device type;
    readonly float x,y;
    readonly int size;
    readonly SpriteRenderer plate, effect, halo;
    Rigidbody2D hero,platform;
    Health health;
    BoxCollider2D floor;
    float triggered=-20, nextHit;
    bool armed=true;

    public RealmDevice(Device type,float x,float y,int size,SpriteRenderer plate,SpriteRenderer effect,SpriteRenderer halo)
    {
        this.type=type; this.x=x; this.y=y; this.size=size;
        this.plate=plate; this.effect=effect; this.halo=halo;
    }

    public void Bind(Rigidbody2D body,Health hp,BoxCollider2D box)
    {
        hero=body;health=hp;floor=box;
        platform=box ? box.attachedRigidbody : null;
    }

    public void Step(float t,float dt)
    {
        float feet=hero.position.y-.91f-y;
        float center=platform ? platform.position.x : x+size*.5f;
        float half=type==Device.Ferry ? 1.8f : size*.5f;
        bool over=Abs(hero.position.x-center)<half+.18f;
        bool riding=over && Abs(feet)<.16f && hero.linearVelocity.y<=.1f;
        switch(type)
        {
            case Device.Ferry:
                float u=.5f-.5f*Cos(t*1.35f+x*.43f);
                float dest=x+u*size;
                float dx=MoveTowards(platform.position.x,dest,dt*4.7f)-platform.position.x;
                if(riding && !Physics2D.Raycast(hero.position,Vector2.right*Sign(dx),Abs(dx)+.44f,1<<floor.gameObject.layer))
                    hero.position+=Vector2.right*dx;
                platform.MovePosition(platform.position+Vector2.right*dx);
                plate.transform.position=new Vector3(platform.position.x,y-.25f);
                effect.transform.position=new Vector3(platform.position.x,y-.57f);
                break;
            case Device.Crumble:
                if(riding && armed){triggered=t;armed=false;}
                float age=t-triggered;
                if(age>2.8f) armed=true;
                floor.enabled=armed || age<.76f;
                plate.enabled=floor.enabled;
                plate.color=armed ? Color.white : Color.Lerp(Color.white,Color.red,.5f+.5f*Sin(t*52));
                effect.enabled=!armed;
                effect.color=new Color(1,.53f,.22f,age<.76f ? 1 : .32f);
                break;
            case Device.Spring:
                if(riding && t>=nextHit)
                {
                    hero.linearVelocity=new Vector2(hero.linearVelocity.x,23.6f);
                    nextHit=t+.38f;
                }
                effect.transform.position=new Vector3(center,y+.65f+Repeat(t*1.6f,1.3f));
                effect.color=new Color(.68f,1,.88f,1-.65f*Repeat(t*1.6f,1.3f)/1.3f);
                halo.color=new Color(.32f,1,.81f,.58f+.24f*Sin(t*5));
                break;
            default:
                bool bolt=type==Device.Lightning;
                float phase=Repeat(t+x*.37f,bolt ? 3.45f : 3.1f);
                float height=bolt ? 8 : 3.8f;
                bool active=phase<(bolt ? .46f : .98f);
                bool warning=phase>(bolt ? 2.35f : 2.16f);
                effect.enabled=active || warning;
                effect.color=new Color(1,1,1,active ? 1 : .22f+.12f*Sin(t*26));
                effect.flipX=(int)(t*16)%2==0;
                plate.color=warning ? new Color(1,.42f,.22f) : Color.white;
                halo.enabled=active || warning;
                halo.color=new Color(1,bolt?.15f:.48f,.16f,active?.95f:.5f+.36f*Sin(t*25));
                if(active && over && feet>-.6f && feet<height && t>=nextHit && !health.IsInvincible)
                {
                    health.TakeDamage(new DamageInfo{Amount=bolt?21:16,Source=plate.gameObject,
                        Knockback=new Vector2(hero.position.x<center?-3:3,7)});
                    nextHit=t+1.1f;
                }
                break;
        }
    }
}

internal sealed partial class RealmArt
{
    // Small local sprites use a centred pivot so moving colliders can carry the artwork.
    Sprite Cut(int width,int height,System.Func<int,int,Color32> sample)
    {
        var image=new Color32[width*height];
        for(int j=0;j<height;j++)
        for(int i=0;i<width;i++) image[j*width+i]=sample(i,j);
        return SpriteOf(image,width,height);
    }

    public RealmDevice Machine(Device type,float x,float y,int size)
    {
        bool moving=type==Device.Ferry, crack=type==Device.Crumble;
        bool spring=type==Device.Spring, bolt=type==Device.Lightning;
        int w=moving?58:size*16, tint=spring?0x5cffcb:bolt?0xff367a:moving?0x68eaff:0xff9f37;
        float cx=moving ? x : x+size*.5f;
        Sprite baseSprite=Cut(w,8,(i,j)=>{
            if(j==7) return C(crack?0xff6944:spring?0x9dffdf:0xffe199);
            if(crack && j>=4 && i%11==0) return C(0xffdb8f);
            if(i%13<2 || j==0) return C(0x201529);
            if(j==6 || j==1) return C(0x905549);
            if(crack && (i+j*2)%11<2) return C(0x221428);
            if((i%13==7 || i%13==8) && j>2) return C(tint);
            return C(0x4b3747);
        });
        var plate=Show(type.ToString(),baseSprite,cx,y-.25f,-1);

        int height=bolt ? 128 : spring ? 20 : moving || crack ? 6 : 61;
        Sprite fx=Cut(w,height,(i,j)=>{
            if(spring)
                return Abs(Abs(i-w/2)*.72f+j%10-8)<1.45f && Abs(i-w/2)<11 ? C(0x83ffdb) : default;
            if(moving || crack) return (i+j)%8<4 ? C(tint,0,190) : default;
            if(bolt)
            {
                float u=i-w*.5f-6*Sin(j*.16f)-2*Sin(.61f*j);
                float arc=Abs(Abs(u)-((j+5)%31)*.44f-2*Sin(j*.65f));
                float d=Abs(u);
                if(arc<1) return C(0xff759b);
                if(d<1.8f) return C(0xfffabe);
                if(d<4 || i==0 || i==w-1) return C(tint);
                return C(tint,0,68);
            }
            float f=j/(float)height;
            float heat=1-f+.22f*Sin(i*.55f+f*4)+.1f*Sin(i*.9f-f*9);
            return heat<.18f ? default : C(heat>.85f ? 0xfff6a1 : heat>.5f ? 0xffae23 : 0xf53e17,0,221);
        });
        var flame=Show("Tín hiệu",fx,cx,y+height/32f,2);
        var halo=Show("Ánh bẫy",bloom,cx,y+.3f,-2);
        halo.transform.localScale=new Vector3(1.4f,1,1);
        halo.color=C(tint,0,160);
        if(moving)
        {
            var rail=Cut(size*16,3,(i,j)=>i%12<2 || j==1 ? C(0x83d6fc,0,140) : default);
            Show("Quỹ đạo",rail,x+size*.5f,y-.58f,-5);
            halo.enabled=false;
        }
        if(crack) halo.enabled=flame.enabled=false;
        if(!spring && !moving && !crack)
        {
            var icon=Cut(13,13,(i,j)=>{
                int a=Abs(i-6);
                if(a>6-j/2) return default;
                if(j<2 || a>=5-j/2) return C(0xff9c45);
                return a==0 && j>1 && j<9 && j!=4 ? C(0xffde64) : C(0x301224);
            });
            Show("Cảnh báo",icon,cx,y-.98f,1);
        }
        return new RealmDevice(type,x,y,size,plate,flame,halo);
    }
}
