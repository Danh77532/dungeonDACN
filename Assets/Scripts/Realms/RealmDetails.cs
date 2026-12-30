using UnityEngine;
using static UnityEngine.Mathf;
using static RealmLayout;

internal sealed partial class RealmArt
{
    readonly SpriteRenderer[] wards=new SpriteRenderer[4], sigils=new SpriteRenderer[4], auras=new SpriteRenderer[4];
    readonly SpriteRenderer[] shards=new SpriteRenderer[26];
    readonly System.Collections.Generic.List<(SpriteRenderer sr,float rest)> flags=new();
    Vector2 burstPoint;
    float burstTime=-4;

    void Supports()
    {
        foreach(var (a,b,y,deck) in map.spans)
        {
            if(deck && !capture) Rails(a,b,y);
        }
        Stations();
    }

    void Rails(int a,int b,int y)
    {
            int l=a*16,r=b*16,v=y*16;
            if(id==0 || id==3)
            {
                // Sagging handrails are behind the player and follow each span.
                for(int j=l+3;j<r-3;j++)
                {
                    float t=(float)(j-l)/(r-l);
                    int height=v+19-RoundToInt(11*Sin(t*PI));
                    Box(j,height,1,2,C(0x4a2530));
                    Dot(j,height+1,C(0xb46c43));
                    if((j-l)%13==4) Box(j,v,2,height-v,C(0x6e3c30));
                }
                for(int k=l+4;k<r;k+=r-l-9)
                {
                    Box(k-2,v,5,22,C(0x3a1e2c)); Box(k,v,1,22,C(0x975039));
                    Box(k-3,v+17,7,4,C(0xc28245));
                    if(id==3){Box(k-3,v+21,7,8,C(0x9d2330)); Box(k-1,v+22,3,5,C(0xffb35f));}
                }
            }
            if(id==1 || id==2 || id==4)
            {
                if(y>2 && a%3!=0)
                {
                    Chain(l+5,v,Min(v+120,382));
                    Chain(r-6,v,Min(v+120,382));
                    Box(l-5,v+114,r-l+10,7,C(0x1e172b));
                    for(int j=l;j<r;j+=9) Box(j,v+115,3,2,C(0x714456));
                }
                if(id==4 || id==1)
                    for(int j=0;j<r-l;j++)
                    {
                        int h=Max(0,16-Min(j,r-l-j));
                        Box(l+j,v-h-7,1,h,C(id==4?0x4c1c36:0x2e508e));
                        Dot(l+j,v-h-7,C(accent,-36));
                    }
            }
    }

    void Stations()
    {
        // A roofed rest station with map-specific lamps, an anvil and supplies.
        foreach(int x in new[]{73*P,134*P})
        {
            for(int i=-49;i<=49;i++)
            {
                int h=62+(49-Abs(i))/2;
                Box(x+i,0,1,h-6,C(0x171126,0,188));
                Box(x+i,h-11,1,10,C(0x3a2034));
                Box(x+i,h-5,1,5,C(id==1?0x376593:id==0?0x327061:0xa64034,(i%8)*2));
                Dot(x+i,h,C(0xffbf67));
            }
            for(int s=-1;s<=1;s+=2)
            {
                int u=x+s*35;
                Box(u-4,0,9,61,C(0x31192b));Box(u,1,2,59,C(0x884836));
                for(int k=5;k<61;k+=23) Box(u-5,k,11,3,C(0xcd8348));
                Box(u-10*s-1,41,2,20,C(0x8b4838));
                Oval(u-10*s,37,5,8,C(0xf68c42));
                Box(u-10*s-2,32,4,11,C(0xffef93));
                Light(u-10*s,39,0xff9a46,1.28f);
            }
            Ring(x,51,13,0x5099a7,2,4);
            Box(x-2,43,5,17,C(0x8bfffd));Box(x-8,49,17,5,C(0x8bfffd));
            Light(x,51,0x56e4ff,1.8f);
            for(int i=0;i<3;i++) Crate(x-58+i%2*14,i/2*14);
            CutPiece("Station",x/P,0);
        }
    }

    void Crate(int x,int y)
    {
        Box(x,y,14,14,C(0x301a22)); Box(x+1,y+1,12,12,C(0x6e3b28));
        for(int i=2;i<14;i+=4) Box(x+i,y+1,1,11,C(0x321926));
        Line(x+1,y+1,x+11,y+11,C(0xab6332),2);
        Box(x+1,y+12,12,2,C(0xdc944c));
    }

    void Weather(int l,int r,int y,int rock)
    {
        for(int x=l+3;x<r-6;x+=R(7,24))
        {
            int b=y-R(14,95);
            for(int j=0;j<12;j++)
                Box(x+R(-2,4),b+R(-4,5),R(1,5),R(1,3),C(rock,R(-27,7)));
        }
        for(int x=l;x<r;x++)
        {
            int depth=Min(78,Min(x-l,r-x)*2);
            int bottom=y-42-depth+R(-6,8);
            Box(x,-Y,1,bottom+Y,C(0x0c0d1d,R(-2,2)));
            for(int j=0;j<9;j++) Box(x,bottom+R(-3,22),1,R(1,6),C(0x121223,R(-5,4)));
        }
        for(int x=l+13;x<r-13;x+=R(34,71))
        {
            int a=x;
            for(int j=0;j<R(12,47);j++)
            {
                a+=R(-1,2);
                Dot(a,y-12-j,C(0x110d21));
                if(id==2 && j%5<3) Dot(a+1,y-12-j,C(0xe55327));
            }
            if(id==0)
            {
                for(int j=0;j<8;j++)
                {
                    int u=x+R(-11,12);
                    for(int b=0;b<16;b++) Line(u,y,u+(b-8)*2,y+R(3,16)-Abs(b-8),C(0x226e50,R(-18,15)));
                }
                for(int j=0;j<8;j++) Oval(x+R(-10,9),y+R(2,12),1,1,C(R(0,2)==0?0xffb63d:0xe76d73));
            }
        }
        foreach(int s in new[]{1,-1})
        {
            int x=s>0?l:r-1;
            for(int j=11;j<87;j+=9)
            {
                int w=R(3,8);
                Box(s>0?x:x-w+1,y-j-8,w,8,C(rock,R(-23,9)));
                Box(x,y-j-6,1,6,C(rock,21-j/2));
            }
        }
    }

    void Planks(int l,int r,int y)
    {
        Box(l,y-11,r-l,6,C(0x251329));
        if(id==0)
        {
            for(int x=l+2;x<r;x++)
            {
                int h=R(2,6)+(int)(3*Sin(x*.23f));
                Box(x,y-8-h,1,h,C(0x468e52,R(-19,12)));
                if(x%13==0) Box(x,y-17,1,10,C(0x7ca651));
            }
        }
        if(id==1)
            for(int x=l+2;x<r-2;x+=5)
            {
                int h=R(5,20);
                for(int j=0;j<h;j++) Box(x,y-7-j,(h-j)/5+1,1,C(0x75dbff,-j*4));
            }
        if(id==2)
            for(int x=l;x<r-5;x+=7) Line(x,y-10,x+4,y-6,C(0xd88d3e),2);
        if(id==3 || id==4)
        {
            Box(l,y-10,r-l,2,C(0xac333b));
            for(int x=l+7;x<r;x+=14) Box(x,y-10,2,3,C(0xffc56a));
        }
    }

    void DressRoute()
    {
        foreach(int gx in new[]{48,68,138,162})
        {
            int x=gx*16;
            for(int s=-1;s<=1;s+=2)
            {
                int u=x+s*19;
                Column(u,-2,149);
                Box(u-10,25,20,87,C(id==0?0x134a43:id==1?0x233e75:0x691731));
                for(int j=0;j<11;j++) Box(u-j,15+j,1+2*j,1,C(0xb66543));
                Ring(u,63,8,0xffba58,1,4);
                Box(u,43,1,41,C(0xe4a857));
                Box(u-13,114,26,6,C(0xb47151));
                for(int j=0;j<5;j++) Box(u-8+j,119+j*4,17-j*2,4,C(0x382338));
            }
            Box(x-38,102,76,11,C(0x251726)); Box(x-38,111,76,2,C(0xca9049));
            Ring(x,107,11,0xffcf72,2,4);
            CutPiece("Gate",gx,0);
        }
        // Small waystones mark approach to each lock. Arrows are drawn in pixels.
        foreach(int a in new[]{1,46,81,131})
        {
            int x=a*16;
            Box(x-2,0,5,26,C(0x382439)); Box(x,0,1,24,C(0xa26039));
            Box(x-10,15,21,13,C(0x2d1a29)); Box(x-9,16,19,11,C(0x69372d));
            Box(x-9,26,19,2,C(0xc88346)); Box(x-6,21,12,2,C(0xffdc76));
            Line(x+2,18,x+6,22,C(0xffdc76),2); Line(x+2,25,x+6,21,C(0xffdc76),2);
            CutPiece("Sign",a,0);
        }
        foreach(var p in map.seals)
        {
            int x=RoundToInt(p.x*16),y=RoundToInt((p.y-1.2f)*16);
            Box(x-11,y,23,3,C(0x4e2945)); Box(x-8,y+3,17,3,C(0xb05d30));
            Box(x-8,y+5,17,1,C(0xffcf56));
            CutPiece("Seal",RoundToInt(p.x),RoundToInt(p.y-1.2f));
        }
    }

    void Symbols()
    {
        var lockSprite=Cut(14,384,(x,y)=>{
            if(y%24<2)return C(0xffb64e);
            if(x==0 || x==13)return C(0xc24235);
            if(x%5==1)return C(0xff7242);
            return C(0x3b1330,0,199);
        });
        var diamond=Cut(23,31,(x,y)=>{
            float d=Abs(x-11)+Abs(y-15)*.69f;
            if(d>11)return default;
            return C(d>9 ? 0xffe798 : d>6 ? 0x884121 : d>4 ? 0xffb42e : 0xffffbd);
        });
        var cloth=Cut(19,44,(x,y)=>{
            if(y<Abs(x-9)) return default;
            if(y==Abs(x-9)+2 || x==1 || x==17) return C(0xf4ae55);
            if(Abs(x-9)+Abs(y-24)==6)return C(0xffdc83);
            return C(id==0?0x187057:id==1?0x2655a3:0x9b2338,(int)(13*Sin(x*.58f)));
        });
        for(int i=0;i<4;i++)
        {
            float gx=map.doorX[i];
            wards[i]=Show("Cửa phong ấn",lockSprite,gx,baked ? baked.gates[i].transform.position.y+12 : 12,4);
            var p=map.seals[i];
            sigils[i]=Show("Ấn mặt trời",diamond,p.x,p.y,4);
            auras[i]=Show("Quầng ấn",bloom,p.x,p.y,3);
            auras[i].color=C(0xffa923);
        }
        foreach(float gate in map.doorX)
        foreach(float x in new[]{gate-1,gate+1})
        {
            var flag=Show("Cờ hiệu",cloth,x,4.9f,-3);
            flags.Add((flag,x));
        }
        var particle=Cut(3,3,(x,y)=>C(0xffed8f));
        for(int j=0;j<shards.Length;j++) shards[j]=Show("Mảnh ấn",particle,0,0,8);
    }

    public void Burst(Vector2 position){burstTime=Time.time;burstPoint=position;}

    void AnimateSymbols(float t,bool[] locked,int bits)
    {
        foreach(var (flag,x) in flags)
        {
            flag.flipX=x%3==0;
            float v=Sin(t*3+x);
            flag.transform.position=new Vector3(x+v*.11f,4.9f);
            flag.transform.rotation=Quaternion.Euler(0,0,v*5);
        }
        for(int i=0;i<4;i++)
        {
            wards[i].enabled=locked[i];
            sigils[i].enabled=auras[i].enabled=(bits&(1<<i))==0;
            var p=map.seals[i];
            sigils[i].transform.position=new Vector3(p.x,p.y+.14f*Sin(t*3+i));
            auras[i].transform.localScale=Vector3.one*(1.1f+.22f*Sin(t*4+i));
        }
        float age=t-burstTime;
        for(int j=0;j<shards.Length;j++)
        {
            var s=shards[j];
            s.enabled=age>=0 && age<.65f;
            if(!s.enabled)continue;
            float a=j*2.4f,d=(j%4+2)*age;
            s.transform.position=burstPoint+new Vector2(Cos(a)*d,Sin(a)*d+age*2-age*age*3);
            s.transform.localScale=Vector3.one*(1-age/.65f);
        }
    }
}
