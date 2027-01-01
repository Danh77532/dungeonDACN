using UnityEngine;
using static UnityEngine.Mathf;

// Native pixel art, drawn left to right with the feet at y=0. No imported artwork.
internal sealed partial class CreaturePixels
{
    readonly Color32[] data;
    readonly int n;
    int floor,pose;
    const int Ink=0x160f25, Deep=0x28203b, Iron=0x4e4964, Silver=0xaaa9bf, Snow=0xfff7d7;
    const int Bronze=0x8e4539,Gold=0xf1a138,Sun=0xffe079,Red=0xff3b39,Mint=0x68ffda;
    public CreaturePixels(int size)
    {
        n=size;data=new Color32[size*size];
    }

    void Pixel(int x,int y,int color,int alpha=255)
    {
        x+=n/2; y+=floor;
        if((uint)x>=n || (uint)y>=n)return;
        data[y*n+x]=new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,(byte)alpha);
    }

    void Rect(int x,int y,int w,int h,int c,int alpha=255)
    {
        for(int j=0;j<h;j++)for(int i=0;i<w;i++)Pixel(x+i,y+j,c,alpha);
    }
    void Line(int x,int y,int a,int b,int c,int width=1)
    {
        int d=Max(1,Max(Abs(x-a),Abs(y-b)));
        for(int i=0;i<=d;i++)Rect(x+(a-x)*i/d-width/2,y+(b-y)*i/d-width/2,width,width,c);
    }
    void Egg(int x,int y,int w,int h,int c)
    {
        for(int i=-h;i<=h;i++)
        {
            int r=RoundToInt(w*Sqrt(Max(0,1-(float)(i*i)/(h*h))));
            Rect(x-r,y+i,2*r+1,1,c);
        }
    }
    void Polygon(int c,params int[] p)
    {
        int lo=p[1],hi=p[1];
        for(int i=1;i<p.Length;i+=2){lo=Min(p[i],lo);hi=Max(p[i],hi);}
        var edges=new int[p.Length/2];
        for(int y=lo;y<=hi;y++)
        {
            int k=0;
            for(int i=0;i<p.Length;i+=2)
            {
                int j=(i+2)%p.Length,a=p[i+1],b=p[j+1];
                if((a>y)==(b>y))continue;
                edges[k++]=p[i]+(p[j]-p[i])*(y-a)/(b-a);
            }
            System.Array.Sort(edges,0,k);
            for(int i=1;i<k;i+=2)Rect(edges[i-1],y,edges[i]-edges[i-1]+1,1,c);
        }
    }
    void Jewel(int x,int y,int r,int c,int light)
    {
        Polygon(Ink,x-r-1,y,x,y+r+2,x+r+1,y,x,y-r-1);
        Polygon(c,x-r,y,x,y+r+1,x+r,y,x,y-r);
        Polygon(light,x-r+1,y,x,y+r,x,y-1);
        Rect(x-1,y,2,2,Snow);
    }

    void Outline()
    {
        var copy=(Color32[])data.Clone();
        for(int i=n+1;i<data.Length-n-1;i++)
        {
            if(copy[i].a!=0)continue;
            if(copy[i+1].a+copy[i-1].a+copy[i-n].a+copy[i+n].a>0)
                data[i]=new Color32(17,11,30,255);
        }
    }

    void Feet(int x,int h,int c,int trim)
    {
        for(int s=-1;s<=1;s+=2)
        {
            int a=x*s+(pose==1?-s*3:0);
            int lift=pose==1 && s>0 ? 2:0;
            Egg(a,lift+h,h,h+1,Ink);
            Rect(a-h+1,lift+2,h*2,h+2,c);
            for(int i=0;i<3;i++)
            {
                int k=a-h+2+3*i;
                Polygon(trim,k,lift+1,k+2,lift+5,k+3,lift+1);
            }
        }
    }

    public Color32[] Draw(CreatureKind kind,int frame)
    {
        pose=frame;
        floor=n==64 ? 11 : 15;
        if(kind==CreatureKind.DuskOwl) floor=7;
        switch(kind)
        {
            case CreatureKind.Thornback: Hedgehog();break;
            case CreatureKind.TwinReaper: Reaper();break;
            case CreatureKind.PlagueCap: Shroom();break;
            case CreatureKind.IronRoller: Roller();break;
            case CreatureKind.DuskOwl: Owl();break;
            case CreatureKind.Caldera: Volcano();break;
            case CreatureKind.FurnaceDrake: Engine();break;
        }
        Outline();
        return data;
    }

    void Hedgehog()
    {
        Feet(12,5,Bronze,Sun);
        floor+=pose%2;
        Egg(-4,16,20,13,0x462137);
        Egg(1,14,17,10,0xc36037);
        Egg(3,13,13,7,0xffc578);
        for(int lane=0;lane<2;lane++)
        for(int i=0;i<8;i++)
        {
            float a=(20+i*24+lane*8)*Deg2Rad;
            int x=-5+RoundToInt(Cos(a)*14), y=16+RoundToInt(Sin(a)*10)-lane*5;
            int u=Clamp(x+RoundToInt(12*Cos(a+.38f)),-30,29);
            int v=y+RoundToInt((lane==0?18:11)*Sin(a+.27f))+3;
            Polygon(Ink,x-8,y-3,u,v,x+6,y+3,x+6,y-4);
            Polygon(lane==0?0x914341:0x6f3040,x-6,y-2,u,v-2,x+5,y+1);
            Polygon(lane==0?0xffb142:0xeb6635,u,v,x+3,y+2,x-1,y-2);
            Line(u,v,(u*2+x)/3,(v*2+y)/3,0xfff6be,2);
        }
        Egg(12,17,10,11,0x5a2534);Egg(15,16,10,9,0xe67a3c);
        Egg(10,26,5,6,0x402136);Egg(10,25,3,4,0xe48367);
        Polygon(0xffdf94,8,15,15,16,20,13,27,13,24,7,12,7);
        Egg(26,13,3,2,Ink); Pixel(25,14,Snow);
        Line(11,21,19,19,Ink,3);Rect(16,16,4,4,Ink);
        Rect(17,17,2,2,Sun);Pixel(18,18,Snow);
        Line(17,9,22,9,Bronze);Jewel(2,11,3,Red,Sun);
    }

    void Reaper()
    {
        Feet(7,5,Iron,Silver);
        floor+=pose==1?1:0;
        int lift=pose==2?8:pose==3?-6:0;
        Polygon(0x3b194a,-13,26,-22,8,-25,14,-26,1,-11,7,-4,1,6,8,15,3,9,29);
        Polygon(0x7237a4,-12,24,-23,5,-10,11,-8,6,3,20);
        Line(-12,26,-27,15,0xb050d6,2);
        Egg(0,21,12,12,Ink);
        for(int j=0;j<3;j++)
        {
            int y=11+j*5;
            Polygon(j%2==0?Iron:Deep,-10,y+5,0,y+2,10,y+6,8,y,0,y-2,-9,y);
            Line(-10,y+5,0,y+2,Silver);Line(0,y+2,9,y+5,0x9361c0);
        }
        for(int s=-1;s<=1;s+=2)
        {
            int X(int a)=>s*a;
            Line(X(8),24,X(16),16+lift,Ink,6);
            Line(X(9),24,X(16),16+lift,0x704299,3);
            Egg(X(11),25,6,5,0x494066);
            Line(X(7),28,X(16),30,0xc89bf4,2);
            int y=17+lift;
            Line(X(13),y-5,X(25),y+11,Bronze,3);
            Polygon(0x644b96,X(19),y+4,X(28),y+10,X(30),y+18,X(25),y+23,X(15),y+24,X(22),y+19,X(23),y+13);
            Line(X(17),y+24,X(25),y+23,Mint,2);Line(X(25),y+23,X(30),y+17,Mint,2);
            Line(X(30),y+17,X(28),y+10,0xcfffff,2); Line(X(28),y+10,X(19),y+4,Mint);
            Jewel(X(15),y,3,0x9564d5,Mint);
        }
        Polygon(Ink,-12,30,-10,41,-5,46,2,49,12,41,14,32,4,24,-7,27);
        Polygon(0x6637a4,-11,31,-9,42,1,48,9,42,13,33,2,39);
        Line(-9,41,1,47,0xd183ff,2);
        Line(-7,32,0,30,Mint,2);Line(5,30,11,33,Mint,2);
        Rect(0,26,5,2,0xb5a0d1);Jewel(1,21,4,0x854ec2,Mint);
    }

    void Shroom()
    {
        Feet(9,4,0x42735c,0x96e656);
        floor+=pose==2?-2:pose%2;
        for(int j=0;j<4;j++)
        {
            int x=-19+j*10;
            Line(x,12,x-3,3+j%2*2,0x468062,4);
            Egg(x-3,4+j%2*2,2,2,0xacea5f);
        }
        Egg(0,17,15,13,0x23524d);Egg(2,17,11,11,0x7ba651);
        Egg(1,16,10,8,0x24253b);
        Line(-6,19,0,17,0xceff51,2);Line(5,17,10,20,0xceff51,2);
        Egg(4,11,pose==3?6:3,pose==3?4:2,0x536c5c);
        Egg(5,11,pose==3?4:2,pose==3?3:1,Ink);
        for(int j=0;j<3;j++)
        {
            int a=-16+13*j,b=36+j%2*5;
            Line(a,28,a-4,b,0x427d5b,3);
            Egg(a-4,b,4,4,0xb8f332);
            Egg(a-5,b+1,2,2,Snow);
        }
        Egg(0,27,25,7,0x402343);
        for(int i=-21;i<=21;i+=5) Line(i/2,29,i,23,0xd26db2,2);
        Polygon(0x5f2f6d,-26,27,-19,35,-9,38,-2,44,10,40,19,36,27,27,17,26,9,29,1,25,-10,28,-18,25);
        Polygon(0xb33b85,-23,29,-12,36,-1,43,11,39,23,29,12,32,1,28,-11,31);
        Line(-14,36,0,43,0xff8cb6,2);
        foreach(int x in new[]{-18,-8,2,13,20})
        {
            int y=33-Abs(x)/4+(x==2?5:0);
            Egg(x,y,3,2,0xfbd184);Rect(x-1,y,2,2,Snow);
        }
        Egg(-21,24,2,4,0x97ee39); Egg(17,21,2,5,0xceff51);
    }

    void Roller()
    {
        bool ball=pose==3;
        if(!ball) Feet(12,5,Iron,Gold);
        int y=ball?21:pose==2?15:18;
        Egg(-2,y,21,19,Deep);
        for(int i=0;i<10;i++)
        {
            float a=i*PI/5;
            int x=-2+RoundToInt(16*Cos(a)),v=y+RoundToInt(14*Sin(a));
            Egg(x,v,6,6,Ink); Egg(x,v+1,5,5,Iron);
            Line(x-3,v+3,x+3,v+4,Silver);
            Rect(x-1,v-1,3,3,Gold);
        }
        Egg(-2,y,14,14,Bronze);Egg(-2,y+1,12,11,0xe37b30);
        Egg(-2,y,10,10,Deep);Jewel(-2,y,7,0xff451a,Sun);
        if(ball)return;
        Egg(15,y-3,10,10,Deep);
        Polygon(Iron,9,y+3,17,y+9,24,y+4,28,y-4,14,y-1);
        Polygon(Silver,12,y+6,18,y+12,24,y+5,18,y+7);
        Line(13,y-2,23,y-4,Red,3); Rect(18,y-4,3,3,Sun);
        Polygon(Gold,18,y-10,27,y-7,30,y-11,17,y-13);
        Line(22,y-11,26,y-10,Bronze);
    }

    void Owl()
    {
        int lift=pose==1 || pose==2 ? 13 : -3;
        for(int s=-1;s<=1;s+=2)
        {
            int X(int a)=>s*a;
            for(int j=0;j<5;j++)
            {
                int x=X(30-3*j), y=26+lift-j*4;
                Polygon(Deep,X(5),27,x,y+7,x-s*2,y,X(12),9+j);
                Polygon(j%2==0?0x29728c:0x2e516e,X(7),25,x,y+6,x-s*3,y,X(12),13);
                Line(x-s*2,y,x-s*8,y-2,Mint,2);
            }
        }
        Egg(0,19,12,13,0x1d334e); Egg(0,19,8,11,0x83bfa6);
        for(int j=0;j<3;j++)for(int i=-1;i<=1;i+=2)
            Line(0,9+j*4,i*5,13+j*4,0x376587,2);
        Egg(0,32,15,12,0x263351);
        for(int s=-1;s<=1;s+=2)
        {
            Polygon(0x35778b,s*16,29,s*18,48,s*3,39,s*2,29);
            Line(s*16,45,s*4,36,Mint,2);
            Egg(s*7,32,7,7,0xeac987);
            Egg(s*7,32,6,6,Ink); Egg(s*7+1,32,3,4,Mint);
            Rect(s*7+1,30,2,5,Ink);Pixel(s*7,34,Snow);
        }
        Jewel(0,41,4,Gold,Mint);
        Polygon(Gold,-3,29,3,29,1,23);
        Jewel(0,16,5,0x187e73,Mint);Rect(-1,13,3,7,Snow);Rect(-3,15,7,3,Snow);
    }

    void Volcano()
    {
        const int Basalt=0x30273d, Rock=0x5d4561, Edge=0xa47578, Magma=0xff580d;
        int lift=pose==1?2:pose==2?-4:pose==3?5:0;
        Feet(22,10,Bronze,Sun);
        floor+=lift;
        Egg(0,33,36,26,Basalt);
        for(int s=-1;s<=1;s+=2)
        {
            Polygon(Bronze,20*s,44,40*s,72,39*s,50,28*s,29);
            Polygon(Sun,25*s,49,40*s,72,34*s,53);
            Polygon(Rock,14*s,48,30*s,57,36*s,38,24*s,35);
            Line(24*s,48,30*s,56,Edge,3);
        }
        Polygon(Basalt,-31,45,-18,68,17,68,30,45);
        Egg(0,68,20,7,Bronze);Egg(0,69,18,5,Magma);Egg(0,69,14,3,Sun);
        for(int i=-2;i<=2;i++)
        {
            int x=i*6,h=pose==3?21-3*Abs(i):5+(i*i+pose*2)%5;
            Polygon(Magma,x-5,68,x+2,67+h,x+1,71,x+5,75,x+4,68);
            Polygon(Sun,x-3,68,x+1,68+h*2/3,x+3,68);
            Rect(x+2,70+h,2,2,Sun);
            Line(x,65,x-2,58,Red,3);Line(x-2,58,x+i*4,50,Magma,2);
        }
        Egg(1,37,26,19,Ink);
        for(int s=-1;s<=1;s+=2)
        {
            Polygon(Rock,0,49,20*s,57,27*s,49,10*s,42,2*s,42);
            Line(3*s,49,19*s,56,Edge,2);
            Polygon(Magma,3*s,39,21*s,46,16*s,37,7*s,36);
            Line(7*s,39,16*s,41,Sun,3);Rect(12*s,39,2,4,Snow);
            Polygon(Bronze,8*s,24,24*s,39,20*s,21,7*s,16);
            Polygon(Sun,12*s,23,21*s,35,19*s,24);
            int x=35*s,y=pose==2?36:pose==3?12:18;
            Egg(x,y+8,14,15,Ink);Egg(x,y+8,13,13,Rock);
            for(int i=-1;i<=1;i++)
            {
                int a=x+7*i;
                Line(a,y+3,a+3,y+15,Magma,3);
                Rect(a-3,y-9,7,13,Ink);Rect(a-2,y-7,5,10,Rock);
                Rect(a-2,y+1,5,3,Edge);Rect(a-2,y-8,4,3,Gold);
            }
            Rect(x-12,y+7,25,6,Bronze);Rect(x-11,y+11,23,2,Gold);
            Jewel(x,y+10,5,Magma,Sun);
        }
        Egg(0,29,14,pose==3?8:4,Red);
        for(int x=-9;x<=9;x+=6) Polygon(Sun,x-2,32,x+2,32,x,27);
        Jewel(0,15,9,Red,Gold);Jewel(0,15,5,Gold,Snow);
        Jewel(0,51,5,Magma,Sun);
    }

    void Engine()
    {
        const int Hull=0x96303b, Paint=0xe95236, Steel=0x65768d, Sky=0xb8e5ea;
        int j=pose==1?2:pose==2?-3:pose==3?4:0;
        for(int s=-1;s<=1;s+=2)
        {
            int x=s*23;
            Egg(x,10,16,10,Ink);
            Rect(x-12,2,25,14,Iron);
            for(int i=-1;i<=1;i++)
            {
                int k=x+i*9;
                Egg(k,8,5,6,Deep);Egg(k,8,3,4,Steel);Rect(k-1,7,3,3,Gold);
                Rect(k+pose%2*2-3,0,6,3,Iron);
            }
            Rect(x-12,14,26,6,Bronze);Rect(x-12,18,26,3,Gold);
        }
        floor+=j;
        for(int i=0;i<3;i++)
        {
            int x=-37+i*12,vent=59+i*7;
            Rect(x-5,29,11,vent-29,Deep);Rect(x-3,30,4,vent-31,Steel);
            Rect(x-6,vent-2,13,5,Bronze);Rect(x-6,vent+1,13,3,Gold);
            int h=pose==2?17:8+(i+pose)%3*3;
            Polygon(Red,x-4,vent+4,x-7,vent+h+2,x,vent+8,x+3,vent+h,x+4,vent+4);
            Line(x,vent+4,x-2,vent+h-3,Sun,3);
        }
        Polygon(Deep,-45,18,-43,46,-19,60,12,56,35,22,27,12,-31,12);
        Polygon(Hull,-44,25,-44,45,-22,54,7,48,9,23,-20,16);
        Line(-43,45,-22,54,Paint,4);
        for(int i=0;i<5;i++) Line(-40+i*5,40,-38+i*5,33,Sun,2);
        int a=-15,b=30;
        Egg(a,b,18,18,Ink);
        for(int i=0;i<12;i++)
        {
            float angle=i*PI/6+j*.08f;
            Rect(a+RoundToInt(15*Cos(angle))-2,b+RoundToInt(15*Sin(angle))-2,5,5,Gold);
        }
        Egg(a,b,14,14,Bronze);Egg(a,b,12,12,Gold);Egg(a,b,10,10,Ink);
        Egg(a,b,7,7,Red);Jewel(a,b,6,Gold,Sun);
        Polygon(Hull,-3,37,-2,55,-11,79,13,67,31,71,26,57,39,48,20,31);
        Polygon(Sun,0,61,-10,78,11,65);Polygon(Gold,18,58,30,70,26,54);
        Polygon(Deep,0,51,29,58,35,48,15,42);
        Polygon(Mint,7,51,27,54,21,48,15,47);Rect(18,49,4,3,Snow);
        Line(1,55,26,60,Paint,4);
        Jewel(1,48,6,Steel,Sky);
        int y=39-j;
        Rect(5,y-13,38,19,Deep);Rect(10,y-8,33,11,Steel);Rect(11,y,31,3,Sky);
        for(int x=12;x<=33;x+=7)
        {
            Rect(x,y-8,3,11,Ink);
            Polygon(Sun,x,y+5,x+5,y+5,x+3,y);
        }
        int m=pose==3?33:38;
        Rect(m,y-11,9,17,Bronze);Rect(m+1,y-9,5,14,Gold);
        Rect(m+7,y-9,4,13,Ink);Rect(m+8,y-7,3,9,Red);
        if(pose>=2)Polygon(Sun,m+9,y-7,53,y-9,49,y-3,54,y+2,m+9,y+1);
        Polygon(Paint,1,30,12,22,35,24,29,16,9,14);
        for(int x=7;x<=30;x+=7)Rect(x,19,3,3,Sun);
    }


    public Color32[] Effect(CreatureFx icon)
    {
        floor=n/2;
        const int White=0xffffff;
        switch(icon)
        {
            case CreatureFx.Dot: Rect(-16,-16,32,32,White); break;
            case CreatureFx.Warning:
                Polygon(White,-4,14,4,14,2,-5,-2,-5);
                Egg(0,-10,3,3,White);break;
            case CreatureFx.Plus:
                Rect(-3,-13,7,27,White);Rect(-13,-3,27,7,White);break;
            case CreatureFx.Flash:
                for(int s=-1;s<=1;s+=2)
                {
                    Polygon(White,0,15*s,4,0,-4,0);
                    Polygon(White,15*s,0,0,4,0,-4);
                    Line(8*s,8,0,0,White,2);Line(8*s,-8,0,0,White,2);
                }
                break;
            case CreatureFx.Shield:
                Polygon(White,-12,11,0,15,12,11,10,-6,0,-15,-10,-6);
                Polygon(Deep,-9,9,0,12,9,9,7,-4,0,-11,-7,-4);
                Line(-5,1,-1,-3,White,3);Line(-1,-3,6,5,White,3);break;
            case CreatureFx.Ring:
                for(int y=-15;y<=15;y++)for(int x=-15;x<=15;x++)
                    if(x*x+y*y is >=155 and <=225)Pixel(x,y,White);
                break;
            case CreatureFx.Smoke:
                for(int i=0;i<11;i++)
                {
                    int x=(i*7)%21-10,y=(i*5)%17-8;
                    Egg(x,y,5,6,0x478542);Egg(x,y+1,5,5,0x8cec41);Egg(x,y,4,4,0x60bc34);
                }
                for(int i=-9;i<=9;i+=9) Egg(i,11-i%4,2,2,0xdfff71);
                break;
            case CreatureFx.Crescent:
                Polygon(0x822bc4,-14,15,4,11,14,0,5,-11,-14,-15,-1,-8,4,0,-1,8);
                Polygon(0xf465ff,-11,15,6,10,14,0,6,-10,-11,-15,2,-8,8,0,2,8);
                Line(-7,14,6,10,Snow);Line(6,10,14,0,Snow,2);
                Line(-7,-14,6,-10,Snow);Line(6,-10,14,0,Snow,2);break;
            case CreatureFx.Feather:
                Polygon(0x19a6cd,-13,-7,-5,4,5,7,14,0,-3,-6);
                Polygon(Mint,-10,5,4,9,14,0,-1,0,-7,2,0,4);
                Line(-14,-4,10,2,White,2);break;
            case CreatureFx.Bolt:
                Polygon(0x08b5ff,-16,1,2,6,1,11,15,0,0,-11,2,-6);
                Polygon(Mint,-12,1,5,5,14,0,5,-6);
                Line(-6,0,12,0,White,3);break;
            case CreatureFx.Ember:
            case CreatureFx.Poison:
                bool toxic=icon==CreatureFx.Poison;
                Egg(0,0,14,14,toxic?0x398754:Red);Egg(0,1,11,11,toxic?0x82f126:Gold);
                Egg(-2,2,7,7,toxic?0xe6fe6a:Sun);
                Egg(-4,5,4,3,Snow);Rect(7,-6,3,3,Snow);break;
            case CreatureFx.Flame:
                Polygon(Red,-16,3,-8,12,-11,5,4,14,1,8,14,10,10,4,15,0,6,-2,15,-10,2,-7,5,-14,-9,-7,-16,-3);
                Polygon(Gold,-16,3,-3,9,-6,5,10,8,3,2,14,0,0,-3,9,-8,-8,-5,-16,-2);
                Polygon(Snow,-16,2,3,5,-2,1,9,0,-7,-3,-16,-1);break;
        }
        return data;
    }
}
