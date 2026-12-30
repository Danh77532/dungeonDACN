using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Object = UnityEngine.Object;

// Pixel coordinates are relative to the floor at y=0. Each plane is rasterized
// once, then scrolled as a single point-filtered sprite.
internal sealed partial class RealmArt
{
    const int P=16, W=3456, H=752, X=224, Y=272;
    readonly Transform parent;
    readonly Material ink;
    readonly RealmLayout map;
    readonly int id, accent;
    readonly List<Object> owned = new();
    readonly System.Random dice;
    Color32[] pixels;
    readonly SpriteRenderer vortex, hint;
    readonly Transform sky, middle, curtain;
    readonly Vector3 skyStart,middleStart,curtainStart;
    readonly BakedRealm baked;
    readonly bool capture;
    readonly List<SpriteRenderer> sparks = new(), lamps = new(), wheels = new();
    readonly Transform scenery;
    readonly List<(Transform line,int x,int y,int length)> streams = new();
    Sprite bloom, shimmer;
    bool inMiddle;

    int R(int a,int b) => dice.Next(a,b);
    static Color32 C(int rgb,int v=0,int alpha=255) => new(
        (byte)Clamp((rgb>>16)+v,0,255),(byte)Clamp(((rgb>>8)&255)+v,0,255),
        (byte)Clamp((rgb&255)+v,0,255),(byte)alpha);

    T Keep<T>(T item) where T:Object
    {
        item.hideFlags = HideFlags.HideAndDontSave;
        owned.Add(item);
        return item;
    }

    public void Dispose()
    {
        for (int i=owned.Count-1;i>=0;i--)
        {
            if (!owned[i]) continue;
            if (Application.isPlaying) Object.Destroy(owned[i]);
            else Object.DestroyImmediate(owned[i]);
        }
        owned.Clear();
    }

    Sprite SpriteOf(Color32[] data,int w,int h,bool center=true)
    {
        var tex=Keep(new Texture2D(w,h,TextureFormat.RGBA32,false));
        tex.filterMode=FilterMode.Point;
        tex.wrapMode=TextureWrapMode.Clamp;
        tex.SetPixels32(data);
        tex.Apply(false,!capture);
        return Keep(Sprite.Create(tex,new Rect(0,0,w,h),center ? Vector2.one*.5f : Vector2.zero,P,0,SpriteMeshType.FullRect));
    }

    SpriteRenderer Show(string title,Sprite sprite,float x,float y,int order)
    {
        var node=Keep(new GameObject(title));
        node.transform.SetParent(parent,false);
        node.transform.position=new Vector3(x,y);
        var sr=node.AddComponent<SpriteRenderer>();
        sr.sharedMaterial=ink;
        sr.sprite=sprite;
        sr.sortingOrder=order;
        if(inMiddle) node.transform.SetParent(scenery,true);
        return sr;
    }

    SpriteRenderer Plane(string title,int order)
    {
        var sr=Show(title,SpriteOf(pixels,W,H,false),-X/P,-Y/P,order);
        System.Array.Clear(pixels,0,pixels.Length);
        return sr;
    }

    static int I(int x,int y) => (y+Y)*W+x+X;
    void Dot(int x,int y,Color32 c)
    {
        if ((uint)(x+X)<W && (uint)(y+Y)<H) pixels[I(x,y)]=c;
    }

    void Box(int x,int y,int w,int h,Color32 c)
    {
        int l=Max(-X,x),r=Min(W-X,x+w);
        if (r<=l) return;
        for (int j=Max(-Y,y);j<Min(H-Y,y+h);j++) System.Array.Fill(pixels,c,I(l,j),r-l);
    }

    void Line(int x,int y,int u,int v,Color32 c,int t=1)
    {
        int n=Max(1,Max(Abs(u-x),Abs(v-y)));
        for(int i=0;i<=n;i++) Box(x+(u-x)*i/n,y+(v-y)*i/n,t,t,c);
    }

    void Oval(int x,int y,int w,int h,Color32 c)
    {
        for (int i=-h;i<=h;i++)
        {
            int r=(int)(w*Sqrt(1-i*i/(float)(h*h)));
            Box(x-r,y+i,2*r+1,1,c);
        }
    }

    void Glow(int x,int y,int radius,int rgb,float strength)
    {
        var tint=C(rgb);
        for(int j=Max(-Y,y-radius);j<Min(H-Y,y+radius);j++)
        for(int i=Max(-X,x-radius);i<Min(W-X,x+radius);i++)
        {
            float f=1-Sqrt((i-x)*(i-x)+(j-y)*(j-y))/radius;
            if(f<=0) continue;
            f*=f*strength;
            ref var p=ref pixels[I(i,j)];
            p.r=(byte)Min(255,p.r+tint.r*f);
            p.g=(byte)Min(255,p.g+tint.g*f);
            p.b=(byte)Min(255,p.b+tint.b*f);
        }
    }

    void Ring(int x,int y,int r,int color,int thick=1,int steps=96)
    {
        int a=x+r,b=y;
        for(int i=1;i<=steps;i++)
        {
            float q=i*2*PI/steps;
            int u=x+RoundToInt(Cos(q)*r),v=y+RoundToInt(Sin(q)*r);
            Line(a,b,u,v,C(color),thick);
            a=u;b=v;
        }
    }

    void Light(int x,int y,int tint,float scale)
    {
        var sr=Show("Ánh sáng",bloom,x/(float)P,y/(float)P,-4);
        sr.transform.localScale=Vector3.one*scale;
        sr.color=C(tint);
        lamps.Add(sr);
    }

    public RealmArt(Transform root,RealmLayout layout,Material material,BakedRealm baked=null,bool capture=false)
    {
        parent=root; map=layout; ink=material; id=map.id;
        dice=new System.Random(3953+id);
        accent=new[]{0x96ffca,0x61edff,0xff922c,0xffbe70,0xff4577}[id];
        this.baked=baked;
        this.capture=capture;
        var soft=new Color32[64*64];
        for(int i=0;i<soft.Length;i++)
        {
            float d=Max(0,1-Vector2.Distance(new Vector2(i%64,i/64),Vector2.one*31.5f)/32);
            soft[i]=C(0xffffff,0,(int)(240*d*d));
        }
        bloom=SpriteOf(soft,64,64);
        if(baked)
        {
            sky=baked.sky;
            middle=baked.middle;
            curtain=baked.foreground;
            scenery=middle;
            lamps.AddRange(baked.lamps);
            wheels.AddRange(baked.wheels);
            foreach(var s in baked.streams)
            {
                if(!s.line) continue;
                Vector3 p=s.line.localPosition;
                streams.Add((s.line,RoundToInt(p.x*P),RoundToInt(p.y*P),s.length));
            }
        }
        else
        {
            pixels=new Color32[W*H];
            Sky();
            sky=Plane("Chân trời",-30).transform;
            scenery=Keep(new GameObject("Cảnh chuyển động")).transform;
            scenery.SetParent(parent,false);
            shimmer=SpriteOf(new[]{C(0xffffff),C(0xffffff),C(0xffffff),C(0xffffff)},1,4);
            inMiddle=true;
            Landmarks();
            Monuments();
            inMiddle=false;
            middle=Plane("Tầng cảnh xa",-20).transform;
            Supports();
            foreach(var (a,b,y,deck) in map.spans)
                if (!deck) { Cliff(a*P,b*P,y*P); CutPiece("Ground",a,y,b-a); }
            foreach(var (a,b,y,deck) in map.spans)
                if (deck) { Bridge(a*P,b*P,y*P); CutPiece("OneWay",a,y,b-a); }
            DressRoute();
            Portal(RealmLayout.Exit*P);
            CutPiece("Exit",RealmLayout.Exit,0);
            if(!capture) Plane("Địa hình",-6);
            Foreground();
            curtain=Plane("Tiền cảnh",20).transform;
            pixels=null;
        }
        skyStart=sky.position;
        middleStart=middle.position;
        curtainStart=curtain.position;
        if(capture) return;
        Symbols();
        vortex=Show("Cổng dịch chuyển",PortalLight(),map.portal.x,map.portal.y+2,-2);
        hint=Show("Tương tác",Key(),map.portal.x,map.portal.y+4.5f,10);
        var fleck=SpriteOf(new[]{C(0xffffff),C(0xffffff)},2,1);
        for(int i=0;i<90;i++)
        {
            var s=Show("Hạt sáng",fleck,0,0,i%4==0 ? 6 : -3);
            sparks.Add(s);
        }
        Animate(new Vector3(11,2),0,new[]{true,true,true,true},false,0);
    }

    public void Animate(Vector3 camera,float t,bool[] locked,bool open,int collected)
    {
        var offset=new Vector3(camera.x-11,camera.y-2);
        if(baked && !Application.IsPlaying(parent.gameObject))
        {
            AnimateSymbols(0,locked,collected);
            hint.enabled=vortex.enabled=false;
            return;
        }
        sky.position=skyStart+offset*.46f;
        middle.position=middleStart+offset*.16f;
        if(!baked) scenery.position=offset*.16f;
        // Keep overhead branches and chains clear of the highest treasure paths.
        curtain.position=curtainStart+new Vector3(-offset.x*.18f,offset.y*.94f);
        for(int i=0;i<streams.Count;i++)
        {
            var (line,x,y,length)=streams[i];
            if(!line) continue;
            float v=Repeat(i*73+t*(id==2 ? 39 : 76),length);
            line.localPosition=new Vector3(x/16f,(y+length-v)/16f);
        }
        AnimateSymbols(t,locked,collected);
        vortex.enabled=hint.enabled=open;
        if(open)
        {
            hint.transform.position=new Vector3(map.portal.x,map.portal.y+4.6f+.13f*Sin(t*4));
            vortex.transform.localScale=new Vector3(1+.08f*Sin(t*4),1,1);
        }
        for(int i=0;i<wheels.Count;i++)
            if(wheels[i]) wheels[i].transform.rotation=Quaternion.Euler(0,0,t*(i%2==0 ? 11 : -16));
        for(int i=0;i<lamps.Count;i++)
        {
            if(!lamps[i]) continue;
            Color c=lamps[i].color;
            c.a=.5f+.28f*PerlinNoise(i+.35f,t*5)+.09f*Sin(t*3+i);
            lamps[i].color=c;
        }
        for(int i=0;i<sparks.Count;i++)
        {
            var s=sparks[i];
            float phase=i*13.72f+t*(.65f+i%5*.24f);
            float x=Repeat(i*13.73f+t*(id==3 ? 1.6f : .27f)-camera.x*.76f,29)-14.5f+Sin(phase)*.6f;
            float y=Repeat(i*3.379f+phase*(id==3||id==1 ? -1 : 1)-camera.y*.8f,16)-8;
            s.transform.position=new Vector3(camera.x+x,camera.y+y);
            s.transform.rotation=Quaternion.Euler(0,0,id==2 ? 75 : phase*47);
            s.color=C(i%3==0 ? 0xffedaa : id==3 ? 0xff6370 : accent,0,(int)(143+100*Sin(phase)));
        }
    }
}
