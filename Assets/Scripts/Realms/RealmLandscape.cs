using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class RealmArt
{
    void Sky()
    {
        int high=new[]{0x0d1339,0x090e30,0x260f28,0x412251,0x160c29}[id];
        int low=new[]{0x56b9b1,0x215f9e,0xee5430,0xffaf68,0xba2347}[id];
        for(int y=-Y;y<H-Y;y++)
        {
            Color32 row=Color32.Lerp(C(low),C(high),SmoothStep(0,1,InverseLerp(-32,176,y)));
            Box(-X,y,W,1,row);
        }
        for(int i=0;i<1500;i++)
        {
            int x=R(-X,1850),y=R(28,310);
            Dot(x,y,C(0xb6bef6,R(-68,42)));
            if(i%18!=0) continue;
            Line(x-1,y,x+1,y,C(0xffeed1)); Line(x,y-2,x,y+2,C(0xffeed1));
        }
        if(id==0 || id==3 || id==4)
        {
            int x=id==4 ? 1384 : 174, y=id==4 ? 88 : 87;
            Glow(x,y,125,id==0 ? 0x41deb7 : 0xff6a41,.8f);
            Oval(x,y,31,31,C(id==0 ? 0xb8ffeb : 0xffebad));
            if(id==4)
            {
                for(int i=0;i<80;i++)
                {
                    float a=i*2*PI/80;
                    float l=R(34,47);
                    Line(x+(int)(30*Cos(a)),y+(int)(30*Sin(a)),x+(int)(l*Cos(a)),y+(int)(l*Sin(a)),C(0xff694b));
                }
                Ring(x,y,35,0xffc983);
                Oval(x,y,29,29,C(0x260f29));
                Ring(x,y,51,0xe5594d);
                Ring(x,y,55,0xe5594d);
            }
            else
            {
                Oval(x,y+1,28,28,C(id==0 ? 0xe2fff4 : 0xfff6d0));
                for(int i=0;i<40;i++)
                {
                    int u=R(-23,23),v=R(-23,23);
                    if(u*u+v*v<540) Oval(x+u,y+v,R(1,5),1,C(id==0 ? 0xcbf9ec : 0xffecc4));
                }
            }
        }
        if(id!=1)
        for(int i=0;i<105;i++)
        {
            int x=R(-X,1900),y=R(28,201);
            if(id==4 && Abs(x-1384)<104 && y<150)continue;
            int tint=id==0 ? 0x47859d : id==3 ? 0xf69383 : 0xb03943;
            for(int j=0;j<7;j++)
                Oval(x+R(-36,36),y+R(-3,4),R(6,39),R(1,4),C(tint,R(-5,6),170));
        }

        for(int layer=0;layer<3;layer++)
        {
            int tint=(layer==0 ? new[]{0x39788b,0x224887,0x9b3237,0xb45865,0x79213d}
                : layer==1 ? new[]{0x235569,0x182f63,0x672339,0x783857,0x511933}
                : new[]{0x14374b,0x181b44,0x37182c,0x432744,0x34142d})[id];
            int ridge=48-layer*27;
            for(int x=-X;x<W-X;x++)
            {
                int y=ridge+(int)(Sin(x*.026f+layer*3)*16+PerlinNoise(x*.018f,layer+4)*32-14);
                Box(x,-Y,1,y+Y,C(tint));
                if(id==0 && x%5==0) Pine(x,y-7,R(12,36),tint);
                if(id==3 && x%152==0 && layer<2) Temple(x+12,y-8,3-layer,tint);
                if(id==4 && x%39==0 && Abs(x-1384)>62) Spire(x,y-10,R(38,90),tint);
                if(id==2 && x%46==0)
                {
                    int h=R(35,110);
                    Box(x,y-18,17,h,C(tint)); Box(x-2,y+h-21,21,5,C(tint));
                    for(int j=0;j<6;j++) Box(x+R(2,14),y+R(-4,h-24),2,4,C(0xe37343));
                    Glow(x+8,y+h-16,36,0xff4316,.48f);
                }
                if(id==1 && x%42==0) Shard(x,y-20,R(44,120),R(-39,40),tint,0x3977b1);
            }
        }
        if(id==0)
        {
            for(int x=332;x<486;x+=24) Spire(x,4,135-Abs(410-x)+R(-12,12),0x18374e);
            for(int x=320;x<480;x+=32) Pine(x,-4,R(45,86),0x123249);
        }
        if(id==1)
            for(int x=-100;x<1750;x+=9)
            {
                int bottom=R(92,150)+(int)(30*Sin(x*.032f));
                Line(x,bottom,x+R(-8,8),bottom+45,C(0x172351),R(3,12));
                Box(x,bottom+45,10,220,C(0x101637));
            }

        // Broken reflections in the lakes below the route.
        int lake=id==1 ? -80 : -36;
        for(int y=lake;y>=-Y;y--)
        {
            int wobble=R(-6,7);
            for(int x=-X+8;x<W-X-8;x++)
                pixels[I(x,y)]=Color32.Lerp(pixels[I(x+wobble,2*lake-y)],C(id==2 ? 0xb21f16 : 0x090d24),InverseLerp(lake+28,lake-110,y));
            for(int k=0;k<20;k++) Box(R(-100,1900),y,R(2,21),1,C(accent,-44,R(25,117)));
        }
        if(id==2) Box(-100,lake,2200,2,C(0xffb135));
    }

    void Pine(int x,int y,int h,int color)
    {
        Box(x-1,y,3,h,C(color));
        for(int i=0;i<4;i++)
        {
            int r=(i+2)*h/25;
            for(int j=-r;j<=r;j++) Box(x+j,y+h-i*h/6-r*2+Abs(j)/3,1,Max(1,2*(r-Abs(j))),C(color));
        }
    }

    void Spire(int x,int y,int h,int tint)
    {
        int w=h/9;
        Box(x-w,y,w*2+1,h*2/3,C(tint));
        for(int i=-w-3;i<=w+3;i++)
            Box(x+i,y+h*2/3,1,(w+4-Abs(i))*3,C(tint));
        Box(x,y+h*2/3,1,w*3+22,C(tint));
        for(int i=-1;i<=1;i++) Box(x+i*(w/2),y+h/2,2,7,C(id==4 ? 0xd44258 : 0xeba259));
    }

    void Temple(int x,int y,int count,int tint)
    {
        for(int i=0;i<count;i++,y+=19)
        {
            int radius=28-i*4;
            Box(x-radius/2,y-5,radius,20,C(tint));
            for(int j=-radius;j<=radius;j++)
            {
                int roof=RoundToInt(13*Pow(1-Abs(j)/(float)radius,2))+Max(0,Abs(j)-radius+5);
                Box(x+j,y+9+roof/2,1,4+roof/2,C(tint));
            }
            for(int j=-1;j<=1;j++) Box(x+j*6,y+4,3,5,C(0xffb067));
        }
        Box(x-1,y,2,20,C(tint));
    }

    void Shard(int x,int y,int h,int tilt,int shade,int lit)
    {
        int w=Max(3,h/7);
        for(int i=0;i<h;i++)
        {
            int u=x+i*tilt/h, r=Min(w,1+(h-i)/2);
            Box(u-r,y+i,r*2,1,C(shade,i*14/h));
            Box(u-r+1,y+i,r,1,C(lit,i*39/h-33));
            Box(u+r/2,y+i,Max(1,r/3),1,C(lit,-37));
            Dot(u-r,y+i,C(lit,53));
            if(i>h-w*2) Box(u-r,y+i,r,1,C(lit,29));
            Dot(u,y+i,C(lit,35));
        }
    }

    void Landmarks()
    {
        switch(id)
        {
            case 0:
                foreach(int x in new[]{-11,48,365,515,709,967,1114,1330,1588,1692,1872,2030,2271,2460}) Tree(x,-28,false);
                foreach(int x in new[]{103,322,465,649,797,933,1115,1271,1480,1663,1808,1963,2120,2290}) Lantern(x,79+x%41);
                break;
            case 1:
                foreach(int x in new[]{31,355,530,701,840,1012,1280,1516,1715,1840,2018,2210,2450})
                {
                    Fall(x+30,-78,220,false);
                    for(int i=0;i<6;i++)
                        Shard(x+R(-33,33),-61,R(73,156),R(-43,44),0x282964,0x4389cd);
                    Shard(x,-61,169,20,0x34457c,0x57cded);
                    Light(x+20,100,accent,2.2f);
                }
                break;
            case 2:
                foreach(int x in new[]{38,367,611,910,1130,1360,1560,1823,2044,2270})
                {
                    Box(x-18,-45,36,321,C(0x2f1528));
                    for(int y=-35;y<260;y+=44)
                    {
                        Box(x-21,y,42,10,C(0x492131));
                        Box(x-20,y,40,2,C(0x9e4438));
                        for(int i=-15;i<18;i+=10) Box(x+i,y+5,2,2,C(0xef7340));
                    }
                    Fall(x+47,-36,106,true);
                    Box(x+30,104,33,11,C(0x441d28));
                    Box(x+31,104,31,2,C(0xff7731));
                    Chain(x+110,40,240);
                    if(x==38 || x==611 || x==1130 || x==1823)
                    {
                        Gear(x+62,147,30); Gear(x+107,168,23);
                    }
                    else { Gear(x+103,70,43); Gear(x+166,95,28); }
                }
                break;
            case 3:
                foreach(int x in new[]{284,470,854,1210,1560,1900,2170}) Torii(x,x==470 ? 84 : -6);
                foreach(int x in new[]{-10,362,594,1040,1372,1754,2040,2311}) Tree(x,x==294 ? 25 : -28,true);
                break;
            case 4:
                foreach(int x in new[]{-12,306,581,831,1090,1325,1540,1760,1910,2205,2447})
                {
                    Column(x,-48,270);
                    Column(x+36,-48,270);
                    for(int j=-98;j<=98;j++)
                    {
                        int h=105+(int)(100*Sqrt(1-Abs(j)/99f));
                        Box(x+144+j,h,1,235,C(0x211127));
                        Box(x+144+j,h,1,3,C(0xb8645a));
                        Box(x+144+j,h+8,1,4,C(0x61304a));
                    }
                    Banner(x+17,158);
                    if(x==306 || x==831 || x==1325 || x==1760) Rose(x+144,85+x%41);
                    Lantern(x+67,73);
                }
                break;
        }
    }

    void Tree(int x,int y,bool red)
    {
        int bark=red ? 0x321c33 : 0x0d2436;
        int green=red ? 0x942643 : 0x154552;
        int h=R(123,163);
        for(int i=0;i<h;i++)
        {
            int dx=x+(int)(Sin(i*.051f)*6),w=9+(h-i)/14+Max(0,26-i);
            Box(dx-w,y+i,w*2,1,C(bark));
            Box(dx+w-4,y+i,3,1,C(green,-8));
            Dot(dx-w+1,y+i,C(green));
        }
        for(int j=0;j<9;j++)
        {
            int dx=R(28,105)*(j%2==0 ? -1 : 1),v=y+h+R(-45,59);
            Line(x,y+h-68,x+dx/2,v-10,C(bark),6);
            Line(x+dx/2,v-10,x+dx,v,C(bark),4);
            for(int i=0;i<12;i++)
            {
                int a=x+dx+R(-31,31), b=v+R(0,32),r=R(9,31);
                Oval(a,b,r,r/2,C(green,-R(7,27)));
                Oval(a,b+4,r-1,r/2,C(green,R(-6,8)));
                for(int k=0;k<35;k++)
                {
                    int u=R(-r,r);
                    Box(a+u,b+5+r/2-Abs(u)/3+R(-4,4),R(2,6),R(1,4),C(red ? 0xe24a42 : 0x26816e,R(-27,14)));
                }
            }
            if(red) continue;
            for(int k=0;k<4;k++)
            {
                int a=x+dx+R(-22,23), end=v-R(14,70);
                Box(a,end,1,v-end,C(0x123c42));
                for(int b=end;b<v;b+=R(3,9)) Box(a+R(-2,1),b,3,4,C(0x277363));
            }
        }
    }

    void Chain(int x,int y,int top)
    {
        for(int j=y;j<top;j+=8)
        {
            Box(x-2,j,5,7,C(0x201325));
            Box(x-1,j+1,3,5,C(0x543041));
            Box(x,j+2,1,3,C(0x180f1e));
            Box(x,j+5,1,5,C(0xb16945));
        }
    }

    void Lantern(int x,int y)
    {
        Box(x,y,1,290,C(0x1b1426));
        Box(x-5,y-9,11,17,C(0x31192b)); Box(x-4,y-7,9,13,C(0xe8632c));
        Box(x-2,y-6,5,11,C(0xffcd5c)); Box(x,y-5,2,9,C(0xfff7ad));
        Box(x-7,y+6,15,2,C(0xd3924f)); Box(x-6,y-9,13,2,C(0xa75d39));
        Box(x,y-16,1,7,C(0xc94534));
        Light(x,y,0xff8927,1.6f);
    }

    void Fall(int x,int y,int top,bool lava)
    {
        int w=lava ? 10 : 18;
        for(int k=0;k<12;k++)
        {
            var line=Show("Dòng chảy",shimmer,0,0,-18);
            line.color=C(lava ? 0xffda63 : 0xb3ffff,0,160);
            line.transform.localScale=new Vector3(1,1+k%4,1);
            streams.Add((line.transform,x+((13*k)%(2*w))-w,y+7,top-y-14));
        }
        for(int i=-w;i<=w;i++)
        {
            int color=lava ? 0xf76c29 : 0x416fba;
            Box(x+i,y,1,top-y,C(color,R(-29,22),lava ? 238 : 124));
            for(int b=y;b<top-30;b+=R(18,69)) Box(x+i,b,1,R(8,31),C(lava ? 0xffc445 : 0x75dfee,0,160));
        }
        for(int i=0;i<46;i++) Oval(x+R(-28,29),y+R(-5,8),R(2,7),R(1,4),C(lava ? 0xffad3e : 0x84eeff,R(-38,8)));
        Light(x,y,accent,2.8f);
    }

    void Gear(int x,int y,int r)
    {
        int n=2*r+14;
        var data=new Color32[n*n];
        for(int i=0;i<data.Length;i++)
        {
            int a=i%n-n/2,b=i/n-n/2;
            float d=Sqrt(a*a+b*b), angle=Atan2(a,b);
            bool tooth=Cos(angle*16)>.07f;
            if(d>r+(tooth?5:0) || d<4 || (d>10 && d<r-6 && Cos(angle*8)<.45f)) continue;
            data[i]=C(d>r+(tooth?3:-2) || Abs(d-8)<1 || Abs(d-r+5)<1 ? 0xa74a34 : 0x35182a);
        }
        wheels.Add(Show("Bánh răng",SpriteOf(data,n,n),x/16f,y/16f,-16));
    }

    void Torii(int x,int y)
    {
        foreach(int d in new[]{-1,1})
        {
            int a=x+d*49;
            Box(a-7,y-30,15,148,C(0x452035)); Box(a-4,y-20,9,139,C(0x9e3035));
            Box(a-4,y-20,2,130,C(0xde5e39)); Box(a-9,y+9,19,16,C(0x292034));
            Box(a-9,y+24,19,2,C(0xf19751));
            Lantern(x+d*68,y+57);
        }
        Box(x-68,y+84,137,8,C(0x9c2f37));
        for(int i=-86;i<=86;i++)
        {
            int v=y+105+(int)(14*Pow(Abs(i)/86f,4));
            Box(x+i,v,1,13,C(0x381b2e)); Box(x+i,v,1,6,C(0xb43a35)); Dot(x+i,v+12,C(0xffb068));
            if(Abs(i)>48) continue;
            int rope=y+63+i*i/158;
            Box(x+i,rope,1,3,C(0xf1a24e));
            if(i%15==0) Line(x+i,rope,x+i-3,rope-11,C(0xffe5b7),3);
        }
        Box(x-10,y+79,21,31,C(0xf6ae54)); Box(x-9,y+80,19,29,C(0x3d1e39));
        Ring(x,y+94,6,0xe78042,2,4);
    }

    void Column(int x,int y,int h)
    {
        for(int i=-11;i<=11;i++) Box(x+i,y,1,h,C(0x371934,12-Abs(i)*2+(i%5==0 ? 9 : 0)));
        for(int b=y;b<y+h;b+=36)
        {
            Box(x-13,b,27,5,C(0x29112b)); Box(x-13,b+4,27,1,C(0x834050));
        }
    }

    void Banner(int x,int y)
    {
        for(int i=-18;i<=18;i++)
        {
            int h=116-Abs(i)+R(0,5);
            Box(x+i,y-h,1,h,C(0x811533,(int)(Sin(i*.6f)*8)));
            Box(x+i,y-h+6,1,2,C(0xca7241));
        }
        Box(x-24,y,49,4,C(0xc5884f));
        Ring(x,y-55,13,0xe79b54,2,4); Box(x,y-87,2,62,C(0xe79b54));
    }

    void Rose(int x,int y)
    {
        Oval(x,y,69,69,C(0x26112d));
        for(int i=0;i<12;i++)
        {
            float q=i*PI/6;
            int a=x+(int)(Cos(q)*40),b=y+(int)(Sin(q)*40);
            Ring(a,b,20,0xb04653,2);
            Oval(a,b,8,8,C(i%2==0 ? 0xfd733d : 0xbc204f));
            Line(x,y,a,b,C(0xea975d));
        }
        foreach(int r in new[]{15,20,57,64,69}) Ring(x,y,r,0xd88152,2);
        Oval(x,y,11,11,C(0xffbd67)); Light(x,y,0xfa1447,3.3f);
    }
}
