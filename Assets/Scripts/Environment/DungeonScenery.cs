using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// Ve nen theo toa do the gioi. Khong thay doi o va cham cua Tilemap.
[ExecuteAlways, DisallowMultipleComponent]
public sealed class DungeonScenery : MonoBehaviour
{
    public Tilemap ground, wood;
    const int W = 2688, H = 800, P = 16;
    readonly List<Object> generated = new();
    readonly List<Transform> motes = new();
    readonly List<SpriteRenderer> lights = new();
    Color32[] pixels;
    System.Random rng;
    Material ink;
    Sprite glow;
    bool dirty;
    SpriteRenderer portal, vortex;
    Transform near;
    Camera view;

    void OnEnable()
    {
        dirty=true;
#if UNITY_EDITOR
        Tilemap.tilemapTileChanged+=OnPaint;
#endif
    }

#if UNITY_EDITOR
    void OnPaint(Tilemap target,Tilemap.SyncTile[] changes)
    {
        if(!Application.isPlaying && (target==ground || target==wood)) dirty=true;
    }
    internal void Redraw()=>dirty=true;
#endif
    void OnDisable()
    {
#if UNITY_EDITOR
        Tilemap.tilemapTileChanged-=OnPaint;
#endif
        Release();
    }

    void Release()
    {
        if (portal) portal.forceRenderingOff = false;
        for (int i = generated.Count - 1; i >= 0; --i)
        {
            var obj = generated[i];
            if (!obj) continue;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }
        generated.Clear();
        lights.Clear();
        motes.Clear();
    }

    T Keep<T>(T obj) where T : Object
    {
        obj.hideFlags = HideFlags.HideAndDontSave;
        generated.Add(obj);
        return obj;
    }

    Sprite Make(Color32[] data, int w, int h, Vector2 pivot)
    {
        var tex = Keep(new Texture2D(w,h,TextureFormat.RGBA32,false));
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.SetPixels32(data);
        tex.Apply(false,true);
        return Keep(Sprite.Create(tex,new Rect(0,0,w,h),pivot,P,0,SpriteMeshType.FullRect));
    }

    SpriteRenderer Layer(string label, Sprite sprite, float x, float y, int order)
    {
        var go = Keep(new GameObject(label));
        go.transform.SetParent(transform,false);
        go.transform.position = new Vector3(x,y,0);
        var sr = go.AddComponent<SpriteRenderer>();
        if (ink) sr.sharedMaterial = ink;
        sr.sprite = sprite;
        sr.sortingOrder = order;
        return sr;
    }

    void Update()
    {
        if (dirty && ground && wood)
        {
            dirty = false;
            Release();
            Build();
        }
        if (!Application.isPlaying) return;
        float t = Time.time;
        if (vortex && portal)
        {
            vortex.enabled = portal.gameObject.activeInHierarchy;
            vortex.transform.localScale = new Vector3(0.95f + Mathf.Sin(t*4)*0.055f,1f,1f);
            vortex.color = Color.Lerp(new Color(0.74f,0.85f,1f),Color.white,0.5f+0.5f*Mathf.Sin(t*3));
        }
        for (int i=0;i<lights.Count;i++)
        {
            var lamp = lights[i];
            if (!lamp) continue;
            Color c = lamp.color;
            c.a = 0.64f + 0.31f * Mathf.PerlinNoise(i+0.37f,t*4);
            lamp.color = c;
        }
        for (int i=0;i<motes.Count;i++)
        {
            var m = motes[i];
            if (!m) continue;
            float x = i*37.73f % 160f;
            m.position = new Vector3(x + Mathf.Sin(t*0.52f+i)*0.46f,
                Mathf.Repeat(i*7.8f + t*(0.26f+i%5*0.08f), 13f)-1,0);
            m.localScale = Vector3.one * (0.8f + 0.6f*Mathf.Sin(i+t*1.6f));
        }
    }

    void LateUpdate()
    {
        if (!near || !Application.isPlaying) return;
        if (!view) view=Camera.main;
        if (!view) return;
        Vector3 p=view.transform.position;
        near.position=new Vector3((80-p.x)*0.18f,(4-p.y)*0.12f,0);
    }

    int R(int a,int b) => rng.Next(a,b);
    static Color32 C(int n,int d=0) => new Color32(
        (byte)Mathf.Clamp((n>>16)+d,0,255),(byte)Mathf.Clamp(((n>>8)&255)+d,0,255),
        (byte)Mathf.Clamp((n&255)+d,0,255),255);
    static int I(int x,int y) => (y+304)*W+x+64;
    void Dot(int x,int y,Color32 c)
    {
        if ((uint)(x+64)<W && (uint)(y+304)<H) pixels[I(x,y)]=c;
    }
    void Box(int x,int y,int w,int h,Color32 c)
    {
        for(int j=y;j<y+h;j++)
            for(int i=x;i<x+w;i++) Dot(i,j,c);
    }
    void Line(int x,int y,int a,int b,Color32 c,int thick=1)
    {
        int n=Mathf.Max(1,Mathf.Max(Mathf.Abs(a-x),Mathf.Abs(b-y)));
        for(int i=0;i<=n;i++) Box(x+(a-x)*i/n,y+(b-y)*i/n,thick,thick,c);
    }
    void Halo(int x,int y,int radius,int tint,float power)
    {
        Color32 c=C(tint);
        for(int j=-radius;j<=radius;j++)
        for(int i=-radius;i<=radius;i++)
        {
            if ((uint)(x+i+64)>=W || (uint)(y+j+304)>=H) continue;
            float f=1-Mathf.Sqrt(i*i+j*j)/radius;
            if(f<=0) continue;
            int k=I(x+i,y+j);
            var old=pixels[k];
            f=f*f*power;
            pixels[k]=new Color32((byte)Mathf.Min(255,old.r+c.r*f),(byte)Mathf.Min(255,old.g+c.g*f),
                (byte)Mathf.Min(255,old.b+c.b*f),255);
        }
    }

    // Da cat canh, mach vua toi va vet nut nho.
    void Block(int x,int y,int w,int h,int tone,int bevel=14)
    {
        int d=R(-7,7);
        Box(x,y,w,h,C(tone,d-21));
        Box(x+1,y+1,w-2,h-2,C(tone,d));
        Box(x+2,y+h-2,w-4,1,C(tone,d+bevel));
        Box(x+1,y+2,1,h-4,C(tone,d+bevel/2));
        Box(x+2,y+1,w-3,1,C(tone,d-10));
        for(int i=0;i<w*h/22;i++)
            Box(x+R(1,w-2),y+R(1,h-1),R(1,4),1,C(tone,d+R(-9,8)));
        if (R(0,5)==0)
        {
            int u=x+w/2;
            for(int i=0;i<h/2;i++) Dot(u+=R(-1,2),y+h-2-i,C(tone,d-16));
        }
    }
    void Wall(int l,int r,int low,int top,int tone)
    {
        for(int y=low;y<top;y+=10)
            for(int x=l-(y/10%2)*10;x<r;x+=20) Block(x,y,20,10,tone,7);
    }
    void Pillar(int x,int bottom,int top,int width,int tone)
    {
        for(int i=0;i<width;i++)
        {
            float u=(float)i/width;
            int d=(int)(Mathf.Sin(u*3.14f)*22)-16+(i%6==1?6:0);
            Box(x-width/2+i,bottom,1,top-bottom,C(tone,d));
        }
        for(int y=bottom;y<top;y+=26) Box(x-width/2,y,width,1,C(tone,-12));
        foreach(int y in new[]{bottom,top-10})
        {
            Block(x-width/2-3,y,width+6,9,tone);
            Block(x-width/2-5,y+7,width+10,5,tone,23);
        }
    }
    void Arch(int x,int bottom,int spring,int radius,int tone,bool pointed=false,int rim=9)
    {
        int prev=0;
        for(int i=-radius;i<=radius;i++)
        {
            float u=Mathf.Abs((float)i/radius);
            int dy=(int)(radius*(pointed ? 1.56f*Mathf.Sqrt(1-u*0.82f-u*u*0.18f) : Mathf.Sqrt(1-u*u)));
            int y=spring+dy;
            int depth=rim+Mathf.Min(10,Mathf.Abs(dy-prev));
            Box(x+i,y,1,depth,C(tone,-15));
            Box(x+i,y+2,1,depth-4,C(tone,(i/rim%2)*4));
            Dot(x+i,y+1,C(tone,24));
            if(i%rim==0) Line(x+i,y,x+i+i*rim/radius,y+rim,C(tone,-12));
            prev=dy;
        }
        foreach(int side in new[]{-1,1}) Pillar(x+side*radius,bottom,spring+4,rim+3,tone);
        Block(x-4,spring+(int)(radius*(pointed?1.56f:1))-2,10,rim+5,tone,24);
    }
    void Chain(int x,int y,int end)
    {
        for(int a=y;a<end;a+=7)
        {
            Box(x-2,a,5,9,C(0x10131d));
            Box(x-1,a+2,3,5,C(0x36404c));
            Box(x,a+3,1,3,C(0x090c14));
            Box(x-1,a+6,1,4,C(0x888078));
        }
    }
    void Fire(int x,int y,bool red=false)
    {
        Halo(x,y,66,red?0xff2024:0xff771e,0.58f);
        Halo(x,y,19,0xffad39,0.84f);
        Box(x-2,y-17,5,16,C(0x251619));
        Box(x-1,y-16,1,16,C(0xb87437));
        for(int j=0;j<6;j++) Box(x-2-j/2,y-6+j,5+j,1,C(j==5?0xe9a64b:0x4b2d23));
        for(int j=0;j<14;j++)
        {
            int w=(14-j)/3;
            int dx=x+(int)(Mathf.Sin(j*.63f)*1.4f);
            Box(dx-w,y+j,w*2+1,1,C(j<10?0xff9820:0xf96019));
            if(j<9) Box(dx-w/2,y+j,w+1,1,C(0xfff3aa));
        }
        for(int i=0;i<11;i++) Dot(x+R(-6,7),y+R(13,32),C(0xffc674));
        if (!Application.isPlaying) return;
        var sr=Layer("Anh lua",glow,x/16f,y/16f,-1);
        sr.color=new Color(1f,0.54f,0.12f,0.7f);
        lights.Add(sr);
    }

    void Crystal(int x,int y,int h,int lean)
    {
        for(int j=0;j<h;j++)
        {
            int a=x+lean*j/h;
            int half=Mathf.Min(h/6,(h-j)*2/3);
            Box(a-half,y+j,half*2+1,1,C(0x146591));
            Box(a-half+1,y+j,half,1,C(0x2dc8ec));
            Box(a,y+j,half/2,1,C(0x189dcd));
            if(j>h*3/4) Box(a-half,y+j,half+1,1,C(0x9cffff));
            Dot(a-half,y+j,C(0xe7ffff));
            Dot(a,y+j,C(0x86fbff));
        }
    }
    void Cluster(int x,int y)
    {
        Halo(x,y+20,94,0x0ecafa,0.52f);
        Crystal(x-5,y,33,-18);
        Crystal(x+3,y,46,8);
        Crystal(x+10,y,24,14);
        Crystal(x-2,y,19,-4);
        for(int i=0;i<10;i++) Block(x+R(-24,20),y-2,R(5,12),R(4,8),0x27617a);
    }

    void Ruins()
    {
        Halo(285,142,295,0x689b9f,0.82f);
        for(int i=0;i<23;i++)
        {
            int x=R(0,620),h=R(60,218);
            Box(x,0,36,h,C(0x293f4a));
            for(int k=0;k<4;k++) Box(x+k*10,h,6,R(2,10),C(0x293f4a));
            for(int k=20;k<h-15;k+=26) Box(x+12,k,7,14,C(0x192936));
        }
        for(int i=0;i<6;i++) Arch(55+i*111,0,74,54,0x324653);
        Wall(-60,610,-210,15,0x232332);
        for(int i=0;i<7;i++) Arch(65+i*88,-160,-92,39,0x393441);
        for(int x=76;x<600;x+=128) Arch(x,0,110,64,0x39414b,false,15);
        Wall(-40,111,0,110,0x41434a);
        Wall(468,600,0,198,0x363741);
        for(int i=0;i<4;i++) Wall(102+i*15,118+i*15,0,80-i*19,0x3c4146);
        foreach(int x in new[]{50,280,509})
        {
            Box(x-20,0,41,50,C(0x111725));
            for(int i=-20;i<=20;i++) Box(x+i,48,1,(int)Mathf.Sqrt(400-i*i)+1,C(0x111725));
            Arch(x,0,48,21,0x555159);
            Fire(x-28,38);
            Fire(x+29,38);
        }
        foreach(int x in new[]{88,213,365,454,563}) Chain(x,R(90,144),252);
        foreach(int x in new[]{147,291,472}) Fire(x,-106);
        for(int x=153;x<565;x+=75)
        {
            Box(x,-160,29,49,C(0x10101c));
            for(int k=1;k<29;k+=5) Box(x+k,-160,2,48,C(0x504450));
            Arch(x+14,-160,-119,15,0x393341);
        }
        foreach(int x in new[]{191,218,352,379})
        {
            int high=x<300?48:96;
            Line(x,0,x,high-6,C(0x382328),5);
            Line(x+1,0,x+1,high-6,C(0x855536));
        }
        for(int j=4;j<40;j+=6) Box(190,j,33,2,C(0x996540));
        for(int j=52;j<87;j+=6) Box(351,j,32,2,C(0xae7542));
        Halo(96,20,52,0x22e5ff,0.5f);
    }

    void Abyss()
    {
        Box(608,-300,640,780,C(0x0b2135));
        Halo(918,80,360,0x4788a2,0.9f);
        for(int i=0;i<6;i++) Arch(656+i*107,-230,1,51,0x265064,false,6);
        for(int i=0;i<4;i++) Arch(691+i*160,-244,87,79,0x213e52,false,11);
        foreach(int x in new[]{724,857,1011,1159})
        {
            for(int i=0;i<38;i++)
            {
                int h=R(8,52);
                int a=R(0,19);
                Box(x+i,-238,1,h+238,C(0x356577,a));
                for(int k=0;k<5;k++) Box(x+i,R(-226,h-46),1,R(6,42),C(0x54879a,a));
            }
            Halo(x,-178,84,0x54aaca,0.47f);
        }
        for(int i=0;i<87;i++)
        {
            int x=R(608,1248),h=R(36,150);
            for(int y=0;y<h;y++)
            {
                int w=y/5;
                Box(x-w,207-h+y,w*2+1,1,C(0x101e32));
                Box(x-w,207-h+y,w,1,C(0x1c394e));
            }
        }
        Box(604,207,650,288,C(0x101e32));
        for(int j=0;j<21;j++)
        {
            int x=R(617,1240),h=R(12,70);
            for(int y=0;y<h;y++) Box(x-y/4,-170-y,y/2+2,1,C(0x112339));
        }
        foreach(int x in new[]{784,1072}) Chain(x,80,230);
        foreach(int x in new[]{648,923,1204}) Cluster(x,0);
        foreach(int x in new[]{692,974,1154}) Cluster(x,-199);
        Halo(912,-214,190,0x2885b4,0.6f);
    }

    void Tower()
    {
        Wall(1250,1792,-140,401,0x39303a);
        for(int level=0;level<4;level++)
        {
            int y=level*96;
            for(int x=1300;x<1760;x+=111)
            {
                Box(x-23,y,46,55,C(0x191723));
                for(int i=-22;i<=22;i++)
                    Box(x+i,y+54,1,(int)Mathf.Sqrt(484-i*i),C(0x191723));
                for(int i=-18;i<=18;i+=6) Box(x+i,y,2,53,C(0x473542));
                Arch(x,y,y+54,24,0x574647);
                Fire(x-33,y+38);
            }
            for(int x=1256;x<1770;x+=120)
            {
                Line(x,y+56,x+35,y+88,C(0x241921),6);
                Line(x,y+62,x+33,y+92,C(0x895238),2);
                Block(x,y+88,120,8,0x573426);
            }
        }
        for(int x=1256;x<1792;x+=132) Pillar(x,0,324,18,0x4b4044);
        foreach(int x in new[]{1338,1516,1669})
        {
            Chain(x,157,220);
            Fire(x,151);
            Box(x-7,142,15,3,C(0x4b3027));
            Box(x-7,165,15,4,C(0x93613a));
            foreach(int side in new[]{-7,6}) Box(x+side,142,2,23,C(0x342332));
        }
        Halo(1568,272,82,0xffbe35,0.72f);
        Halo(1584,20,63,0x1beaff,0.58f);
    }

    void Cathedral()
    {
        Box(1792,-260,822,751,C(0x191324));
        for(int x=1888;x<2560;x+=192)
        {
            Halo(x,120,139,0x663053,0.7f);
            Arch(x,0,104,89,0x3c283e,true,14);
            Arch(x,0,99,73,0x553041,true,6);
            for(int a=-40;a<=40;a++)
            {
                int top=156-(int)(Mathf.Abs(a)*1.25f);
                for(int y=30;y<top;y++)
                {
                    int band=(a+40)/14;
                    int hue=(band+y/21)%3;
                    int color=hue==0?0x753454:hue==1?0x425179:0x693459;
                    bool lead=(a+42)%14==0 || (a+y+420)%28==0 || (a-y+420)%28==0;
                    Dot(x+a,y,lead?C(0x211a32):C(color,y/8));
                }
            }
            Arch(x,19,103,41,0x39243a,true,7);
            for(int a=-27;a<=27;a+=27) Pillar(x+a,22,113,4,0x382139);
            for(int j=0;j<12;j++)
            {
                float a=j*Mathf.PI/6;
                Line(x,146,x+(int)(Mathf.Cos(a)*22),146+(int)(Mathf.Sin(a)*22),C(0xb77167),2);
            }
            for(int j=0;j<220;j++)
            {
                float a=j*Mathf.PI/110;
                Box(x+(int)(Mathf.Cos(a)*22),146+(int)(Mathf.Sin(a)*22),3,3,C(0xe09577));
            }
            Halo(x,145,82,0xe04b69,0.4f);
            foreach(int side in new[]{-1,1})
            {
                int p=x+side*70;
                Pillar(p,0,110,20,0x382737);
                Fire(p,42,true);
                Box(p+side*9,42,1,60,C(0xae5261));
            }
            Chain(x,92,250);
            Line(x,117,x-29,86,C(0xb8865b));
            Line(x,117,x+29,86,C(0xb8865b));
            Block(x-32,83,65,6,0x916039);
            for(int a=-27;a<=27;a+=9)
            {
                Box(x+a,89,3,10,C(0xe0ba8c));
                Box(x+a,99,2,5,C(0xffdf8d));
                Halo(x+a,100,16,0xff751e,0.32f);
            }
        }
        Halo(2208,24,170,0xa61832,0.65f);
        Halo(2480,26,90,0x4526ff,0.68f);
    }

    void Platforms()
    {
        for(int x=-2;x<162;x++)
        for(int y=-17;y<28;y++)
        {
            var cell=new Vector3Int(x,y,0);
            int a=x*P,b=y*P;
            if (ground.HasTile(cell))
            {
                bool top=!ground.HasTile(cell+Vector3Int.up);
                int tone=x<38?0x45424a:x<78?0x28485d:x<112?0x544546:0x443347;
                Block(a,b,16,9,tone);
                Block(a,b+8,16,8,tone);
                if(!top) continue;
                int cap=x<38?0x93846c:x<78?0x689aa9:x<112?0x987553:0x936274;
                Block(a,b+8,16,8,cap,36);
                Box(a+1,b+15,14,1,C(cap,46));
                if(x<36 && y==-1)
                    for(int i=0;i<4;i++) Box(a+R(0,15),b+16,1,R(1,5),C(0x81814c));
                if(!ground.HasTile(cell+Vector3Int.down))
                    for(int i=0;i<4;i++) Box(a+R(1,13),b-2,2,5,C(tone,-9));
            }
            else if(wood.HasTile(cell))
            {
                Block(a,b+10,16,6,0x995738,35);
                Box(a,b+9,16,1,C(0x241927));
                Box(a+1,b+15,14,1,C(0xe5ad6e));
                Box(a+3,b+12,2,2,C(0x332332));
                if(!wood.HasTile(cell+Vector3Int.left))
                    Line(a,b+2,a+10,b+9,C(0x815233),3);
                if(!wood.HasTile(cell+Vector3Int.right))
                    Line(a+14,b+2,a+5,b+9,C(0x815233),3);
            }
        }
    }

    void Details()
    {
        // Xich tien canh nam cao hon mat san de khong che nhan vat.
        var data=new Color32[12*256];
        for(int y=0;y<256;y++)
        {
            int v=y%16;
            int w=v<3 || v>12 ? 2 : 4;
            for(int x=-w;x<=w;x++)
            {
                if (v>=4 && v<=11 && Mathf.Abs(x)<=1) continue;
                data[y*12+6+x]=C(x==-w ? 0x423948 : 0x110e1c);
            }
        }
        var chain=Make(data,12,256,new Vector2(.5f,0));
        near=Keep(new GameObject("Xich tien canh")).transform;
        near.SetParent(transform,false);
        foreach(int x in new[]{-7,5,24,25,42,63,82,106,121,143,159,166})
        {
            var sr=Layer("Xich",chain,x,4+Mathf.Abs(x)%4,8);
            sr.transform.SetParent(near,true);
            sr.color=new Color(1,1,1,0.74f);
        }

        // Giu nguyen collider va chi hien cong khi LevelPortal mo.
        var exit=GetComponentInChildren<LevelPortal>(true);
        if (!exit || !exit.TryGetComponent<SpriteRenderer>(out portal)) return;
        var ring=new Color32[64*80];
        for(int y=0;y<80;y++)
        for(int x=0;x<64;x++)
        {
            float u=(x-31.5f)/15f, v=(y-39.5f)/29f;
            float r=Mathf.Sqrt(u*u+v*v);
            float swirl=Mathf.Sin(Mathf.Atan2(v,u)*4+r*20);
            float d=Mathf.Abs(r-0.9f+0.045f*swirl);
            if(r>1.5f) continue;
            var c=C(d<0.035f?0xd1ffff:d<0.09f?0x64bcff:d<0.16f?0x7763ff:0x321775,(int)(18*swirl));
            c.a=(byte)(255*Mathf.Clamp01((1.5f-r)*2.4f));
            ring[y*64+x]=c;
        }
        Vector3 p=exit.transform.position;
        vortex=Layer("Cong xoay",Make(ring,64,80,Vector2.one*0.5f),p.x,p.y+.35f,-1);
        vortex.enabled=exit.gameObject.activeInHierarchy;
        portal.forceRenderingOff=true;
    }

    // Keo dai kien truc cua tung khu cu tren toan chieu ngang tang.
    void Hall(int floor,Transform architecture=null)
    {
        int tone=new[]{0x3a3845,0x23425b,0x38333b,0x54403c,0x412636}[floor];
        int light=new[]{0x679da9,0x27bdff,0x50bd9c,0xffae51,0xd94065}[floor];
        Wall(-64,2624,-264,450,tone);
        for(int n=0;n<(architecture ? architecture.childCount : 14);n++)
        {
            int x=96+n*192;
            int baseY=(n<11?DungeonRun.Elevation(floor,n*12):0)*16;
            if(architecture)
            {
                var arch=architecture.GetChild(n);
                if(!arch.gameObject.activeSelf) continue;
                x=Mathf.RoundToInt(arch.position.x*P);
                baseY=Mathf.RoundToInt(arch.position.y*P);
            }
            int spring=baseY+(floor==2?54:105);
            int radius=floor==2?60:89;
            Box(x-radius,baseY,radius*2,spring-baseY,C(0x101323));
            Halo(x,spring,135,light,.42f);
            Arch(x,baseY-128,spring,radius,tone,floor==4,14);
            Chain(x+58,spring+R(10,50),400);
            if(floor==0)
            {
                for(int j=-50;j<50;j+=22)
                {
                    int h=R(32,91);
                    Box(x+j,baseY,20,h,C(0x1b2b3b));
                    for(int k=16;k<h;k+=24) Box(x+j+6,baseY+k,5,10,C(0x476467));
                }
            }
            if(floor==1)
            {
                for(int j=0;j<16;j++) Box(x+j,baseY-100,1,R(150,240),C(0x305373,j*2));
                Cluster(x-44,baseY); Cluster(x+35,baseY+102);
            }
            if(floor==2)
            {
                for(int j=-42;j<50;j+=28)
                {
                    Box(x+j,baseY,19,41,C(0x201e2b));
                    Arch(x+j+10,baseY,baseY+36,12,0x514454,false,5);
                    for(int k=2;k<19;k+=5) Box(x+j+k,baseY,2,37,C(0x625561));
                }
                Halo(x,baseY+22,65,light,.65f);
            }
            if(floor==3)
            {
                Arch(x,baseY+96,baseY+176,72,0x755444);
                for(int j=-1;j<=1;j++) Box(x+j*38-4,baseY+34,9,41,C(0xb57d49));
                Block(x-94,baseY+92,188,6,0x745245);
            }
            if(floor==4)
            {
                for(int j=-3;j<=3;j++)
                {
                    int h=146-Mathf.Abs(j)*21;
                    for(int v=0;v<h;v+=15) Block(x+j*12,baseY+19+v,11,14,(v/15+j)%2==0?0x843353:0x4d4074);
                }
                Arch(x+5,baseY,baseY+97,46,0x68374e,true,7);
            }
            Fire(x-78,baseY+43,floor==4);
            if(n%2==0) Fire(x+76,baseY+43,floor==4);
        }
    }

    void Build()
    {
        rng=new System.Random(77532);
        var shader=Shader.Find("Sprites/Default");
        if (shader) ink=Keep(new Material(shader));
        var soft=new Color32[1024];
        for(int i=0;i<soft.Length;i++)
        {
            float f=Mathf.Max(0,1-Vector2.Distance(new Vector2(i%32,i/32),new Vector2(15.5f,15.5f))/16);
            soft[i]=new Color32(255,255,255,(byte)(180*f*f));
        }
        glow=Make(soft,32,32,Vector2.one*0.5f);
        pixels=new Color32[W*H];
        System.Array.Fill(pixels,C(0x111625));
        var baked=ground.GetComponentInParent<BakedFloor>();
        if(baked) Hall(baked.index,baked.architecture);
        else if(Application.isPlaying && DungeonRun.Current) Hall(DungeonRun.Floor);
        else { Ruins(); Abyss(); Tower(); Cathedral(); }
        Platforms();
        for(int i=0;i<pixels.Length;i++)
        {
            var c=pixels[i];
            int d=R(-3,4);
            pixels[i]=C(c.r<<16 | c.g<<8 | c.b,d);
        }
        Layer("Kien truc",Make(pixels,W,H,Vector2.zero),-4,-19,-3);
        pixels=null;
        Details();
        var dust=Make(new[]{C(0xffffff)},1,1,Vector2.one*0.5f);
        for(int i=0;i<136;i++)
        {
            float x=i*37.73f%160;
            var sr=Layer("Bui sang",dust,x,(i*7.8f%13)-1,-1);
            sr.color=C(x>=38 && x<78?0x8be6fa:x>112?0xf86945:0xffc472);
            motes.Add(sr.transform);
        }
    }
}
