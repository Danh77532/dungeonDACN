using UnityEngine;
using static UnityEngine.Mathf;
using static CreatureKind;

internal sealed partial class CreaturePixels
{
    const int Wine=0x872943, Rose=0xff5263, Sea=0x175469, Teal=0x2caaa0, Lilac=0xd292ff,
        Plum=0x563179, Ice=0x80e6ff, Bone=0xeecb94, Azure=0x4c67bd;

    public Color32[] Academy(CreatureKind k,int frame)
    {
        pose=frame;
        floor=n==64?11:15;
        int sway=frame==1?1:frame==2?-2:frame==3?2:0;
        if(n==112) Sovereign(k,sway);
        else if(k==Mantis || k==Scarab) Beetle(k,sway);
        else if(k==Bell || k==Prism || k==Grimoire || k==Firepot) Relic(k,sway);
        else Guard(k,sway);
        Outline();
        return data;
    }

    void Ring(int x,int y,int r,int color,int w=1)
    {
        for(int i=0;i<360;i+=3)
            Rect(x+RoundToInt(Cos(i*Deg2Rad)*r),y+RoundToInt(Sin(i*Deg2Rad)*r),w,w,color);
    }
    void Plate(int x,int y,int w,int h,int shade,int mid,int rim)
    {
        Egg(x,y,w,h,Ink);
        Egg(x,y+1,w-1,h-1,shade);
        Egg(x-1,y+2,w-2,Max(1,h-3),mid);
        Line(x-w+2,y+2,x-2,y+h-1,rim,2);
    }

    void Guard(CreatureKind k,int s)
    {
        int bright=k==Pike?Ice:k==AshBow?Sun:k==Duelist?Rose:Mint;
        int cloth=k==Pike?Azure:k==AshBow?Bronze:k==Duelist?Wine:Sea;
        int x=s-2,y=31+s;
        Feet(7,4,Iron,Silver);
        Polygon(cloth,x-4,y-4,-19,8,-13,11,-16,4,x+3,13);
        Line(x-6,y-7,-16,10,bright);
        Plate(x,18+s,10,10,Deep,Iron,Silver);
        Rect(x-7,12,15,3,Bronze);Jewel(x+3,13,2,Gold,Sun);
        Plate(x-6,23+s,7,5,Iron,cloth,bright);
        if(k==AshBow)
        {
            Polygon(cloth,x-17,y+4,x-6,y+10,x+3,y+9,x+11,y+1,x-6,y-7);
            Line(x-13,y+4,x-2,y+9,Gold);
        }
        else
        {
            Plate(x+1,y,10,8,Deep,Iron,Silver);
            if(k==Pike)
            {
                Polygon(Azure,x+4,y+5,x-1,y+13,x-12,y+11,x-18,y+4,x-8,y+7,x-4,y+4);
                Line(x-13,y+9,x,y+12,Ice,2);Rect(x-3,y+6,7,3,Gold);
            }
            if(k==Duelist)
            {
                Polygon(Bone,x-6,y+3,x-11,y+13,x-1,y+6);
                Polygon(Bone,x+4,y+6,x+8,y+12,x+7,y+3);
                Polygon(Wine,x-6,y-4,-25,y,-19,y-4,-24,y-9,x-6,y-7);
            }
        }
        Rect(x-3,y-4,14,6,Ink);
        Rect(x,y-1,4,2,bright);Rect(x+7,y-1,3,2,bright);
        Line(x-4,y+3,x+10,y+2,k==AshBow?Gold:Silver,2);
        if(k==Jailer)for(int j=0;j<4;j++)Rect(x-2+4*j,y-6,2,8,Iron);
        int hand=pose==2?6:pose==3?17:12;
        Line(x+4,19,hand,18+s,Ink,6);
        switch(k)
        {
            case Pike:
                int h=pose==3?20:pose==2?39:32;
                Line(-16,Max(3,36+s-h),25,h,Bronze,4);
                Line(-16,Max(4,37+s-h),25,h,Gold);
                Polygon(Silver,20,h-4,29,h+(pose==3?0:5),21,h+4);
                Line(21,h,28,h+(pose==3?0:4),Ice,2);break;
            case AshBow:
                int a=pose==2?-4:hand-3;
                Line(hand,36,hand+7,20,Bronze,4);Line(hand+7,20,hand,5,Gold,3);
                Line(hand,36,a,20,Silver);Line(a,20,hand,5,Silver);
                Line(a,20,27,20,Sun,2);Jewel(26,20,3,Gold,Sun);break;
            case Duelist:
                Blade(-10,15,-24,pose==3?5:29);
                Blade(hand,18,pose==2?2:29,pose==3?12:37);break;
            case Jailer:
                for(int i=0;i<=4;i++)Ring(hand+i*(23-hand)/4,19+(pose==2?4:pose==3?0:-3)*i,2,i%2==0?Gold:Silver);
                int q=pose==2?37:pose==3?19:7;
                for(int i=-1;i<=1;i+=2)
                    Polygon(Silver,23,q+4*i,29,q+10*i,27,q);
                Plate(23,pose==2?37:pose==3?19:7,6,6,Deep,Iron,Mint);
                Jewel(23,pose==2?37:pose==3?19:7,3,Teal,Mint);break;
        }
        Plate(hand,18+s,4,4,Deep,cloth,bright);
        void Blade(int u,int v,int a,int b)
        {
            Line(u,v,a,b,Iron,5);Line(u,v+1,a,b+1,Silver,3);Line(u,v+2,a,b+2,Snow);
            Jewel(u,v,3,Wine,Rose);
        }
    }

    void Relic(CreatureKind k,int s)
    {
        int y=21+s*2,gem=k==Prism?Ice:k==Grimoire?Lilac:Sun;
        int spread=pose==3?5:pose==2?-3:0;
        for(int i=-1;i<=1;i+=2)
        {
            Line(i*6,y-7,i*12,6+s,Deep,3);
            Jewel(i*12,6+s,3,Gold,gem);
            Jewel(i*(21+spread),y+s*i,3,Plum,gem);
        }
        switch(k)
        {
            case Bell:
                Ring(0,y+17,4,Gold,2);
                Egg(0,y-11,5,6,Bronze);Egg(1,y-12,3,3,Sun);
                Plate(0,y+3,13,12,Bronze,Gold,Sun);
                Polygon(Bronze,-12,y+5,12,y+5,17,y-10,-17,y-10);
                Polygon(Gold,-10,y+6,7,y+6,11,y-8,-14,y-8);
                Rect(-18,y-10,37,4,Gold);Rect(-17,y-8,34,2,Sun);
                Rect(-12,y+6,25,2,Sun);Rect(-8,y-4,2,9,Sun);break;
            case Prism:
                Ring(0,y,16,Azure,2);Ring(0,y,19,Ice);
                for(int i=-1;i<=1;i+=2) Jewel(i*16,y+spread*i,4,Azure,Ice);
                Polygon(Sea,0,y+20,11,y,0,y-20,-11,y);
                Polygon(Azure,0,y+20,6,y,0,y-16,-8,y);
                Polygon(Ice,-1,y+18,-1,y-11,-8,y);break;
            case Grimoire:
                for(int i=-1;i<=1;i+=2)
                {
                    int t=i*(17+spread);
                    Polygon(Plum,0,y+9,t,y+15,t,y-10,0,y-15);
                    Polygon(Bone,0,y+9,t-i*2,y+13,t-i*2,y-8,0,y-12);
                    Line(i*2,y+9,t-i*2,y+13,Snow,2);
                    for(int j=-2;j<=2;j++)Line(i*4,y+3*j,t-i*4,y+3*j+2,Bronze);
                    Jewel(t,y-8,2,Gold,Sun);
                }
                Rect(-1,y-10,3,20,Gold);Line(2,y-9,6,y-18,Rose,3);break;
            case Firepot:
                Ring(0,y+14,6,Gold,2);
                Plate(0,y,14,14,Wine,Rose,Sun);
                Egg(0,y,10,10,Gold);Egg(0,y,6,9,Sun);
                for(int i=-1;i<=1;i+=2)Line(i*8,y+11,i*9,y-10,Bronze,3);
                for(int i=-1;i<=1;i+=2){Rect(-11,y+i*12,23,4,Bronze);Rect(-10,y+i*12+2,21,1,Gold);}
                break;
        }
        Egg(2,y,7,5,Ink);Egg(3,y,4,3,gem);Rect(4,y-2,2,5,Ink);Pixel(2,y+1,Snow);
    }

    void Beetle(CreatureKind k,int s)
    {
        bool bug=k==Scarab;
        int y=(bug?16:21)+s,c=bug?Azure:Teal,b=bug?Sun:Mint;
        for(int side=-1;side<=1;side+=2)
        {
            for(int i=0;i<3;i++)
            {
                int x=side*(10+6*i);
                Line(0,y-4,x,10+s-i,Sea,4);Line(x,10+s-i,x+side*4,1,Iron,3);
            }
            int z=side*(pose==3?28:pose==2?13:22);
            Polygon(Sea,0,y+2,z,y+21,z-3*side,y,2*side,y-5);
            Polygon(c,0,y+2,z,y+21,z-6*side,y+3);
            Line(side*4,y+3,z,y+21,b,2);
            if(bug)Jewel(z*2/3,y+10,3,Gold,Sun);
        }
        Plate(-4,y,bug?16:10,11,Sea,c,b);
        if(bug)
        {
            for(int i=0;i<3;i++)Line(-15+i*5,y+5,-12+i*5,y-6,Gold,2);
            Polygon(Gold,13,y+3,25,y+13,25,y+5,18,y-1);
        }
        int a=bug?10:4,h=bug?y:y+7;
        Plate(a,h,10,8,Deep,c,b);
        for(int i=-1;i<=1;i+=2)
        {
            Line(a+4*i,h+6,a+10*i,h+15,Gold,2);
            Egg(a+2+5*i,h,3,3,Ink);Rect(a+1+5*i,h,4,2,b);
            if(!bug)
            {
                int t=i*(pose==3?29:22);
                Line(0,y-5,t/2,y-12,Sea,5);
                Polygon(Snow,t/2,y-14,t,pose==3?y:y+11,t/2+6*i,y-6);
            }
        }
    }

    void Sovereign(CreatureKind k,int s)
    {
        int y=55+s*2;
        int glow=k==BriarKing?Mint:k==MoonMoth?Ice:k==Clock?Sun:k==Forge?Rose:Lilac;
        int cloth=k==BriarKing?Teal:k==MoonMoth?Azure:k==Clock?Bronze:k==Forge?Wine:Plum;
        int dark=k==BriarKing?Sea:k==Forge?0x592333:Deep;
        int open=pose==3?5:pose==2?-6:0;
        if(k==MoonMoth)
        {
            for(int i=-1;i<=1;i+=2)
            {
                int x=i*(46+open);
                Polygon(Plum,0,y-16,x/2,y+20,x,y+24,x-5*i,y-7,x/2,y-17,x-2*i,9,0,18);
                Polygon(Azure,0,y-15,x-2*i,y+22,x-9*i,y-5,0,y-20);
                Line(0,y-16,x-2*i,y+22,Ice,3);
                Line(x/2,y-15,x-4*i,13,Lilac,3);
                for(int j=0;j<3;j++)Line(0,y-17,x-i*(3+2*j),y+18-j*9,Sea,2);
                Plate(x*2/3,y+3,8,10,Plum,Deep,Lilac);
                Jewel(x*2/3,y+3,5,Azure,Ice);
                Jewel(x*3/4,20,4,Plum,Lilac);
            }
        }
        if(k==Eclipse || k==Clock)
        {
            Ring(0,y-4,34,cloth,3); Ring(0,y-4,31,Gold);Ring(0,y-4,37,glow);
            for(int i=0;i<12;i++)
            {
                float a=i*PI/6+s*.08f;
                int u=RoundToInt(Cos(a)*34),v=y-4+RoundToInt(Sin(a)*34);
                Jewel(u,v,i%3==0?5:3,Gold,glow);
            }
            if(k==Clock)
            {
                Line(0,y-4,-26,y+10,Gold,4);Line(0,y-4,17,y+21,Sun,3);
                Line(0,y-4,-26,y+10,Snow);
            }
        }
        if(k!=Eclipse && k!=MoonMoth)Feet(15,8,Iron,Gold);
        if(k==Forge)
        {
            for(int i=-1;i<=1;i+=2)
            {
                Rect(i*22-6,39,12,33,Iron);
                Rect(i*22-8,65,16,7,Bronze);
                for(int j=0;j<3;j++)
                    Polygon(j==1?Sun:Red,i*22-5+j*3,72,i*22-3+j*4,81+j*3+s*2,i*22+j*4,72);
            }
            Plate(0,32+s,26,23,Deep,Iron,Silver);
            for(int j=0;j<4;j++){Rect(-14,21+j*5+s,29,4,Ink);Rect(-11,22+j*5+s,22,2,j%2==0?Gold:Rose);}
        }
        else
        {
            int hem=k==Eclipse?36:26;
            Polygon(dark,-14,y-3,14,y-3,hem,5,-hem,5);
            for(int i=-2;i<=2;i++)
            {
                Polygon(cloth,i*7,y-10,i*hem/2-7,11,i*hem/2,5+Abs(i)*3,i*hem/2+5,13);
                Line(i*7,y-10,i*hem/2,9+Abs(i)*3,dark,2);
                Jewel(i*hem/2,10+Abs(i)*3,3,Gold,glow);
            }
            Plate(0,37+s,17,15,dark,cloth,glow);
            for(int i=-1;i<=1;i+=2)Line(0,29+s,16*i,44+s,Gold,3);
            Jewel(0,31+s,6,cloth,glow);
        }
        for(int i=-1;i<=1;i+=2)
        {
            int x=i*(28+open);
            Line(i*14,42+s,x,27+s,Ink,13);
            Line(i*14,42+s,x,27+s,cloth,8);
            Plate(i*19,42+s,k==Forge?14:10,9,dark,cloth,Gold);
            Line(i*12,44+s,i*24,37+s,Gold,2);
            Plate(x,26+s,8,8,Deep,Iron,Silver);
            if(k==BriarKing)
            {
                for(int j=0;j<3;j++)
                {
                    Polygon(Teal,16*i,43, i*(27+j*5),60-j*8,24*i,38);
                    Line(20*i,43,i*(27+j*5),60-j*8,Mint);
                }
                Line(i*7,y+7,i*23,y+20,Bronze,6);
                Line(i*23,y+20,i*26,y+31,Gold,4);
                Line(i*17,y+15,i*14,y+30,Gold,4);
                Line(i*22,y+20,i*34,y+25,Gold,4);
                Line(i*7,y+9,i*23,y+22,Sun,2);
            }
            if(k==MoonMoth)Line(i*6,y+8,i*17,y+25,Ice,3);
            if(k==Eclipse)
            {
                int z=47+s*3;
                Ring(x,z,9,Lilac);Jewel(x,z,6,Plum,glow);
                Line(x,33+s,x,z-6,Lilac);
            }
        }
        Plate(0,y,15,14,dark,k==BriarKing?Bone:cloth,glow);
        if(k==Eclipse || k==BriarKing)
        {
            for(int j=-2;j<=2;j++)
                Polygon(Gold,j*6-5,y+9,j*7,y+26-Abs(j)*3,j*6+5,y+9);
            Rect(-14,y+9,29,4,Bronze);Rect(-14,y+12,29,2,Sun);
            Jewel(0,y+14,5,cloth,glow);
        }
        if(k==Clock)
        {
            Rect(-11,y+10,22,14,Ink);Rect(-9,y+10,6,13,Iron);
            Rect(-12,y+12,25,4,Gold);Rect(-18,y+8,36,4,Deep);
            Ring(9,y+3,6,Gold,2);
        }
        Polygon(Ink,-13,y+5,0,y+1,14,y+5,10,y-6,1,y-13,-10,y-6);
        for(int i=-1;i<=1;i+=2)
        {
            Line(4*i,y-2,10*i,y,glow,3);Rect(6*i,y-2,2,2,Snow);
            Line(11*i,y-4,6*i,y-13,k==BriarKing?Bone:Gold,2);
        }
        Jewel(0,y+4,3,Gold,glow);
        if(k==BriarKing)Polygon(Bone,-3,y-2,0,y-15,4,y-2);
        if(k==Eclipse)
        {
            Egg(0,y-2,12,11,Ink);Ring(0,y-2,8,Lilac);
            Egg(-3,y,7,7,Plum);Egg(-1,y+1,7,7,Ink);Jewel(3,y-3,3,Lilac,Snow);
            for(int i=-2;i<=2;i++)Jewel(i*14,3+Abs(i)+s,2,Plum,Lilac);
            Polygon(Deep,-16,45,0,35,17,45,0,11);
            Line(0,14,0,34,Gold,2);Jewel(0,32,5,Lilac,Snow);
        }
        if(k==MoonMoth)
        {
            for(int i=-1;i<=1;i+=2)
            {
                Plate(i*8,y,7,9,Plum,Azure,Ice);
                Egg(i*8,y,4,6,Ink);Egg(i*9,y+2,2,3,Ice);
                Polygon(Ice,i*6,14,i*12,1+s,i*17,19);
            }
            Polygon(Lilac,-3,y-4,0,y-13,4,y-4);
        }
        if(k==Clock)
        {
            Ring(8,y,6,Gold,2);Rect(15,y-7,1,8,Gold);Jewel(15,y-9,2,Gold,Sun);
            Polygon(Silver,-9,y-6,0,y-22,9,y-6,0,y-9);
            Line(0,y-9,0,y-18,Snow,2);
        }
        if(k==Forge)
        {
            Rect(-14,y,29,5,Deep);Rect(-11,y+1,23,2,Sun);
            for(int i=-2;i<=2;i++)Rect(i*4-1,y-10,3,8,Iron);
            int x=35+open,h=pose==2?72:pose==3?13:50;
            Line(23,20+s,x,h,Bronze,6);Line(23,20+s,x,h,Gold,2);
            Rect(x-13,h-10,27,20,Ink);Rect(x-12,h-8,25,17,Iron);
            Rect(x-12,h+6,25,3,Silver);Rect(x-10,h-9,21,3,Red);
            Jewel(x,h,7,Red,Sun);
        }
        if(k==Clock)
        {
            int x=28+open;
            Line(x,26+s,49,pose==3?17:63,Gold,5);Line(x,26+s,49,pose==3?17:63,Snow,2);
            Ring(x,26+s,7,Gold,2);
        }
    }
}
