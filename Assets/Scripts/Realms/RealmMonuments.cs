using UnityEngine;
using static UnityEngine.Mathf;

// Silhouettes are scan-converted on the parallax plane, never imported sprites.
internal sealed partial class RealmArt
{
    void Poly(int rgb,params int[] points)
    {
        int bottom=points[1],top=bottom;
        for(int i=1;i<points.Length;i+=2){bottom=Min(bottom,points[i]);top=Max(top,points[i]);}
        int[] cuts=new int[points.Length/2];
        for(int y=bottom;y<top;y++)
        {
            int count=0;
            for(int i=0;i<points.Length;i+=2)
            {
                int j=(i+2)%points.Length;
                int a=points[i+1],b=points[j+1];
                if((a>y)==(b>y)) continue;
                cuts[count++]=points[i]+(points[j]-points[i])*(y-a)/(b-a);
            }
            System.Array.Sort(cuts,0,count);
            for(int i=0;i+1<count;i+=2) Box(cuts[i],y,cuts[i+1]-cuts[i]+1,1,C(rgb));
        }
    }

    void Monuments()
    {
        // Keep the first vista legible for a full camera width. The distant
        // monuments move slower than the terrain, so their spacing differs.
        switch(id)
        {
            case 0:
                foreach(int u in new[]{164,616,1120,1655,2096}) Aqueduct(u,-64);
                foreach(int u in new[]{179,807,1254,1964}) Stag(u,u==1254?152:77);
                foreach(int u in new[]{79,435,1008,1470,1820,2188}) Ruin(u,-58,R(117,220));
                break;
            case 1:
                foreach(int u in new[]{170,575,1012,1320,1777,2099})
                {
                    Aqueduct(u,-96);
                    Geode(u,u==1320?154:86);
                }
                for(int x=-100;x<2480;x+=R(45,108))
                {
                    int y=R(132,287);
                    int h=R(24,93);
                    for(int i=0;i<h;i++)
                    {
                        int w=2+i/4;
                        Box(x-w,y+i,w*2,1,C(0x151635,i/5));
                        Box(x-w,y+i,2,1,C(0x565a9c,-i/3));
                    }
                    Box(x-h/4,y+h,h/2+2,330,C(0x12152e));
                    if(x%3==0) Lantern(x,y-26);
                }
                break;
            case 2:
                foreach(int u in new[]{189,751,1262,1950})
                    Furnace(u,u==1262?109:66);
                foreach(int x in new[]{320,528,824,1044,1472,1700,2102,2330})
                {
                    int y=R(56,172);
                    Chain(x-25,y,370); Chain(x+25,y,370);
                    Box(x-31,y-8,62,8,C(0x281323));
                    for(int i=0;i<8;i++) Line(x-29+7*i,y-7,x-24+7*i,y-2,C(0xc36835),2);
                    Box(x-6,y-18,11,11,C(0x241324));
                    Ring(x,y-21,7,0x693339,3);
                    Gear(x,y+39,28);
                }
                break;
            case 3:
                foreach(int x in new[]{173,537,952,1416,1765,2085}) Island(x,x==537?128:24);
                foreach(int x in new[]{-45,350,789,1214,1638,1929,2249}) Blossom(x,R(65,151));
                foreach(int x in new[]{232,626,1128,1524,1880}) Bell(x,R(92,152));
                break;
            case 4:
                foreach(int x in new[]{163,714,1190,1697,2298})
                    Watcher(x,x==1190?139:87);
                for(int x=40;x<2320;x+=122)
                {
                    int y=R(-24,31);
                    for(int i=0;i<23;i++)
                    {
                        int a=x+R(-52,53),h=y+R(9,47);
                        Box(a,y-44,3,h-y+44,C(0xb56e65));
                        Oval(a+1,h+2,1,3,C(0xffd798));
                    }
                    Light(x,y+17,0xff4932,2.2f);
                }
                break;
        }
        for(int x=-48;x<2420;x+=R(85,222))
        {
            int y=R(165,280);
            if(id==4 && x>1840 && x<2250) continue;
            for(int k=0;k<5;k++)
            {
                int l=x+R(-32,43),width=R(2,22);
                for(int j=0;j<210;j++)
                    for(int a=0;a<width;a++)
                    {
                        int u=l+a-j/3;
                        if(pixels[I(u,y-j)].a!=0)continue;
                        Dot(u,y-j,C(id==1?0x7beaff:0xffe6b4,0,Max(0,32-j/7)));
                    }
            }
        }
    }

    void Aqueduct(int x,int y)
    {
        int baseColor=id==0?0x163949:0x202049;
        for(int a=x-216;a<x+216;a+=72)
        {
            for(int j=-36;j<36;j++)
            {
                int v=y+(int)(34*Sqrt(1-j*j/1296f));
                Box(a+j,v,1,y+53-v,C(baseColor));
                Box(a+j,v,1,3,C(baseColor,17));
                Dot(a+j,v+7,C(baseColor,10));
            }
            Box(a-41,y-135,10,146,C(baseColor));
            Box(a-43,y-9,14,7,C(baseColor,8));
            for(int k=0;k<6;k++) Box(a-36+k*12,y+53,2,10,C(baseColor));
            Box(a-36,y+62,73,2,C(baseColor));
            if(a%3==0) for(int j=0;j<17;j++) Box(a-38+R(-9,11),y-R(9,41),1,50,C(0x23504f));
        }
    }

    void Ruin(int x,int y,int h)
    {
        for(int i=0;i<h;i+=17)
        {
            int a=x+R(-1,2);
            Brick(a-16,y+i,32,17,0x203b47,R(-5,6));
            Box(a-8,y+i,2,17,C(0x101e35)); Box(a+10,y+i,2,17,C(0x37535c));
        }
        Brick(x-22,y+h,44,12,0x315159,0);
        for(int i=0;i<64;i++)
        {
            int a=x+R(-24,25),b=y+h+R(6,19);
            Oval(a,b,R(1,6),R(1,4),C(0x347364,R(-28,13)));
            if(i%4==0) Box(a,b-28,1,26,C(0x367461));
        }
        Ring(x,y+h-18,9,0x91cca0,1,4);
    }

    void Stag(int x,int y)
    {
        // Crown of branching antlers, stone mask and bronze inlay.
        Ring(x,y+6,48,0x458e80,2);
        Ring(x,y+6,53,0x98b978);
        for(int n=0;n<36;n++)
        {
            float a=n*PI/18;
            int r=n%3==0?60:55;
            Line(x+(int)(49*Cos(a)),y+6+(int)(49*Sin(a)),x+(int)(r*Cos(a)),y+6+(int)(r*Sin(a)),C(0xffdc88));
        }
        for(int i=-1;i<=1;i+=2)
        {
            int U(int u)=>x+i*u;
            Poly(0x102534,x,y+21,U(31),y+9,U(44),y-27,U(75),y-61,U(106),y-163,x,y-171);
            for(int j=0;j<55;j++)
            {
                int a=R(13,59),b=y-6-a+R(-30,16);
                Line(U(a),b,U(a+9),b-27,C(0x21424a,R(-14,6)),R(2,6));
            }
            Poly(0x244855,U(14),y+16,U(45),y+26,U(36),y+5,U(14),y-1);
            Poly(0x10212e,U(17),y+12,U(40),y+22,U(31),y+8);
            int px=U(15),py=y+20;
            for(int j=0;j<62;j++)
            {
                int u=U(15+j),v=y+21+(int)(.008f*j*j+5*Sin(j*.09f));
                int w=Max(2,9-j/9);
                Line(px,py,u,v,C(0x233541),w); Line(px,py+w,u,v+w,C(0xe1be78),2);
                if(j%13==3)
                {
                    int end=R(20,48);
                    Line(u,v,U(11+j),v+end/2,C(0x37534a),5);
                    Line(U(11+j),v+end/2,U(19+j),v+end,C(0x618565),3);
                    Line(U(13+j),v+end/2,U(19+j),v+end,C(0xffd374));
                }
                if(j==42 || j==55)
                {
                    int b=v-18-j%13;
                    Box(u,b,1,v-b,C(0xc5904c)); Ring(u,b,4,0xffce61,1,4); Light(u,b,0xffbd40,.66f);
                }
                px=u;py=v;
            }
            Poly(i<0?0x517876:0x355765,x,y+28,U(25),y+21,U(22),y-8,U(10),y-37,x,y-48);
            Poly(i<0?0x799d86:0x4c7372,x,y+14,U(15),y+7,U(7),y-20,U(8),y-35,x,y-41);
            Poly(0x102334,U(7),y-8,U(23),y+3,U(19),y-11,U(9),y-14);
            Line(U(10),y-10,U(19),y-5,C(0xb6ffb6),2);
            Light(U(14),y-9,0x45ffac,.87f);
            Line(U(4),y+21,U(18),y+12,C(0xe8c07d),2);
            Line(U(19),y-10,U(9),y-35,C(0xbaa66f));
            Line(U(26),y-7,U(31),y-55,C(0xbb904f));
            Ring(U(31),y-57,5,0xf9c16b,1,4);
        }
        Poly(0x142739,x-9,y-34,x,y-38,x+9,y-34,x+5,y-44,x,y-47,x-5,y-44);
        Ring(x,y+18,9,0xf4dc80,2,4); Ring(x,y+18,4,0xc7ffb7,2,4);
        Line(x,y+8,x,y-31,C(0xbdd5a0));
        for(int a=-85;a<90;a+=6)
        {
            int b=y-105+Abs(a)/3+R(-5,7);
            Oval(x+a,b,10,9,C(0x194148,R(-12,15)));
            Box(x+a,b-18,2,16,C(0x45986c));
        }
    }

    void Geode(int x,int y)
    {
        for(int j=0;j<30;j++)
        {
            float a=j*PI/15;
            int h=R(66,117);
            int Xp(float angle,int r)=>x+(int)(Cos(angle)*r);
            int Yp(float angle,int r)=>y+(int)(Sin(angle)*r);
            Poly(0x242255,Xp(a-.15f,42),Yp(a-.15f,42),Xp(a,h),Yp(a,h),Xp(a+.15f,42),Yp(a+.15f,42));
            Poly(0x3c4894,Xp(a-.13f,52),Yp(a-.13f,52),Xp(a,h),Yp(a,h),Xp(a,48),Yp(a,48));
            Line(Xp(a,58),Yp(a,58),Xp(a,h),Yp(a,h),C(0x6588de));
        }
        Oval(x,y,54,54,C(0x111b49));
        for(int j=0;j<6;j++)
        {
            Ring(x,y,49-j,0x365c9e);
            Ring(x,y,40-j,0x20316c,1,6);
        }
        Ring(x,y,53,0x78dffa,2); Ring(x,y,43,0x727ee9,1,6);
        for(int j=0;j<12;j++)
        {
            float a=j*PI/6;
            Ring(x+(int)(Cos(a)*49),y+(int)(Sin(a)*49),4,0x9adcff,1,4);
        }
        Poly(0x8286ee,x,y+34,x+15,y,x,y-33,x-15,y);
        Poly(0xa3fffd,x,y+34,x,y-21,x-13,y+4);
        Poly(0x4454c6,x,y-33,x,y-4,x+15,y);
        Line(x,y+33,x,y-29,C(0xfaffff),2); Light(x,y,0x18d7ff,2.8f);
        for(int j=0;j<22;j++)
        {
            int u=x+R(-76,77),v=y+R(-52,67);
            if(Abs(u-x)<24)continue;
            Ring(u,v,R(2,5),0x68f4ff,1,4);
        }
    }

    void Furnace(int x,int y)
    {
        Box(x-54,y-126,109,290,C(0x23101e));
        for(int j=0;j<24;j++)
        for(int k=-2;k<=2;k++)
            Brick(x-55+k*23+45,y-110+j*14,23,14,0x48202c,R(-8,7));
        for(int j=0;j<3;j++)
        {
            int a=x-29+29*j;
            Box(a-4,y+10,9,119,C(0x1e1420));
            Box(a-2,y+31,4,82,C(0xcd4028));
            Box(a,y+31,2,82,C(0xff9140));
        }
        Oval(x,y+4,61,61,C(0x240f1c)); Ring(x,y+4,60,0x924536,4);
        for(int s=-1;s<=1;s+=2)
        {
            int U(int i)=>x+i*s;
            Poly(0x341827,U(14),y+24,U(73),y+72,U(68),y+31,U(38),y+4);
            Poly(0xce6438,U(35),y+21,U(71),y+68,U(57),y+39);
            Poly(0x79352d,x,y+49,U(39),y+36,U(50),y+3,U(28),y-34,x,y-10);
            Poly(0x48202b,x,y+34,U(43),y+24,U(36),y-4,x,y-14);
            Line(U(6),y+10,U(40),y+25,C(0x1a101e),6);
            Line(U(10),y+11,U(34),y+21,C(0xff7823),4);
            Line(U(10),y+10,U(31),y+19,C(0xffef75),2);
            Light(U(20),y+15,0xff4012,1.3f);
            for(int j=0;j<6;j++) Box(U(25+3*j),y-10+4*j,3,5,C(0x24121c));
            Chain(U(62),y-81,y+148);
        }
        Ring(x,y+31,11,0xeca04f,2,4);
        Oval(x,y-19,21,16,C(0x1a0e19));
        for(int j=-19;j<=19;j+=7) Poly(0xc28b64,x+j,y-9,x+j+5,y-10,x+j+2,y-20);
        Fall(x,-40,y-20,true);
        Light(x,y-24,0xff4513,2);
    }

    void Island(int x,int y)
    {
        for(int j=-68;j<=68;j++)
        {
            int h=(int)((69-Abs(j))*(.75f+PerlinNoise(.053f*j+28,x*.035f)))+R(0,7);
            Box(x+j,y-h,1,h,C(0x301e39,Abs(j)/5));
            Box(x+j,y-h,1,5,C(0x88404b));
        }
        for(int i=0;i<3;i++)
        {
            int r=60-i*12,v=y+i*34;
            Box(x-r+14,v,2*r-28,32,C(0x311729));
            for(int j=-r+18;j<r-16;j+=9)
            {
                Box(x+j,v+6,7,17,C(0xb34532));
                Box(x+j+1,v+9,5,13,C(0xffb74f));
                Box(x+j+3,v+9,1,15,C(0x912c32));
                Box(x+j,v+15,7,1,C(0x802036));
            }
            for(int j=-r;j<=r;j++)
            {
                int raise=(int)(16*Pow(Abs(j)/(float)r,6));
                int h=(r-Abs(j))*23/r;
                Box(x+j,v+21+raise,1,h+8,C(0x251a34));
                Box(x+j,v+22+raise,1,2,C(0xbf4d32));
                Box(x+j,v+26+raise+h,1,2,C(0xf88b45));
                if(j%6==0) Box(x+j,v+29+raise,1,h,C(0x552b43));
            }
            Light(x,v+13,0xff7632,1.8f);
            for(int s=-1;s<=1;s+=2)
            {
                int a=x+s*(r-11);
                Box(a,v+1,2,26,C(0x2b1628)); Oval(a,v+7,4,6,C(0xfd6434));
                Box(a-3,v+6,6,2,C(0xffbe5c));
            }
        }
        Box(x-1,y+106,3,42,C(0x231326));
        for(int j=0;j<5;j++) Box(x-7+j,y+112+j*6,15-j*2,3,C(0xdd7748));
        for(int j=0;j<30;j++)
        {
            int a=x+R(-65,61);
            Box(a,y-14,2,12,C(0x953e4a));
            Oval(a,y,R(6,12),R(2,5),C(0xb53142,R(-29,18)));
        }
    }

    void Blossom(int x,int y)
    {
        for(int i=0;i<5;i++)
        {
            int a=x+R(-92,92),b=y+R(-23,32);
            Line(x,y-72,a,b,C(0x35172c),4);
            for(int j=0;j<28;j++)
            {
                int u=a+R(-28,28),v=b+R(-7,15);
                Oval(u,v,R(6,21),R(3,12),C(0xa3374e,R(-36,12)));
                for(int k=0;k<16;k++) Box(u+R(-13,13),v+R(2,13),R(2,6),2,C(0xff8780,R(-58,31)));
            }
        }
    }

    void Bell(int x,int y)
    {
        Chain(x,y+38,320);
        Ring(x,y+38,8,0xae6d3d,3);
        for(int j=-21;j<=21;j++)
        {
            int h=Max(4,34-j*j/22-Max(0,Abs(j)-16)*4);
            Box(x+j,y,1,h,C(0x6c3330,20-Abs(j)*2));
            Box(x+j,y+2,1,3,C(0xffab4d)); Box(x+j,y+h-1,1,2,C(0xef8b45));
        }
        Ring(x,y+16,7,0xffc05c,1,4);
        Box(x-2,y-29,5,29,C(0x87273b)); Line(x,y-29,x+8,y-39,C(0xe74638),4);
    }

    void Watcher(int x,int y)
    {
        Ring(x,y+18,43,0xf67e53,2); Ring(x,y+18,47,0xb43e47);
        for(int s=-1;s<=1;s+=2)
        {
            int U(int i)=>x+s*i;
            for(int j=0;j<17;j++)
            {
                int w=100-j*3, h=78-j*8;
                Poly(0x261326,U(18),y-27,U(66),y+h-10,U(w),y+h,U(w-26),y+h-24,U(19),y-49);
                Line(U(w),y+h,U(w-34),y+h-24,C(0x9c4656),2);
                Line(U(w-12),y+h-9,U(25),y-23-j,C(0x693044));
            }
            Poly(0x33152d,x,y+42,U(23),y+16,U(35),y-5,U(56),y-25,U(75),y-139,x,y-150);
            Poly(0x622338,x,y+42,U(21),y+9,U(14),y-26,x,y-46);
            Poly(0x120f22,x,y+29,U(15),y+9,U(13),y-8,x,y-19);
            Line(U(4),y+4,U(11),y+7,C(0xff204f),2);
            Light(U(8),y+6,0xff0044,.73f);
            for(int i=0;i<6;i++)
            {
                Line(U(23+5*i),y-6-3*i,U(2+5*i),y-64-4*i,C(0x8d3b47),3);
                Line(U(3+5*i),y-66-4*i,U(22+6*i),y-120,C(0x522337),4);
            }
            Line(U(37),y-40,U(12),y-61,C(0xd78867),4);
            Line(U(2),y-55,U(26),y-48,C(0xd78854),4);
        }
        Box(x-3,y-115,7,88,C(0xd48859));
        Box(x-1,y-115,2,88,C(0xffecaf));
        Ring(x,y-55,10,0xffca72,2,4);
        Light(x,y-54,0xff4455,1.5f);
    }
}
