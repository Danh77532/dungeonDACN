using System.Collections.Generic;
using UnityEngine;

// Ve tung dai nen mot lan theo luoi diem anh. Dung chung sprite cho cac be cung loai.
internal sealed class TowerArt
{
    const int P=16;
    readonly Transform root;
    readonly List<Object> owned=new();
    readonly Dictionary<int,Sprite> ledges=new();
    readonly List<Transform> sparks=new();
    readonly List<Transform> lamps=new();
    readonly List<SpriteRenderer> ripples=new();
    readonly System.Random rand=new(635);
    Color32[] pixels;
    int w,h;
    internal readonly Sprite pixel;
    readonly Sprite halo;
    readonly Transform[] particles=new Transform[15];
    float burstAt=-10;
    Vector2 origin;
    static readonly int[] Sky={0x197887,0x7554a0,0xd04924,0x346681,0x6a5ca8,0xce865d};
    static readonly int[] Light={0x76eddf,0xe7a8fc,0xff973b,0x50dfef,0xf4c2ff,0xffedab};
    static Color32 C(int rgb,int a=255)=>new((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,(byte)a);
    int R(int n)=>rand.Next(n);
    void Begin(int x,int y) { w=x;h=y;pixels=new Color32[x*y]; }
    void Dot(int x,int y,Color32 c) { if((uint)x<w && (uint)y<h) pixels[y*w+x]=c; }
    void Box(int x,int y,int width,int height,int col)
    {
        for(int j=y;j<y+height;j++) for(int i=x;i<x+width;i++) Dot(i,j,C(col));
    }
    void Line(int x,int y,int xx,int yy,int col)
    {
        int steps=Mathf.Max(1,Mathf.Abs(xx-x),Mathf.Abs(yy-y));
        for(int i=0;i<=steps;i++) Dot(x+(xx-x)*i/steps,y+(yy-y)*i/steps,C(col));
    }
    void Ring(int x,int y,int size,int color,int thickness=1)
    {
        for(int j=-size;j<=size;j++)for(int i=-size;i<=size;i++)
        {
            int d=i*i+j*j;
            if(d<=size*size && d>=(size-thickness)*(size-thickness))Dot(x+i,y+j,C(color));
        }
    }
    Sprite End(float pivot=.5f)
    {
        var tex=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        tex.SetPixels32(pixels);
        tex.Apply(false,true);
        var sprite=Sprite.Create(tex,new Rect(0,0,w,h),new Vector2(.5f,pivot),P,0,SpriteMeshType.FullRect);
        owned.Add(tex);owned.Add(sprite);
        pixels=null;
        return sprite;
    }
    SpriteRenderer Place(string name,Sprite sprite,float x,float y,int order)
    {
        var obj=new GameObject(name);
        obj.transform.SetParent(root,false);
        obj.transform.position=new Vector3(TowerCourse.Center+x,y);
        var sr=obj.AddComponent<SpriteRenderer>();
        sr.sprite=sprite;
        sr.sortingOrder=order;
        return sr;
    }

    internal TowerArt(Transform root)
    {
        this.root=root;
        Begin(1,1);Box(0,0,1,1,0xffffff);pixel=End();
        Begin(64,64);
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)
        {
            float d=1-Mathf.Clamp01(Mathf.Sqrt((x-32)*(x-32)+(y-32)*(y-32))/32);
            Dot(x,y,C(0xffffff,(int)(255*d*d)));
        }
        halo=End();
        for(int i=0;i<6;i++) Backdrop(i);
        for(int i=0;i<84;i++)
        {
            var sr=Place("Dom lua",pixel,0,0,6);
            sr.color=C(i%3==0 ? 0x83fff9 : 0xffd588,185);
            sparks.Add(sr.transform);
        }
        for(int i=0;i<particles.Length;i++)
        {
            var sr=Place("Buoc nhay",pixel,0,0,13);
            sr.color=C(i%2==0 ? 0xffeda4 : 0x64fff0);
            particles[i]=sr.transform;
        }
    }

    void Backdrop(int z)
    {
        Begin(608,384);
        int mid=w/2, baseY=24*z-6;
        var sky=C(Sky[z]);
        for(int y=0;y<h;y++)
        {
            for(int x=0;x<w;x++)
            {
                int dx=Mathf.Abs(x-mid);
                float l=Mathf.Clamp01(1f-dx*.0057f)*(.5f+.26f*Mathf.Sin(.016f*y)+R(5)*.009f);
                if(z==5) l+=.18f;
                Dot(x,y,Color32.Lerp(C(0x0f1024),sky,l));
            }
        }
        for(int i=0;i<250;i++)
        {
            int x=mid+R(312)-156,y=R(384);
            Dot(x,y,C(i%4==0 ? 0xe3bd8d : 0x8888ab));
            if(i%20==0){Box(x-1,y,3,1,0xaaa8b8);Box(x,y-2,1,5,0xaaa8b8);}
        }
        int moon=z==5?166:265;
        if(z!=3)
        {
            int radius=z==5?53:31;
            Ring(mid,moon,radius+7,0xb89871);
            Ring(mid,moon,radius,Celestial(z),radius);
            if(z!=5)Ring(mid+8,moon+4,radius-4,Sky[z],radius-4);
        }
        for(int i=-147;i<150;i+=15)
        {
            int top=R(77)+45+(Mathf.Abs(i)/3);
            int col=R(2)==0 ? 0x191c33 : 0x24273e;
            Box(mid+i,0,16,top,col);
            for(int k=0;k<9;k++)Box(mid+i+k,top,17-k*2,4*(9-k),col);
            for(int k=0;k<top-6;k+=10) if(R(3)==0) Box(mid+i+5,k,2,5,0xbc845d);
        }
        for(int i=-1;i<=1;i++)
        {
            int c=mid+i*99;
            for(int k=0;k<12;k++)
            {
                Box(c-51,0,1,384,0x0e1124);
                for(int ix=-49;ix<=49;ix++)
                {
                    int rise=(int)(Mathf.Sqrt(10000-(Mathf.Abs(ix)+48)*(Mathf.Abs(ix)+48))*1.34f);
                    int y=258+rise+k;
                    int col=k==0 ? 0x876553 : k==9 ? 0x4d4558 : 0x17172c;
                    Dot(c+ix,y,C(col));
                    if(i!=0 || z!=5) Dot(c+ix,y-184,C(col));
                }
            }
            foreach(int side in new[]{-1,1})
            {
                int x=c+side*49-7;
                Box(x,0,15,384,0x121329);
                Box(x+1,0,2,384,0x48405c);
                Box(x+5,0,4,384,0x262640);
                Box(x+13,0,1,384,0x594761);
                for(int j=67;j<384;j+=184)
                {
                    Box(x-4,j,23,9,0x17152b); Box(x-4,j+8,23,1,0x9b7554);
                    Box(x-2,j-4,19,3,0x42364b);
                    Line(x+1,j+4,x+7,j-8,0x896346);
                    Line(x+7,j-8,x+14,j+4,0x896346);
                }
            }
        }
        if(z==3) Clock(mid,242);
        foreach(int side in new[]{-1,1})
        {
            int x=mid+side*104;
            if(z==1)
            {
                for(int y=0;y<384;y+=22)
                {
                    Box(x-40,y,80,21,0x201527);
                    for(int i=-39;i<37;i+=5)
                    {
                        int n=11+R(9);
                        Box(x+i,y,4,n,new[]{0x674342,0x41455a,0x61455e,0x453049}[R(4)]);
                        Box(x+i,y+n-4,4,1,0xa07254);
                    }
                    Box(x-40,y,80,2,0x88553f);
                }
            }
            if(z==2)
                for(int i=-12;i<13;i++)
                {
                    Box(x+i,0,1,384,R(3)==1?0xba4327:0x983525);
                    Box(x+i,R(340),1,12+R(31),0xf77731);
                }
            for(int y=0;y<384;y+=9)
            {
                int chain=mid+side*75;
                Box(chain-1,y,3,4,0x161425);
                Box(chain-2,y+4,5,6,0x100f20);
                Box(chain-1,y+5,1,4,0x675068);
            }
            for(int j=0;j<2;j++)
            {
                int y=62+j*192;
                x=mid+side*137;
                Box(x-4,y,9,20,0x342030);
                Box(x-2,y+4,5,14,0xff9846);
                Box(x-1,y+5,3,10,0xffef9a);
                Box(x-6,y+18,13,2,0xb5814b);
                Box(x-5,y+1,11,2,0xbd8843);
                Glow(side*137f/P,baseY+(y+10f)/P,0xff8931,1.35f,-22);
            }
            for(int j=0;j<384;j+=12)
            {
                int inset=R(6);
                int left=side<0?0:mid+160;
                int width=mid-160;
                Box(left,j,width,12,0x090a18);
                for(int i=0;i<width;i+=28)
                {
                    int bx=left+(side<0?width-28-i:i);
                    Box(bx+1,j+1,26,10,0x18182c+R(4)*0x030304);
                    Box(bx+1,j+10,26,1,0x39334b);
                }
                int a=mid+side*(160+inset);
                Box(side>0?a:a-13,j,14,11,0x383148);
                Box(side>0?a:a-13,j+10,14,1,0x685269);
                Box(mid+side*160,j,1,11,0x836051);
            }
        }
        for(int j=0;j<2;j++)
        {
            int y=j==0?0:378;
            Box(0,y,w,6,0x101023);Box(0,y+5,w,1,0x58415a);
        }
        Place("Vom thap "+z,End(0),0,baseY,-30);
        Glow(0,baseY+moon/(float)P,Light[z],3f,-25);
    }
    static int Celestial(int z)=>z==2 ? 0xffc169 : z==5 ? 0xffe8ab : 0xa5cace;
    void Clock(int x,int y)
    {
        Ring(x,y,71,0x18182e,71);
        foreach(int r in new[]{69,64,61,47,44,12}) Ring(x,y,r,0xb57d51,r==64?3:1);
        for(int i=0;i<60;i++)
        {
            float a=i*Mathf.PI/30;
            int r=i%5==0?50:57;
            Line(x+(int)(r*Mathf.Cos(a)),y+(int)(r*Mathf.Sin(a)),x+(int)(60*Mathf.Cos(a)),y+(int)(60*Mathf.Sin(a)),0xf2c078);
        }
        for(int i=-1;i<=1;i++)
        {
            Line(x+i,y,x+31+i,y+38,0xedbf80);
            Line(x+i,y,x-25+i,y+17,0xedbf80);
        }
    }

    void Glow(float x,float y,int tint,float scale,int order)
    {
        var sr=Place("Anh sang",halo,x,y,order);
        sr.color=C(tint,92);
        sr.transform.localScale=Vector3.one*scale;
        lamps.Add(sr.transform);
    }

    internal SpriteRenderer Platform(float x,int y,float width,TowerCourse.Type kind)
    {
        int n=Mathf.RoundToInt(width*P);
        bool checkpoint=y%24==0;
        int trim=checkpoint?0xffc155:kind==TowerCourse.Type.Glass?0xe78aff:
            kind==TowerCourse.Type.Lift?0x6af6ff:0x86e1c6;
        int key=n*256+(checkpoint?99:(int)kind);
        if(!ledges.TryGetValue(key,out var sprite))
        {
            Begin(n,22);
            for(int side=0;side<2;side++)
            for(int j=0;j<12;j++)
            {
                int edge=side==0?5:n-6;
                Box(edge-2,j,5,j+1,0x171327);
                Line(edge,j,edge+(side==0?j:-j),j+2,0x785343);
            }
            Box(0,10,n,12,0x090c1b);
            Box(1,12,n-2,1,0xa07452);
            for(int i=1;i<n;i+=13)
            {
                int len=Mathf.Min(12,n-i-1);
                Box(i,14,len,6,checkpoint?0x82523e:0x50475c);
                Box(i,17,len,3,checkpoint?0xb77d4c:0x796b76);
                Box(i,19,len,1,0xceac86);
            }
            Box(0,20,n,2,trim);
            Box(2,21,n-4,1,0xfff5d5);
            for(int k=-5;k<=5;k++)
            {
                int a=5-Mathf.Abs(k);
                Box(n/2+k,12-a,1,2*a+1,0x191327);
                if(a>1)Box(n/2+k,14-a,1,2*a-3,trim);
            }
            if(kind==TowerCourse.Type.Glass)
                for(int k=0;k<4;k++)Line(6+k*14,21,2+k*14,14,0xc161ef);
            ledges[key]=sprite=End(1);
        }
        if(checkpoint)
        {
            Glow(x,y+1,0xffbe64,1.55f,-3);
            Begin(46,62);
            for(int i=0;i<2;i++)
            {
                Ring(23,36,21-i*3,0xf0bc69);
                Line(23,60-i*6,6+i*3,36,0xffdb84);
                Line(23,60-i*6,40-i*3,36,0xffdb84);
                Line(6+i*3,36,23,11+i*6,0xffdb84);
                Line(40-i*3,36,23,11+i*6,0xffdb84);
            }
            Ring(23,36,9,0xffefb6,9); Ring(27,39,8,0x523951,8);
            Place("An hoc vien",End(0),x,y,-4);
        }
        return Place("Bac "+y, sprite,x,y,2);
    }

    internal void WallRune(float x,float y)
    {
        Begin(9,94);
        Box(3,0,3,94,0x378786);
        for(int k=2;k<88;k+=13)
        {
            Line(0,k,4,k+5,0xb4fff5);Line(4,k+5,8,k,0xb4fff5);
        }
        Place("Van bat tuong",End(),x,y,2);
        Glow(x,y,0x3df6ee,.9f,1);
    }

    internal SpriteRenderer Spirit(float x,float y)
    {
        Begin(36,24);
        foreach(int side in new[]{-1,1})
            for(int k=0;k<3;k++)
                for(int j=0;j<4;j++)
                    Line(18+side*5,10+j,18+side*(17-2*k),19-4*k+j,k==0?0xffdf94:0x38c4c1);
        Ring(18,11,9,0x56e0d3,9);Ring(18,11,7,0x122038,7);
        Box(14,10,2,4,0xfdffa6);Box(20,10,2,4,0xfdffa6);
        Line(15,22,18,19,0xffffff);Line(18,19,21,22,0xffffff);
        return Place("Linh thu",End(),x,y,4);
    }

    internal SpriteRenderer Trap(float x,float y,float width,int type)
    {
        int n=Mathf.RoundToInt(width*P);
        if(type==0)
        {
            Begin(n,14);
            for(int i=0;i<n;i++)
            {
                int a=12-3*Mathf.Abs(i%8-4);
                Box(i,0,1,a,0xff503c);Box(i,a-3,1,2,0xffb25e);
            }
            Box(0,0,n,3,0x43132e);
            return Place("Gai",End(0),x,y,3);
        }
        if(type==1)
        {
            Begin(n,108);
            for(int i=0;i<n;i++)Box(i,0,1,h,i<2||i>n-3?0xff4d19:R(2)==0?0xffdb47:0xff9134);
            for(int j=0;j<28;j++) Box(3+R(n-6),R(h),1,13,0xfff6bc);
            return Place("Cot lua",End(),x,y,4);
        }
        Begin(n,n);
        int r=n/2;
        for(int i=0;i<10;i++)
        {
            float a=i*Mathf.PI/5;
            for(int j=-2;j<=2;j++)
                Line(r+(int)((r-4)*Mathf.Cos(a))+j,r+(int)((r-4)*Mathf.Sin(a)),r+(int)(r*Mathf.Cos(a+.25f)),r+(int)(r*Mathf.Sin(a+.25f)),0xff8366);
        }
        Ring(r,r,r-3,0xd44b39,r-3);Ring(r,r,r-5,0x331834,r-5);Ring(r,r,3,0xffd373,3);
        return Place("Banh rang",End(),x,y,3);
    }

    internal Transform Flood()
    {
        Begin(320,190);
        for(int i=0;i<w;i++)
        {
            Box(i,0,1,190,0xa51d20);
            Box(i,146,1,44,0xef3e1a);
            Box(i,174+R(10),1,16,0xffad23);
            Box(i,187,1,3,0xfff490);
        }
        var sr=Place("Dung nham",End(1),0,89,7);
        for(int i=0;i<8;i++) ripples.Add(Place("Lua",halo,-9+2.5f*i,89,8));
        wave=sr.gameObject;
        return sr.transform;
    }

    internal void Burst(float x,float y)
    {
        burstAt=Time.time;
        origin=new Vector2(TowerCourse.Center+x,y);
    }

    internal void Animate(float t,float feet)
    {
        for(int i=0;i<sparks.Count;i++)
        {
            float y=Mathf.Repeat(i*9.61f+t*(.5f+i%4*.3f)-feet+9,18)+feet-9;
            sparks[i].position=new Vector3(TowerCourse.Center-10+(i*4.77f)%20+.36f*Mathf.Sin(t+i),y);
            sparks[i].localScale=Vector3.one*(1+.62f*Mathf.Sin(i+t*2));
        }
        float dt=Time.time-burstAt;
        for(int i=0;i<particles.Length;i++)
        {
            var p=particles[i];
            if(dt>.38f) { if(p.gameObject.activeSelf) p.gameObject.SetActive(false); continue; }
            p.gameObject.SetActive(true);
            p.position=origin+new Vector2(Mathf.Cos(i*2.4f),Mathf.Sin(i*2.4f))*dt*5f;
            p.localScale=Vector3.one*(3-dt*7);
        }
        for(int i=0;i<lamps.Count;i++)
        {
            var sr=lamps[i].GetComponent<SpriteRenderer>();
            var color=sr.color;
            color.a=.35f+.07f*Mathf.Sin(t*3+i);
            sr.color=color;
        }
        for(int i=0;i<ripples.Count;i++)
        {
            var sr=ripples[i];
            sr.enabled=wave && wave.activeSelf;
            if(!sr.enabled)continue;
            sr.color=C(0xff983b,150);
            sr.transform.position=new Vector3(TowerCourse.Center-9+2.5f*i,wave.transform.position.y-.2f);
            sr.transform.localScale=Vector3.one*(1.4f+.2f*Mathf.Sin(t*7+i));
        }
    }
    GameObject wave;
    internal void Dispose()
    {
        foreach(var obj in owned) if(obj) Object.Destroy(obj);
    }
}
