using UnityEngine;

public sealed class NightArmor : MonoBehaviour
{
    SpriteRenderer body, weapon;
    LineRenderer guide, arc, ring;
    float breathPhase, stride, lean, areaStart = -10, areaRadius, floorY;
    bool areaWarning, slam;
    Color accent;
    Rigidbody2D rb;
    bool reaper, aiming;
    TrailRenderer edge;
    float start, end, slash = -10f, size, wind, step;
    Sprite suit, steel, passing, planted;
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
        breathPhase = transform.position.x * 1.47f;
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
        suit = Draw(mask,ink,boss ? 8.4f : captain ? 18 : 21,new Vector2(.5f,0));
        // Hai tu the buoc chan, giu nguyen than va mu giap.
        if (!boss)
        {
            var gait = (string[])mask.Clone();
            float density = captain ? 18 : 21;
            gait[28] = "......#smp#..#fgf#.#mp#";
            gait[29] = ".......#gpg#..#g#.#gpg#";
            gait[30] = "........#mmm#....#mm#";
            gait[31] = ".........#pppp#..#smpp#";
            gait[32] = "...............#######";
            passing = Draw(gait,ink,density,new Vector2(.5f,0));
            gait[28] = "......#smp#..#fgf#.#mp#";
            gait[29] = "......#gpg#...#g#.#gpg#";
            gait[30] = ".......#mmm#....#mm#";
            gait[31] = ".......#mpppp#.#pppp#";
            gait[32] = ".......#######";
            planted = Draw(gait,ink,density,new Vector2(.5f,0));
        }
        steel = Draw(boss ? scythe : bow ? crossbow : sword,ink,boss ? 8.6f : captain ? 17 : 20,
            new Vector2(6.5f/32,boss ? .3f : bow ? .5f : .15f));
        var visual = transform.Find("Visual");
        if (visual && visual.TryGetComponent(out Animator animator)) animator.enabled = false;
        if (visual && visual.TryGetComponent(out EnemyVisualAnimator motion)) motion.enabled = false;
        body = visual ? visual.GetComponent<SpriteRenderer>() : null;
        if (!body) body = Child("Giap").AddComponent<SpriteRenderer>();
        float visualScale = TryGetComponent(out EnemyStatsApplier stats) && stats.IsElite ? EnemyStatsApplier.EliteScale : 1f;
        body.transform.localScale = Vector3.one * (visualScale / Mathf.Max(.001f, Mathf.Abs(transform.lossyScale.x)));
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
            tip.transform.localPosition = new Vector3(2.65f,1.78f,0);
            Streak(tip);
            edge = tip.GetComponent<TrailRenderer>();
            edge.startWidth = .32f;
            edge.emitting = false;
        }
        guide = Line("Bao don",2);
        arc = Line("Vet chem",24);
        if (boss)
        {
            ring = Line("Vong canh bao",49);
            ring.useWorldSpace = true;
        }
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

    public void WarnArea(float duration,float radius,bool leap)
    {
        Warn(duration,radius,Vector2.right);
        guide.enabled = false;
        areaWarning = true;
        slam = leap;
        floorY = rb.position.y-.81f;
        areaRadius = radius;
    }

    public void AreaStrike(float radius,bool leap)
    {
        Swing(radius);
        slam = leap;
        areaStart = Time.time;
    }

    void DrawRing()
    {
        float t = (Time.time-areaStart)/.5f;
        ring.enabled = areaWarning || t < 1;
        if (!ring.enabled) return;
        float r = areaRadius * (areaWarning ? 1 : .45f+.55f*Mathf.Sqrt(t));
        float fade = areaWarning ? .65f+.32f*Mathf.Sin(Time.time*20) : 1-t;
        var c = slam ? new Color(1,.64f,.13f,fade) : new Color(1,.09f,.26f,fade);
        ring.startColor = ring.endColor = c;
        ring.startWidth = ring.endWidth = areaWarning ? .075f : .35f*fade;
        for (int i=0;i<=48;i++)
        {
            float a = i*Mathf.PI/24;
            float height = slam || areaWarning ? .14f : .48f;
            ring.SetPosition(i,new Vector3(rb.position.x+Mathf.Cos(a)*r,
                floorY+(slam || areaWarning ? .16f : 1.3f)+Mathf.Sin(a)*height,0));
        }
    }

    public void Cancel()
    {
        areaWarning = false;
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
        target.TakeDamage(new DamageInfo { Amount=EnemyStatsApplier.Hit(this, target, damage), Source=gameObject, Knockback=new Vector2(facing*6,4) });
    }

    void LateUpdate()
    {
        if (!body || !weapon) return;
        float scale = Mathf.Abs(transform.lossyScale.x);
        if (ring) DrawRing();
        float vx = rb.linearVelocity.x;
        float smooth = 1-Mathf.Exp(-12*Time.deltaTime);
        stride = Mathf.Lerp(stride,Mathf.Clamp01(Mathf.Abs(vx)/3),smooth);
        lean = Mathf.Lerp(lean,Mathf.Clamp(vx*Mathf.Sign(transform.lossyScale.x)/4,-1,1),smooth);
        step += Mathf.Abs(vx)*Time.deltaTime*(reaper ? 2.1f : 3.6f);
        float breath = Mathf.Sin(Time.time*3.8f+breathPhase);
        float sway = Mathf.Sin(step)*stride;
        if (!reaper) body.sprite = sway>.55f ? passing : sway<-.55f ? planted : suit;
        float bob = .018f*breath+.055f*Mathf.Abs(sway)-.045f*wind;
        body.transform.localPosition = new Vector3(.034f*sway,-.5f+bob,0);
        body.transform.localRotation = Quaternion.Euler(0,0,sway*2.8f-lean*6+wind*5);
        weapon.transform.localPosition = new Vector3((reaper ? .56f : .38f)+sway*.08f,(reaper ? .37f : .06f)+bob,0);
        if (aiming)
        {
            wind = Mathf.InverseLerp(start,end,Time.time);
            guide.startWidth = .035f + wind*.07f;
            guide.endWidth = .02f;
            guide.startColor = Color.Lerp(accent,Color.white,wind);
            guide.endColor = accent;
        }
        float t = Mathf.Clamp01((Time.time-slash)/.26f);
        float angle = -12 + wind*55 + 3*breath - sway*12;
        float turn = (Time.time-areaStart)/.5f;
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
        if (turn < 1 && !slam) angle = -12-360*Mathf.SmoothStep(0,1,turn);
        weapon.transform.localRotation = Quaternion.Euler(0,0,angle);
    }

    void OnDestroy()
    {
        if (suit) { Destroy(suit.texture); Destroy(suit); }
        if (passing) { Destroy(passing.texture); Destroy(passing); }
        if (planted) { Destroy(planted.texture); Destroy(planted); }
        if (steel) { Destroy(steel.texture); Destroy(steel); }
    }
}