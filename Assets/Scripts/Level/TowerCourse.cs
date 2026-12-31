using System.Collections.Generic;
using UnityEngine;

// Moi bac ghi toa do mep tren. Tat ca duong nhay dung trong luc va va cham cua Player.
internal sealed class TowerCourse
{
    internal const int Top = 120;
    internal const float Center = 142;
    internal readonly List<Step> steps = new();
    readonly List<Trap> traps = new();
    readonly List<Step> wisps = new();
    readonly TowerArt art;
    internal Sprite pixel => art.pixel;
    readonly Transform root, flood;

    internal enum Type { Stone, Glass, Lift, Wall, Spirit, Dash }
    internal sealed class Step
    {
        internal float x, width, origin, vanish;
        internal int y;
        internal Type kind;
        internal BoxCollider2D box;
        internal SpriteRenderer face, wisp;
        internal float revive, spiritX;
        internal void Touch()
        {
            if (kind == Type.Glass && vanish == 0) vanish = Time.time + 1.45f;
        }
    }
    sealed class Trap
    {
        internal Vector2 pos;
        internal float width;
        internal SpriteRenderer sprite;
        internal bool hot;
        internal int type;
    }

    internal TowerCourse(Transform parent)
    {
        root = parent;
        art = new TowerArt(parent);
        Wall(-10.5f);
        Wall(10.5f);
        // Phan 1: bat tuong va luot qua khoang trong.
        Add(0,0,18);
        Add(3,-4,4); Add(6,-7,4,Type.Wall); Add(12,-6,4);
        Add(15,-1,4); Add(18,4,4); Add(21,7,3);
        Add(24,3,6);
        // Phan 2: gia sach tan bien va linh thu co canh.
        Add(27,-1,4,Type.Glass); Add(30,-5,4,Type.Spirit);
        Add(36,-2,4); Add(39,3,3.8f,Type.Glass); Add(42,7,3); Add(45,2,4);
        Add(48,-2,6);
        // Phan 3: cac cot lua sang len truoc khi phun.
        Add(51,-6,3.6f,Type.Dash); Add(54,3,3.8f); Add(57,7,3,Type.Wall);
        Add(63,6,3.8f); Add(66,1,3.6f); Add(69,-4,3.5f);
        Add(72,-6,5);
        // Phan 4: may dong ho, ban truot va banh rang.
        Add(75,-2,3.5f,Type.Lift); Add(78,3,3.6f); Add(81,7,3,Type.Spirit);
        Add(87,4,3.5f); Add(90,-1,3.6f,Type.Lift); Add(93,-6,3.6f);
        Add(96,-3,6);
        // Phan 5: duong dua voi dung nham.
        Add(99,2,3.5f,Type.Glass); Add(102,7,3.5f,Type.Wall);
        Add(108,6,3.6f,Type.Dash); Add(111,-3,3.6f,Type.Spirit);
        Add(117,-6,3.6f); Add(120,0,9);
        foreach (int y in new[]{6,57,102})
            art.WallRune(y==6 ? -9.88f : 9.88f, y+3.25f);
        foreach (var s in steps)
        {
            if (s.kind != Type.Spirit) continue;
            var target = steps[steps.IndexOf(s) + 1];
            s.spiritX = Mathf.Lerp(s.x,target.x,.78f);
            s.wisp = art.Spirit(s.spiritX, s.y+2.12f);
            wisps.Add(s);
        }
        TrapAt(-1.6f,54,1,1); TrapAt(3.5f,65,1,1);
        TrapAt(2,76.9f,1.6f,2); TrapAt(-6,89.65f,1.45f,2);
        TrapAt(-1,109.3f,1.4f,2);
        TrapAt(7,9,3,0); TrapAt(-7,19,4,0); TrapAt(6,32,4,0);
        TrapAt(-6,40,4,0); TrapAt(-7,60,4,0); TrapAt(6,70,3,0);
        TrapAt(-7,82,3,0); TrapAt(7,94,4,0); TrapAt(-7,104,3,0);
        flood = art.Flood();
        ResetFrom(0);
    }

    void Wall(float x)
    {
        var go = new GameObject("Tuong bat nhay");
        go.transform.SetParent(root,false);
        go.transform.position = new Vector3(Center+x,64);
        go.layer = LayerMask.NameToLayer("Ground");
        go.AddComponent<BoxCollider2D>().size = new Vector2(1,144);
    }

    void Add(int y, float x, float width, Type kind=Type.Stone)
    {
        var face = art.Platform(x,y,width,kind);
        var go = face.gameObject;
        go.layer = LayerMask.NameToLayer("Ground");
        var box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(width,.4f);
        box.offset = Vector2.down*.2f;
        if (y > 0)
        {
            var effector = go.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 160;
            box.usedByEffector = true;
        }
        var step = new Step{x=x,origin=x,width=width,y=y,kind=kind,box=box,face=face};
        if (kind == Type.Lift)
        {
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
        }
        steps.Add(step);
    }

    void TrapAt(float x, float y, float width, int type)
    {
        traps.Add(new Trap{pos=new Vector2(x,y),width=width,type=type,
            sprite=art.Trap(x,y,width,type),hot=type!=1});
    }

    internal Step Support(float x,float feet)
    {
        foreach (var s in steps)
            if (Mathf.Abs(feet-s.y)<.115f && Mathf.Abs(s.x-x)<s.width*.5f+.13f && s.box.enabled)
                return s;
        return null;
    }

    internal void Tick(float time, float lava)
    {
        if (flood.gameObject.activeSelf != (lava > 87)) flood.gameObject.SetActive(lava > 87);
        flood.position = new Vector3(Center,lava);
        foreach (var s in steps)
        {
            if (s.kind == Type.Lift)
            {
                s.x = s.origin + 1.15f*Mathf.Sin(time*1.55f+s.y);
                s.box.attachedRigidbody.MovePosition(new Vector2(Center+s.x,s.y));
            }
            if (s.vanish <= 0) continue;
            float d = s.vanish - Time.time;
            if (d < -1.7f) { s.vanish=0; d=2; }
            s.face.color = d>1.45f ? Color.white : d<=0 ? new Color(1,1,1,.14f) :
                Color.Lerp(Color.white,new Color(1,.32f,.3f),.5f+.5f*Mathf.Sin(d*24));
            s.box.enabled = d>0;
        }
        foreach (var t in traps)
        {
            if (t.type==2) t.sprite.transform.rotation=Quaternion.Euler(0,0,time*110);
            if (t.type!=1) continue;
            float phase=Mathf.Repeat(time+t.pos.y,3.6f);
            t.hot=phase>2.55f;
            t.sprite.color = new Color(1,1,1,t.hot ? 1 : phase>1.9f ? .38f : .07f);
        }
        foreach (var s in wisps)
        {
            s.wisp.enabled = Time.time >= s.revive;
            s.wisp.transform.position = new Vector3(Center+s.spiritX,
                s.y+2.12f+.23f*Mathf.Sin(time*3+s.y));
        }
    }

    internal bool Hazard(float x,float feet)
    {
        foreach (var t in traps)
        {
            if (!t.hot || Mathf.Abs(t.pos.x-x)>t.width*.5f+.1f) continue;
            float dy=t.pos.y-feet;
            if (t.type==0 && dy>-.55f && dy<1.35f) return true;
            if (t.type==1 && dy>-3.4f && dy<3.9f) return true;
            if (t.type==2 && Mathf.Abs(dy-.7f)<t.width*.43f+.55f) return true;
        }
        return false;
    }

    internal bool Bounce(float x,float feet)
    {
        foreach (var s in wisps)
        {
            var p = s.wisp.transform.position;
            if (!s.wisp.enabled || Mathf.Abs(p.x-Center-x)>1.85f || feet<p.y-.1f || feet>p.y+2.55f) continue;
            s.wisp.enabled=false;
            s.revive=Time.time+1.35f;
            art.Burst(p.x-Center,p.y);
            return true;
        }
        return false;
    }

    internal void ResetFrom(int from)
    {
        foreach (var s in steps)
        {
            if (s.y < from) continue;
            s.revive=s.vanish=0;
            s.box.enabled=true;
            s.face.color=Color.white;
        }
        flood.gameObject.SetActive(false);
    }

    internal string Tip(int y) => y switch
    {
        0 => "A / D   Di chuyển     ·     Giữ SPACE để nhảy cao",
        3 or 6 => "Nhảy sát tường trái   ·   Nhấn SPACE lần nữa để bật lên",
        51 or 108 => $"Nhảy về phía đối diện   ·   {GameSettings.GetKeyDisplayName(GameSettings.GetKey(GameSettings.Dash))} để lướt ở đỉnh cú nhảy",
        57 or 102 => "Bám tường phải   ·   Nhấn SPACE để bật lên",
        30 or 81 or 111 => "Nhảy lên trên linh thú   ·   S + J để đánh xuống và bật cao",
        24 or 27 or 36 or 39 => "Bệ tím sẽ biến mất   ·   Nhảy tiếp khi bệ nhấp nháy",
        48 or 54 or 63 or 66 => "Cột lửa sáng lên trước khi phun   ·   Chờ hoặc lướt qua",
        72 or 75 or 78 or 87 or 90 => "Canh nhịp bệ trượt   ·   Né bánh răng đỏ",
        96 or 99 or 117 => "Dung nham dâng   ·   Leo nhanh đến đỉnh tháp!",
        _ => "Bệ vàng lưu mốc leo   ·   Hồi 30% máu khi chạm mốc mới"
    };

    internal void Burst(float x,float y) => art.Burst(x,y);
    internal void Animate(float time,float feet) => art.Animate(time,feet);
    internal void Dispose() => art.Dispose();
}
