using UnityEngine;

// Trang bi va hieu ung rieng cua nhan vat trong Level_01_GOTY.
public sealed class HeroBlade : MonoBehaviour
{
    static readonly Color Ice = new Color32(65,241,255,255);
    static readonly Color Gold = new Color32(255,186,48,255);
    static readonly Color Blue = new Color32(28,99,224,255);
    [SerializeField] LineRenderer[] arcs = new LineRenderer[3], sparks = new LineRenderer[10], tails = new LineRenderer[3];
    [SerializeField] LineRenderer scarf, hem;
    SpriteRenderer hero;
    [SerializeField] SpriteRenderer armor;
    internal DungeonDACN.Networking.RemotePlayerAvatar Remote { get; set; }
    PlayerMovement motor;
    Sprite badge;
    Material ink;
    Vector3 impact, origin, last;
    float swing = -5, hit = -5, dash = -5;
    int stage, direction;
    bool strong, sliding;
    public bool ArcVisible => arcs[0] && arcs[0].enabled;
    public bool DashVisible => tails[0] && tails[0].enabled;

    void Awake()
    {
        hero = GetComponent<SpriteRenderer>();
        motor = GetComponent<PlayerMovement>();
        // Ban sao mang da co cac hieu ung con cua nhan vat goc.
        if (armor && scarf && hem)
        {
            last = transform.position;
            return;
        }
        armor = Part("Giap vai sao bang").AddComponent<SpriteRenderer>();
        ink = armor.sharedMaterial;
        armor.sortingLayerID = hero.sortingLayerID;
        armor.sortingOrder = hero.sortingOrder+1;
        badge = Badge();
        armor.sprite = badge;
        armor.transform.localScale = Vector3.one / Mathf.Abs(transform.lossyScale.x);
        scarf = Stroke("Khan choang",13,-1);
        hem = Stroke("Vien lua",13,-1);
        for (int i=0;i<arcs.Length;i++)
        {
            arcs[i] = Stroke("Cung kiem",30,5);
            tails[i] = Stroke("Du anh",3,2);
        }
        for (int i=0;i<sparks.Length;i++) sparks[i] = Stroke("Tia lua",2,6);
        last = transform.position;
    }

    GameObject Part(string label)
    {
        var go = new GameObject(label);
        go.transform.SetParent(transform,false);
        return go;
    }

    static Sprite Badge()
    {
        string[] rows = {
            "....gggg......",
            "..ggwwwwgg...g",
            ".gwppppppgggg.",
            "gwppbbbbggmmg.",
            "gpbbiibbgmawg.",
            "gbbiaaibgmamg.",
            "gbbbaibgggmg..",
            ".ggbbbgg..g...",
            "...gggg......."
        };
        Color[] palette = {Gold,Color.white,new Color32(136,183,228,255),new Color32(21,38,85,255),Ice,Color.white,Blue};
        var tex = new Texture2D(14,9,TextureFormat.RGBA32,false) { filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp };
        for (int y=0;y<9;y++)
            for (int x=0;x<14;x++)
            {
                int index = "gwpbiam".IndexOf(rows[y][x]);
                tex.SetPixel(x,8-y,index<0 ? Color.clear : palette[index]);
            }
        tex.Apply(false,true);
        return Sprite.Create(tex,new Rect(0,0,14,9),Vector2.one*.5f,23,0,SpriteMeshType.FullRect);
    }

    LineRenderer Stroke(string label,int count,int order)
    {
        var line = Part(label).AddComponent<LineRenderer>();
        line.sharedMaterial = ink;
        line.useWorldSpace = true;
        line.sortingLayerID = hero.sortingLayerID;
        line.sortingOrder = hero.sortingOrder+order;
        line.positionCount = count;
        line.enabled = false;
        return line;
    }

    static void Paint(LineRenderer line,Color first,Color final,float width,float tip)
    {
        line.enabled = true;
        line.startWidth = width;
        line.endWidth = tip;
        line.startColor = first;
        line.endColor = final;
    }

    public void Slash(int step,int facing)
    {
        swing = Time.time;
        stage = step;
        direction = facing;
    }

    public void Impact(Vector3 point,bool finisher)
    {
        hit = Time.time;
        impact = point;
        strong = finisher;
    }

    void LateUpdate()
    {
        Vector3 pos = transform.position;
        bool moving = Remote ? Remote.Dashing : motor.IsDashing;
        if (moving && !sliding)
        {
            origin = last;
            swing = -5;
        }
        if (moving) dash = Time.time;
        sliding = moving;
        last = pos;
        Dress(pos,Remote ? Remote.Facing : motor.FacingDirection);
        Cut(pos);
        Burst();
        Rush(pos);
    }

    void Dress(Vector3 pos,int face)
    {
        bool alive = (Remote ? !Remote.IsDead : motor.enabled) && hero.enabled;
        armor.enabled = scarf.enabled = hem.enabled = alive;
        if (!alive) return;
        float pace = Mathf.Clamp01(Mathf.Abs(Remote ? Remote.SpeedX : motor.Velocity.x)/8);
        float bob = .04f*Mathf.Sin(Time.time*(5+pace*12));
        Vector3 shoulder = pos + new Vector3(-.13f*face,sliding ? -.22f : .17f+bob,0);
        armor.transform.position = shoulder;
        armor.color = new Color(1,1,1,hero.color.a);
        var silk = sliding ? Ice : Blue;
        silk.a = hero.color.a;
        Paint(scarf,silk,new Color(.12f,.22f,.66f,hero.color.a),.27f,.025f);
        Paint(hem,Gold,Ice,.05f,.012f);
        for (int i=0;i<=12;i++)
        {
            float u = i/12f;
            float x = u*(.63f+pace*.72f);
            float y = .13f-u*(.83f-pace*.72f)+u*.11f*Mathf.Sin(Time.time*10-u*7);
            var p = shoulder + new Vector3(-face*x,y,0);
            scarf.SetPosition(i,p);
            hem.SetPosition(i,p+Vector3.up*.115f*(1-u));
        }
    }

    void Cut(Vector3 pos)
    {
        float t = (Time.time-swing)/(stage==3 ? .33f : .22f);
        for (int n=0;n<3;n++)
        {
            var line = arcs[n];
            if (t>=1) { line.enabled=false; continue; }
            bool heavy = stage==3;
            Color tint = heavy ? Gold : stage==1 ? Ice : new Color(.58f,.56f,1);
            float speed = Mathf.Min(1,t*1.45f);
            float strength = 1-t*t;
            Color core = n==0 ? tint : Color.white;
            core.a = strength;
            Paint(line,new Color(tint.r,tint.g,tint.b,0),core,.012f,strength*(n==0 ? heavy ? .37f : .24f : .055f));
            for (int i=0;i<30;i++)
            {
                float u = i/29f;
                float angle = (1.32f - speed*2.52f + (1-u)*1.94f - .57f)*(stage==2 ? -1 : 1);
                float r = (heavy ? 2.43f : 1.95f)-n*.14f;
                float y = Mathf.Sin(angle)*(heavy ? 1.2f : 1);
                if (heavy && n==2) y = -y;
                line.SetPosition(i,pos+new Vector3(direction*r*Mathf.Cos(angle),y,0));
            }
        }
    }

    void Burst()
    {
        float t = (Time.time-hit)/.24f;
        for (int i=0;i<sparks.Length;i++)
        {
            var line = sparks[i];
            if (t>=1) { line.enabled=false; continue; }
            float a = i*2.4f;
            var ray = new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*(strong ? 1.55f : 1f)*(.65f+i%4*.17f);
            Paint(line,Color.white,i%2==0 ? Gold : Ice,.075f*(1-t),0);
            line.SetPosition(0,impact+ray*t*.78f);
            line.SetPosition(1,impact+ray*(.32f+t*.7f));
        }
    }

    void Rush(Vector3 pos)
    {
        float t = (Time.time-dash)/.16f;
        for (int i=0;i<3;i++)
        {
            var line = tails[i];
            if (t>=1 || (origin-pos).sqrMagnitude>36) { line.enabled=false; continue; }
            float y = (i-1)*.32f;
            Paint(line,Color.clear,i==1 ? Color.white : Ice,.01f,(1-t)*(i==1 ? .21f : .08f));
            line.SetPosition(0,Vector3.Lerp(origin,pos,t)+Vector3.up*y);
            line.SetPosition(1,Vector3.Lerp(origin,pos,.5f+.5f*t)+Vector3.up*y*.66f);
            line.SetPosition(2,pos+Vector3.up*y*.4f);
        }
    }

    void OnDestroy()
    {
        if (badge) { Destroy(badge.texture); Destroy(badge); }
    }
}