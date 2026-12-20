using UnityEngine;
using static UnityEngine.Mathf;

internal sealed partial class RealmArt
{
    void Brick(int x,int y,int w,int h,int tint,int v)
    {
        Box(x,y,w,h,C(tint,v-19));
        Box(x+1,y+2,w-2,h-3,C(tint,v));
        Box(x+2,y+h-2,w-4,1,C(tint,v+15));
        Box(x+1,y+2,1,h-4,C(tint,v+7));
        for(int i=0;i<w/3;i++) Box(x+R(2,w-3),y+R(2,h-1),R(1,4),1,C(tint,v+R(-12,12)));
        if(R(0,3)!=0) return;
        int u=x+w/2;
        for(int i=0;i<h/2;i++) Dot(u+=R(-1,2),y+h-1-i,C(tint,v-19));
    }

    void Cliff(int l,int r,int y)
    {
        int rock=new[]{0x243647,0x30335b,0x472639,0x433048,0x3c253d}[id];
        int cap=new[]{0x6a9773,0x5993c4,0xa55b3b,0xad6950,0x956078}[id];
        int rim=new[]{0xb8ef88,0x9bffff,0xffcd66,0xffd18a,0xffb486}[id];
        Box(l,-Y,r-l,y+Y,C(0x0c0b1b));
        for(int b=y-24;b>y-164;b-=14)
        {
            int a=l;
            while(a<r)
            {
                int w=Min(r-a,R(18,36));
                if(r-a-w<8) w=r-a;
                Brick(a,b,w,14,rock,R(-7,8)-Min(31,(y-b)/3));
                a+=w;
            }
        }
        Weather(l,r,y,rock);
        for(int i=l;i<r;i+=16)
        {
            Brick(i,y-11,16,11,cap,R(-12,5));
            Box(i,y-2,16,2,C(rim));
            Box(i,y-9,16,1,C(rock));
            if(id==0)
            {
                for(int j=0;j<15;j++)
                {
                    int x=i+R(0,16);
                    Line(x,y-2,x+R(-2,3),y+R(0,6),C(0x71b957,R(-32,38)));
                    if(j==0) Box(x,y+3,2,2,C(0xffbc56));
                }
            }
            else if(id==1 && R(0,2)==0)
            {
                for(int j=0;j<4;j++)
                {
                    int u=i+R(1,15),h=R(4,32);
                    for(int k=0;k<h;k++) Box(u,y-9-k,1+(h-k)/7,1,C(0x5eb5dd,-k*2));
                }
            }
            else
            {
                Box(i+6,y-7,3,3,C(0x392432)); Dot(i+7,y-5,C(rim));
                Box(i,y-14,16,2,C(rock,11));
            }
        }

        for(int i=l+9;i<r-8;i+=R(49,95))
        {
            if(id==0)
            {
                for(int j=0;j<5;j++)
                {
                    int u=i+R(-9,9),h=R(5,49);
                    Box(u,y-h-6,1,h,C(0x29604a));
                    for(int v=0;v<h;v+=4) Box(u+R(-2,1),y-v-8,3,3,C(0x489050,-v));
                }
            }
            if(id==1) for(int j=0;j<4;j++) Shard(i+R(-7,8),y-1,R(6,22),R(-9,10),0x424d96,0x5dbfe1);
            if(id==2)
            {
                Box(i-8,y-41,17,21,C(0x241323));
                for(int j=-5;j<=5;j+=5) Box(i+j,y-38,2,15,C(0xfe6329));
                Light(i,y-30,0xf64b16,1.45f);
            }
            if(id==3 || id==4)
            {
                Box(i-7,y-67,15,51,C(0x281327));
                for(int j=-6;j<=6;j++) Box(i+j,y-64,1,46,C(rock,4-Abs(j)*3));
                Box(i-10,y-22,21,4,C(cap,-24)); Box(i-10,y-19,21,1,C(rim,-18));
                Ring(i,y-32,6,cap,1,4);
            }
        }
        if(r-l>80)
        {
            for(int x=l+36;x<r-16;x+=R(101,166))
            {
                if(id==0 || id==1)
                {
                    for(int j=0;j<4;j++)
                    {
                        int u=x+R(-11,12),h=R(4,14);
                        Box(u,y,2,h,C(0xa29d94)); Oval(u,y+h,4,2,C(accent));
                        Box(u-3,y+h,7,1,C(0xe6ffb7));
                    }
                    Light(x,y+8,accent,.96f);
                }
                else
                {
                    Box(x-5,y,11,3,C(rock,20)); Box(x-3,y,7,15,C(0x442133));
                    Box(x-6,y+14,13,4,C(0xb76843)); Box(x-5,y+17,11,1,C(0xffbe68));
                    for(int j=-4;j<=4;j++) Box(x+j,y+18,1,R(10,16)-Abs(j)*2,C(0xff632f));
                    Oval(x,y+21,2,4,C(0xffe37a));
                    Light(x,y+24,0xff7520,1.25f);
                }
            }
        }
    }

    void Bridge(int l,int r,int y)
    {
        Planks(l,r,y);
        for(int x=l;x<r;x+=8)
        {
            int v=R(-11,16);
            Box(x,y-6,8,6,C(0x2b1828)); Box(x,y-4,7,3,C(id==1?0x397eae:id==2?0x704347:id==4?0x833049:0x97503b,v));
            Box(x,y-1,7,1,C(id==1?0xaeffff:0xffcf7d)); Dot(x+3,y-3,C(0x392039));
        }
        foreach(int s in new[]{-1,1})
        {
            int x=s==1 ? l+4 : r-6;
            Line(x,y-17,x+12*s,y-6,C(0x542c32),3);
            Box(x-2,y-19,6,14,C(0x361e2c)); Box(x,y-17,2,13,C(0x95553c));
            Box(x-2,y-9,6,2,C(0xe4994d));
            Box(x,y-20,2,3,C(accent));
        }
    }

    void Portal(int x)
    {
        for(int j=-28;j<=28;j++)
        {
            int h=41+(int)(33*Sqrt(1-j*j/(28f*28)));
            Box(x+j,0,1,h,C(0x160f28));
            Box(x+j,h-8,1,11,C(0x81445b));
            Box(x+j,h,1,2,C(0xffc166));
        }
        foreach(int s in new[]{1,-1})
        {
            int a=x+s*26;
            for(int i=0;i<5;i++) Brick(a-6,i*11,12,11,0x634059,0);
            Box(a-8,0,16,6,C(0xc98248)); Box(a-8,48,16,4,C(0xef9855));
            Ring(a,33,5,0xffc055,1,4);
        }
        Ring(x,67,9,0xffbe66,2,4); Ring(x,67,5,0xff784c,1,4);
        Ring(x,32,10,0xde6649,2,4); Box(x-3,27,7,11,C(0xffac52));
    }

    void Foreground()
    {
        for(int x=-150;x<3230;x+=R(51,152))
        {
            for(int i=0;i<22;i++)
            {
                int a=x+R(-38,39),h=R(-126,-99);
                Oval(a,h,18,12,C(0x0a0919,0,232));
                Box(a-18,-Y,36,h+Y,C(0x0a0919));
                if(id==1) Shard(a,h,R(12,34),R(-11,11),0x0d0c22,0x252247);
                else Line(a,h,a+R(-16,17),h+R(3,24),C(0x0a0919),3);
            }
            if(id==2 || id==4) Chain(x,138+R(0,75),390);
            else if(id==0 || id==3)
                for(int i=0;i<30;i++) Oval(x+R(-58,59),R(152,221),R(7,38),R(7,21),C(0x0c1124,0,222));
        }
    }

    Sprite Gate()
    {
        var data=new Color32[8*240];
        for(int i=0;i<data.Length;i++)
            data[i]=C(i/8%16<3 ? 0xff9248 : i%8==3 ? 0xea3055 : 0x451934);
        return SpriteOf(data,8,240);
    }

    Sprite PortalLight()
    {
        var data=new Color32[56*72];
        for(int i=0;i<data.Length;i++)
        {
            float a=(i%56-27.5f)/19,b=(i/56-35.5f)/29;
            float r=Sqrt(a*a+b*b);
            float wave=Sin(Atan2(a,b)*5+21*r);
            float d=Abs(r-.92f+wave*.04f);
            data[i]=C(d<.043f ? 0xe9ffff : d<.12f ? 0x54ffec : d<.21f ? 0x238ddd : 0x412579,
                (int)(wave*19),(int)(255*Clamp01((1.36f-r)*4)));
        }
        return SpriteOf(data,56,72);
    }

    Sprite Key()
    {
        var data=new Color32[18*18];
        for(int i=0;i<data.Length;i++)
        {
            int x=i%18,y=i/18;
            bool e=x>=5 && x<=12 && y>=4 && y<=13 && (x<=6 || y<=5 || y>=12 || (y>=8 && y<=9 && x<11));
            data[i]=C(e ? 0xfff8c7 : x==0||x==17||y==0||y==17 ? 0xffc363 : 0x24172d);
        }
        return SpriteOf(data,18,18);
    }
}
