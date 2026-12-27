using UnityEngine;
using UnityEngine.UI;

// Ve truc tiep tren Canvas, toa do tinh tu tam khung 1280 x 720.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class AcademyArtwork : MaskableGraphic
{
    public enum Layout { Story, Diploma, Banner }
    public Layout layout;
    int page;
    VertexHelper mesh;
    static Color32 Ink(int rgb, int alpha = 255) =>
        new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, (byte)alpha);
    static Vector2 P(float x, float y) => new Vector2(x,y);
    static Vector2 Rad(float angle, float r) => P(Mathf.Cos(angle)*r, Mathf.Sin(angle)*r);

    public void SetPage(int index)
    {
        page = Mathf.Clamp(index, 0, 3);
        SetVerticesDirty();
    }

    void Fill(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 bottom, Color32 top)
    {
        int i = mesh.currentVertCount;
        mesh.AddVert(a,bottom,Vector2.zero);
        mesh.AddVert(b,top,Vector2.zero);
        mesh.AddVert(c,top,Vector2.zero);
        mesh.AddVert(d,bottom,Vector2.zero);
        mesh.AddTriangle(i,i+1,i+2);
        mesh.AddTriangle(i,i+2,i+3);
    }

    void Box(float x, float y, float w, float h, Color32 color)
    {
        var a = P(w,h)*.5f;
        var b = P(w,-h)*.5f;
        var p = P(x,y);
        Fill(p-a,p-b,p+a,p+b,color,color);
    }

    void Line(Vector2 a, Vector2 b, float size, Color32 c)
    {
        Vector2 n = Vector2.Perpendicular((b-a).normalized)*size*.5f;
        Fill(a-n,a+n,b+n,b-n,c,c);
    }

    void Kite(Vector2 p, float w, float h, Color32 c)
        => Fill(p-P(0,h),p-P(w,0),p+P(0,h),p+P(w,0),c,c);

    void Star(Vector2 p, float r, Color32 c)
    {
        Kite(p,r*.17f,r,c);
        Kite(p,r*.74f,r*.14f,c);
    }

    void Disc(Vector2 p, float r, Color32 center, Color32 edge, int n=72)
    {
        int k = mesh.currentVertCount;
        mesh.AddVert(p,center,Vector2.zero);
        for (int i=0;i<=n;i++)
        {
            mesh.AddVert(p+Rad(i*2*Mathf.PI/n,r),edge,Vector2.zero);
            if (i>0) mesh.AddTriangle(k,k+i+1,k+i);
        }
    }

    void Ring(Vector2 p, float r, float width, Color32 c, int n=84)
    {
        for (int i=0;i<n;i++)
            Line(p+Rad(i*2*Mathf.PI/n,r),p+Rad((i+1)*2*Mathf.PI/n,r),width,c);
    }

    void Frame(float x, float y, float w, float h, Color32 c, float t=1)
    {
        Box(x,y-h/2,w,t,c); Box(x,y+h/2,w,t,c);
        Box(x-w/2,y,t,h,c); Box(x+w/2,y,t,h,c);
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        mesh=vh;
        var gold=Ink(0xe7bd79);
        if (layout == Layout.Banner)
        {
            var area = rectTransform.parent is RectTransform panel ? panel.rect : rectTransform.rect;
            Box(0,0,area.width,area.height,Ink(0x0f1025,238));
            Frame(0,0,area.width-8,area.height-8,gold);
            if (area.height >= 60)
                foreach(int s in new[]{-1,1}) Star(P(s*(area.width/2-32),0),14,gold);
        }
        else
        {
            Fill(P(-1800,-880),P(-1800,880),P(1800,880),P(1800,-880),Ink(0x070919),Ink(0x26213f));
            var rng = new System.Random(4077);
            for (int i=0;i<235;i++)
            {
                var p=P(rng.Next(-880,880),rng.Next(-500,500));
                if(i%10==0) Star(p,rng.Next(3,11),gold);
                else Box(p.x,p.y,1.8f,1.8f,Ink(0xe5ceab,rng.Next(60,180)));
            }
            if (layout == Layout.Diploma) Diploma();
            else Story(gold);
        }
        mesh=null;
    }

    void Diploma()
    {
        var brown=Ink(0x96632d);
        var gold=Ink(0xd6a250);
        var dark=Ink(0x183339);
        var mid=P(0,42);
        Disc(mid,685,Ink(0x328080,125),Ink(0x0f272a,0),128);
        Ring(mid,548,1,Ink(0xdab068,85),180);
        Ring(mid,563,1,Ink(0xdab068,45),180);
        Box(0,33,1010,534,Ink(0x020213,180));
        Box(0,42,1000,528,dark);
        Frame(0,42,998,526,gold,3);
        Box(0,42,982,510,Ink(0xe7c893));
        Disc(mid,257,Ink(0xfffcde),Ink(0xfff1cb,0));
        for(int i=0;i<45;i++)
        {
            float x=-486+i*22;
            Box(x,42,22,510,Ink(0xfff9db,(int)(175-135*Mathf.Pow(x/490,4))));
        }
        Frame(0,42,960,488,brown,2);
        Frame(0,42,948,476,brown);
        foreach(int a in new[]{-1,1})
        foreach(int b in new[]{-1,1})
        {
            var o = mid+P(a*470,b*234);
            Vector2 At(float x,float y) => o-P(a*x,b*y);
            Line(At(0,46),At(46,0),2,brown);
            Line(At(0,57),At(57,0),1,brown);
            Kite(At(13,13),10,10,dark);
            Star(At(13,13),7,gold);
            for(int i=0;i<6;i++)
            {
                var d = At(11+i*8,55-i*8);
                Kite(d,3,3,brown);
            }
            Star(At(72,3),8,brown); Star(At(3,72),8,brown);
        }

        // Huy hieu mat trang va hai nhanh nguyet que.
        var crest=P(0,236);
        Ring(crest,34,1.6f,brown);
        Ring(crest,30,1,gold);
        Disc(crest,27,dark,dark);
        Disc(crest+P(-3,0),18,Ink(0xffdf91),gold);
        Disc(crest+P(4,5),16,dark,dark);
        Star(crest+P(6,4),11,Ink(0xffe7ac));
        foreach(int s in new[]{-1,1})
        {
            Vector2 Leaf(int i) => crest+P(s*(31+i*8),-23+i*i*.52f);
            for(int i=0;i<8;i++)
            {
                var a=Leaf(i); var b=Leaf(i+1);
                Line(a,b,1.4f,brown);
                foreach(int side in new[]{-1,1})
                {
                    var dir=P(s*(8-side*4),side*11+i*.55f);
                    var n=Vector2.Perpendicular(dir.normalized)*2.5f;
                    Fill(a,a+dir*.46f+n,a+dir,a+dir*.46f-n,brown,gold);
                }
            }
            Line(P(111*s,236),P(359*s,236),1,brown);
            Star(P(368*s,236),9,brown);
            Line(P(s*38,-162),P(s*380,-162),1,brown);
            Star(P(s*384,-162),8,brown);
            Line(P(s*236,8),P(s*308,8),1,brown);
            Kite(P(s*224,8),5,5,brown);
            Line(P(s*130,-121),P(s*130,-91),1,brown);
        }
        Box(0,-74,762,1,Ink(0x986937,143));

        // Dai lua va dau sap do co khac hang thi.
        var seal=P(0,-185);
        foreach(int s in new[]{-1,1})
        {
            var end=seal+P(s*33,-96);
            var a=seal+P(0,4);
            Fill(a-P(16,0),a+P(16,0),end+P(16,0),end-P(16,0),Ink(0x580f20),Ink(0xb13736));
            Line(a+P(s*11,0),end+P(s*11,0),1.5f,gold);
        }
        for(int i=0;i<32;i++)
            Disc(seal+Rad(i*Mathf.PI/16,48),8,Ink(0xb83233),Ink(0x651428),10);
        Disc(seal,51,Ink(0xcd4140),Ink(0x8e1729));
        Ring(seal,47,2,gold);Ring(seal,41,1,gold);
        foreach(int s in new[]{-1,1}) Star(seal+P(s*32,0),5,Ink(0xffdf9d));
    }

    void Story(Color32 gold)
    {
        var rand=new System.Random(187+page);
        int[] skies={0xe29d69,0x7acfd8,0xd7858a,0xecc680};
        int[] ridges={0x624464,0x275279,0x573765,0x4e4169};
        var rim=Ink(skies[page]);
        var night=Ink(0x111429);
        var stone=Ink(0x241e3c);
        var haze=Ink(ridges[page]);
        var pale=Ink(0xffedbd);
        Disc(P(-270,30),520,Ink(skies[page],105),Ink(0x201730,0));
        Frame(0,0,1210,654,Ink(0x947855));
        Frame(0,0,1198,642,Ink(0xa78864,100));
        foreach(int a in new[]{-1,1})
        foreach(int b in new[]{-1,1}) Star(P(a*603,b*324),15,gold);
        const float cx=-305;
        Fill(P(-555,-266),P(-555,266),P(-55,266),P(-55,-266),rim,Ink(0x172344));
        var moon=P(cx+new[]{51,-64,0,48}[page],116);
        Disc(moon,136,Ink(skies[page],214),Ink(skies[page],0));
        for(int i=0;i<130;i++)
        {
            var p=P(rand.Next(-540,-66),rand.Next(-42,251));
            if(i%8==0) Star(p,rand.Next(4,10),pale);
            else Box(p.x,p.y,2,2,pale);
        }
        Ring(moon,106,1,Ink(0xffe8b7,108));
        Ring(moon,95,1,Ink(0xffe8b7,154));
        Disc(moon,72,Ink(0xfff5dc),pale);
        for (int i=0;i<22;i++)
        {
            int w=rand.Next(25,125);
            Box(rand.Next(-550+w/2,-60-w/2),rand.Next(-30,143),w,rand.Next(2,6),Ink(0xffddb6,72));
        }
        for(int j=0;j<3;j++)
        {
            Color32 c=Color.Lerp(haze,night,j*.38f);
            float y=-110;
            for (int x=-555;x<-55;x+=25)
            {
                float v=rand.Next(-70,30)-j*48;
                Fill(P(x,-266),P(x,y),P(x+25,v),P(x+25,-266),stone,c);
                y=v;
            }
        }
        // Cum thap tren dinh nui, cua so vang va mai nhon.
        void Spire(float x,float y,int r,int roof)
        {
            Box(x,(y-212)*.5f,r*2,y+212,stone);
            Box(x-r*.58f,(y-212)*.5f,r*.84f,y+212,Ink(0x463156));
            var tip=P(x,y+roof);
            Fill(P(x-r-6,y),tip,tip,P(x+r+6,y),night,stone);
            Line(P(x-r-6,y),tip,2,rim);
            Box(x,y-2,2*r+8,4,night);
            Box(x,y+roof,1,38,gold);
            Star(tip+P(0,20),6,pale);
            for(int k=0;k<5;k++)
            for(int s=-1;s<=1;s++)
            {
                float a=x+s*r*.58f,b=y-17-k*25;
                Box(a,b,4,11,rand.Next(4)==0?night:rim);
                Box(a,b,1,11,stone);
            }
        }
        Spire(cx-117,-7,18,47);
        Spire(cx+95,10,21,50);
        Spire(cx-53,26+page*7,25,59);
        Spire(cx+new[]{0,17,52,0}[page],53+page*20,30,79);
        Spire(cx+41,-29,24,65);
        for(int i=0;i<10;i++) Box(cx-113+22*i,-62,17,32,stone);
        Box(cx,-132,224,155,stone);
        for(int i=-5;i<=5;i++) Box(cx+i*19,-92,6,19,rim);
        for(int x=-555;x<-55;x+=5)
        {
            float y=-155-56*Mathf.Sin(.015f*x+page)-rand.Next(14);
            Box(x+2.5f,(y-266)*.5f,5.1f,y+266,night);
            if(rand.Next(4)==0)
            {
                var apex=P(x+2,y+rand.Next(17,52));
                if(x>-542 && x<-68) Fill(P(x-9,y-14),apex,apex,P(x+12,y-14),night,night);
            }
        }
        Frame(cx,0,502,534,gold,2);
        Frame(cx,0,516,548,Ink(0xb59160));
        foreach(int a in new[]{-1,1})
        foreach(int b in new[]{-1,1}) Star(P(cx+a*255,b*270),13,gold);
        for(int i=0;i<4;i++)
        {
            var p=P(219+i*32,-139);
            Kite(p,7,7,i==page?gold:Ink(0x735e57));
            if(i!=page) Kite(p,5,5,night);
        }
        Line(P(34,81),P(500,81),1,Ink(0xa9885a));
        Star(P(518,81),11,gold);
    }
}
