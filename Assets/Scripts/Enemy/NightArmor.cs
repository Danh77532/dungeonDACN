using UnityEngine;

public sealed class NightArmor : MonoBehaviour
{
    SpriteRenderer body, weapon;
    LineRenderer guide, arc;
    Color accent;
    Rigidbody2D rb;
    bool reaper, aiming;
    TrailRenderer edge;
    float start, end, slash = -10f, size, wind, step;
    Sprite suit, steel;
    public bool Warning => aiming;
    public bool Swinging => Time.time - slash < 0.26f;

    // Ve tung hang diem anh, tu tren xuong duoi.
    static Sprite Draw(string[] rows, Color[] colors, float density, Vector2 pivot)
    {
        int w = 32, h = rows.Length;
        var tex = new Texture2D(w,h,TextureFormat.RGBA32,false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[w*h];
        for (int y=0;y<h;y++)
            for (int x=0;x<rows[y].Length;x++)
            {
                int i = "#smpgfwra".IndexOf(rows[y][x]);
                if (i>=0) pixels[(h-y-1)*w+x] = colors[i];
            }
        tex.SetPixels32(pixels);
        tex.Apply(false,true);
        return Sprite.Create(tex,new Rect(0,0,w,h),pivot,density,0,SpriteMeshType.FullRect);
    }

    public void Dress(bool boss, bool captain, bool bow)
    {
        reaper = boss;
        rb = GetComponent<Rigidbody2D>();
        accent = boss ? new Color(1,.11f,.28f) : bow ? new Color(.18f,1,.96f) : new Color(1,.46f,.14f);
        var cloth = boss ? new Color(.52f,.025f,.16f) : bow ? new Color(.04f,.36f,.43f) : new Color(.42f,.09f,.19f);
        if(boss && DungeonRun.Current)
        {
            accent=new[]{new Color(1,.72f,.23f),Color.cyan,new Color(.43f,1,.65f),new Color(.76f,.55f,1),accent}[DungeonRun.Floor];
            cloth=Color.Lerp(Color.black,accent,.36f);
        }
        var trim = captain || boss ? new Color(1,.71f,.24f) : new Color(.59f,.72f,.8f);
        Color[] ink = {new Color32(13,10,28,255),new Color32(41,33,62,255),new Color32(82,79,112,255),
            new Color32(161,167,194,255),trim,cloth,Color.white,new Color32(102,44,44,255),accent};
        string[] mask = {
            boss ? "......g........g........g" : captain ? "...........#fffffff#" : "",
            boss ? "......gg......gwg......gg" : captain ? ".........#fffaaffffff#" : "",
            boss ? ".......gg....#gag#....gg" : captain ? ".......#ffff#ggg#..#ff#" : "",
            boss ? ".......#gg###ggwgg###gg#" : captain ? ".......#ff#gggaggg#" : "",
            bow ? ".........#fffffffffff#" : "..........#mmppppppp#",
            bow ? "........#fffgffffffggg#" : ".........#smppwwwpppm#",
            "........#smmmpgggggppp#",
            "........#smmggppppppggg#",
            "........#ssmg##########",
            "........#ssmg##aa###aa#",
            ".........#smg##wa###wa#",
            ".........#ssgp####m###",
            "........#ff#mgpp#p#p#",
            ".......#fffffgmppppgff#",
            ".....#ggggg#ffggagggggg#",
            "....#gpwwwpp#ffgwgf#pppg#",
            "...#gpppmmmms#ffff#smmmpg#",
            "...#gmmsssgggg#ggg#gggggg#",
            "....#ggggg#smpggaggg#mm#",
            "....#fr#pm#ssmpgggp#s#pg#",
            "...#ffr#ms#gmsspppsmg#mm#",
            "...#ff#ggg#sggmsmsggr#gg#",
            "..#ffr#ppp#sssggggss#ppp#",
            "..#ffr#mmm#ggggwgggg#mmm#",
            ".#ffrrr###smp#gag#pm####",
            ".#frfr#smpmm#ffgff#mpm#",
            "#fr#fr#gmmg#rffgffr#gmg#",
            "#r.#fr#ggg#rrffgffrr#gg#",
            boss ? "#..#ffrrrffr#ffgff#rfff#" : "...#r#smmp#..#fgf#..#mp#",
            boss ? "...#frffrrr#rffgffr#rfff#" : ".....#gppg#...#g#...#gpg#",
            boss ? "..#fr#frrr#rrffgffrr#rff#" : ".....#mmm#..........#mm#",
            boss ? ".#rr.#fr##rffr#g#rffr#.rr#" : "....#smpmp#........#smppp#",
            boss ? ".#...#r#..#fr#...#rf#....#" : "....#######........#######"
        };
        string[] scythe = {
            "....#gggggggggggg##",
            "..#ggpwwwwwwwwwwppggg#",
            ".#gmpgggmmmmmmppwwwppgg#",
            "#gggggagggssssmmmmppwwwpg#",
            "..#mgawaagaaaaaaaaaaappwwp#",
            "...#ggagg#........#aaaamwwp#",
            "....#gpg#.............#aamwp#",
            ".....#g#.................#awp#",
            ".....#p#...................#wp#",
            ".....#p#.....................#w#",
            ".....#m#",".....#m#",".....#g#",".....#f#",".....#f#",".....#g#",
            ".....#m#",".....#p#",".....#m#",".....#p#",".....#m#",".....#p#",
            ".....#g#","....#ppp#","....#mmm#",".....#g#",".....#f#",".....#f#",
            ".....#g#",".....#m#",".....#m#",".....#g#",".....#a#","......w"
        };
        string[] sword = {
            "......w",".....#wa",".....#wa","....#pwa","....#pwa","....#pwa","....#pwa","....#pwa",
            "....#pwa","....#pwa","....#pwa","....#pwa","....#pwa","....#pwa","....#pwa",
            "..g.#pwa.g","..gggggggg","....#ga#",".....#g#","....#ppp#","....#mmm#",".....#g#","......a"
        };
        string[] crossbow = {
            "..g","..#g","..a#g","..a.#g","..a..#g","..a...#p","..a....#p","..a.....#p",
            "..a.....#g","..a.....#g","..a....#gg....a","..wwwwwwwwwwwwwa","..a....#gg....a",
            "..a.....#g","..a.....#g","..a.....#p","..a....#p","..a...#p","..a..#g","..a.#g","..a#g","..#g","..g"
        };
        suit = Draw(mask,ink,boss ? 12 : captain ? 18 : 21,new Vector2(.5f,0));
        steel = Draw(boss ? scythe : bow ? crossbow : sword,ink,boss ? 11 : captain ? 17 : 20,
            new Vector2(6.5f/32,boss ? .3f : bow ? .5f : .15f));
        var visual = transform.Find("Visual");
        if (visual && visual.TryGetComponent(out Animator animator)) animator.enabled = false;
        if (visual && visual.TryGetComponent(out EnemyVisualAnimator motion)) motion.enabled = false;
        body = visual ? visual.GetComponent<SpriteRenderer>() : null;
        if (!body) body = Child("Giap").AddComponent<SpriteRenderer>();
        body.transform.localScale = Vector3.one / Mathf.Abs(transform.lossyScale.x);
        body.sprite = suit;
        body.sortingOrder = 4;
        weapon = Child(boss ? "Luoi hai" : bow ? "Cung" : "Kiem").AddComponent<SpriteRenderer>();
        weapon.sprite = steel;
        weapon.sortingOrder = 6;
        weapon.transform.localScale = body.transform.localScale;
        if (boss)
        {
            var tip = Child("Lua luoi hai");
            tip.transform.SetParent(weapon.transform,false);
            tip.transform.localPosition = new Vector3(2.1f,1.38f,0);
            Streak(tip);
            edge = tip.GetComponent<TrailRenderer>();
            edge.startWidth = .32f;
            edge.emitting = false;
        }
        guide = Line("Bao don",2);
        arc = Line("Vet chem",24);
    }

    GameObject Child(string label)
    {
        var go = new GameObject(label);
        go.transform.SetParent(transform,false);
        return go;
    }

    LineRenderer Line(string label,int points)
    {
        var line = Child(label).AddComponent<LineRenderer>();
        line.sharedMaterial = weapon.sharedMaterial;
        line.sortingOrder = 7;
        line.useWorldSpace = false;
        line.positionCount = points;
        line.enabled = false;
        return line;
    }

    public void Streak(GameObject arrow)
    {
        var trail = arrow.AddComponent<TrailRenderer>();
        trail.sharedMaterial = weapon.sharedMaterial;
        trail.time = .18f;
        trail.startWidth = .14f;
        trail.endWidth = 0;
        trail.startColor = accent;
        trail.endColor = Color.clear;
        trail.sortingOrder = 6;
    }

    public void Warn(float duration,float distance,Vector2 direction)
    {
        start = Time.time;
        end = start + duration;
        aiming = guide.enabled = true;
        guide.SetPosition(0,Vector3.zero);
        guide.SetPosition(1,transform.InverseTransformVector(direction*distance));
    }

    public void Cancel()
    {
        aiming = guide.enabled = false;
        wind = 0;
    }

    public void Swing(float radius)
    {
        Cancel();
        slash = Time.time;
        size = radius;
    }

    public void Cut(Health target,int facing,float reach,int damage)
    {
        if (!target) return;
        Vector2 delta = target.transform.position - transform.position;
        if (delta.x*facing < -.2f || Mathf.Abs(delta.x)>reach || Mathf.Abs(delta.y) > (reaper ? 1.45f : 1.1f)) return;
        target.TakeDamage(new DamageInfo { Amount=damage, Source=gameObject, Knockback=new Vector2(facing*6,4) });
    }

    void LateUpdate()
    {
        if (!body || !weapon) return;
        float scale = Mathf.Abs(transform.lossyScale.x);
        step += Mathf.Abs(rb.linearVelocity.x)*Time.deltaTime*4;
        float bob = .022f*Mathf.Sin(Time.time*4) + .07f*Mathf.Abs(Mathf.Sin(step));
        body.transform.localPosition = Vector3.up*(-.5f+bob);
        body.transform.localRotation = Quaternion.Euler(0,0,Mathf.Sin(step)*3);
        weapon.transform.localPosition = new Vector3(.38f,.06f+bob,0);
        if (aiming)
        {
            wind = Mathf.InverseLerp(start,end,Time.time);
            guide.startWidth = .035f + wind*.07f;
            guide.endWidth = .02f;
            guide.startColor = Color.Lerp(accent,Color.white,wind);
            guide.endColor = accent;
        }
        float t = Mathf.Clamp01((Time.time-slash)/.26f);
        float angle = -12 + wind*55;
        arc.enabled = t < 1;
        if (edge) edge.emitting = t < .65f || Mathf.Abs(rb.linearVelocity.x) > 10;
        if (arc.enabled)
        {
            angle = t < .64f ? Mathf.Lerp(43,-111,t/.64f) : Mathf.Lerp(-111,-12,(t-.64f)/.36f);
            arc.startWidth = .01f;
            arc.endWidth = (1-t)*(reaper ? .42f : .23f);
            arc.startColor = new Color(accent.r,accent.g,accent.b,0);
            arc.endColor = Color.Lerp(Color.white,accent,t);
            for (int i=0;i<24;i++)
            {
                float a = (114-i*5-t*85)*Mathf.Deg2Rad;
                arc.SetPosition(i,new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*size/scale);
            }
        }
        weapon.transform.localRotation = Quaternion.Euler(0,0,angle);
    }

    void OnDestroy()
    {
        if (suit) { Destroy(suit.texture); Destroy(suit); }
        if (steel) { Destroy(steel.texture); Destroy(steel); }
    }
}