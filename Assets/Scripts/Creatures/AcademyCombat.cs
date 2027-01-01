using UnityEngine;
using static CreatureKind;
using static UnityEngine.Mathf;

// Dung chung vong doi, mau, luot ne va thoi gian hoi cua CreatureEnemy.
public sealed partial class CreatureEnemy
{
    enum Skill { Thrust, Arrows, Toll, Runes, Blades, Hook, Bomb, Charge, Fan, Ray,
                 Roots, Dust, Rain, Wings, Hammer, Coals, Quake, Hands, Chimes, Stars, EclipseWall, Chains }
    Skill skill;
    Vector2 rayEnd;
    int beats;
    float interval;
    bool furious;

    Skill SelectSkill() => kind switch
    {
        Pike=>Skill.Thrust, AshBow=>Skill.Arrows, Bell=>Skill.Toll, Grimoire=>Skill.Runes,
        Duelist=>Skill.Blades, Jailer=>Skill.Hook, Firepot=>Skill.Bomb, Mantis=>Skill.Charge,
        Scarab=>Skill.Fan, Prism=>Skill.Ray,
        BriarKing=>pattern==0?Skill.Charge:pattern==1?Skill.Roots:Skill.Toll,
        MoonMoth=>pattern==0?Skill.Dust:pattern==1?Skill.Rain:Skill.Wings,
        Forge=>pattern==0?Skill.Hammer:pattern==1?Skill.Coals:Skill.Quake,
        Clock=>pattern==0?Skill.Hands:pattern==1?Skill.Charge:Skill.Chimes,
        Eclipse=>pattern==0?Skill.Stars:pattern==1?Skill.EclipseWall:Skill.Chains,
        _=>Skill.Thrust
    };

    void WarnAcademy()
    {
        skill=SelectSkill();
        furious=Enraged;
        (beats,interval)=skill switch
        {
            Skill.Arrows=>(2,.33f), Skill.Blades=>(2,.46f), Skill.Runes=>(2,.38f),
            Skill.Roots=>(furious?5:3,.22f), Skill.Dust=>(2,.54f),
            Skill.Rain=>(furious?5:3,.16f), Skill.Wings=>(furious?4:3,.35f),
            Skill.Hammer=>(furious?4:3,.32f), Skill.Coals=>(3,.21f), Skill.Quake=>(2,.86f),
            Skill.Hands=>(furious?3:2,.78f), Skill.Chimes=>(3,.75f),
            Skill.Stars=>(furious?3:2,.64f), Skill.EclipseWall=>(furious?5:3,.27f),
            Skill.Chains=>(2,.72f), _=>(1,0f)
        };
        // Khoa huong khi bao don. Khong bam theo nguoi choi sau khi da canh bao.
        Vector2 d=aim-origin;
        rayEnd=origin+(d.sqrMagnitude<.001f?Forward:d.normalized)*reach;
        switch(skill)
        {
            case Skill.Charge: case Skill.Thrust: case Skill.Blades:
                Guide(origin,origin+Forward*reach,castTime);break;
            case Skill.Toll: case Skill.Quake:
                CreatureEffect.Mark(art,Feet+Vector2.up*.09f,reach,Signal,castTime);break;
            case Skill.Hook: case Skill.Ray: case Skill.Hands: case Skill.Chains:
                Guide(origin,rayEnd,castTime);break;
            case Skill.Runes: case Skill.Roots: case Skill.Chimes: case Skill.Hammer: case Skill.EclipseWall:
                for(int i=0;i<(skill==Skill.Chimes?1:beats);i++)
                    CreatureEffect.Mark(art,Pillar(i),.7f,Signal,castTime+interval*i);
                break;
            case Skill.Bomb: case Skill.Rain: case Skill.Coals:
                for(int i=0;i<beats;i++)CreatureEffect.Mark(art,BombSite(i),1.08f,Signal,castTime+i*interval);
                break;
            default: Guide(origin,aim,castTime);break;
        }
    }

    void Guide(Vector2 a,Vector2 b,float seconds) => CreatureEffect.Line(art,a,b,Signal,.07f,seconds);
    Vector2 Pillar(int index)
    {
        int side=index%2==0?-1:1;
        float offset=skill switch
        {
            Skill.Hammer=>(index+1)*Min(2f,reach/beats)*facing+origin.x-aim.x,
            Skill.Runes=>index*2.15f*facing,
            Skill.Chimes=>0,
            Skill.EclipseWall=>side*((index+1)/2)*2.8f,
            _=>side*((index+1)/2)*1.55f
        };
        return Landing(aim.x+offset);
    }

    Vector2 BombSite(int i)
    {
        float x=skill==Skill.Coals?origin.x+facing*(i+1)*reach/3:aim.x+(i%2==0?-1:1)*((i+1)/2)*2.15f;
        return Landing(x);
    }

    void StartAcademy()
    {
        until=Time.time+(skill==Skill.Charge?reach/Max(1,attackSpeed):.38f+(beats-1)*interval);
    }

    // Sat thuong chi nam tren doan sang, bi chan boi tuong va co the luot ne.
    void Beam(Vector2 a,Vector2 b,float width,float push)
    {
        Vector2 delta=b-a;
        var wall=Physics2D.Raycast(a,delta.normalized,delta.magnitude,Ground);
        if(wall.collider && !wall.collider.usedByEffector && !wall.collider.isTrigger)b=wall.point;
        CreatureEffect.Line(art,a,b,Signal,width,.22f);
        CreatureEffect.Line(art,a,b,Color.white,width*.28f,.14f);
        delta=b-a;
        Vector2 near=a+delta*Clamp01(Vector2.Dot(Target-a,delta)/Max(.0001f,delta.sqrMagnitude));
        if((playerBox.ClosestPoint(near)-near).sqrMagnitude<=width*width*.25f && !Blocked(Center,Target-Center))
            Hurt(damage,push,4);
    }

    void FireShot(Vector2 from,Vector2 dir,CreatureFx icon,float radius,CreatureEffect.Volley volley=null)
    {
        CreatureEffect.Shot(art,icon,from,dir.normalized*attackSpeed,victim,damage,radius,reach/Max(1,attackSpeed),volley);
    }

    void Waves()
    {
        for(int s=-1;s<=1;s+=2)
            FireShot(Feet+Vector2.up*.39f,Vector2.right*s,CreatureFx.Ember,.33f);
        CreatureEffect.Flash(art,Feet,Signal,2,CreatureFx.Ring);
    }

    void TickAcademy()
    {
        float now=Time.time;
        if(skill==Skill.Charge)
        {
            if(box.Distance(playerBox).distance<.25f && !Blocked(Center,Target-Center))
            {
                Hurt(damage,8,5);
                until=now; Walk(0);return;
            }
            if(!grounded || !Safe(attackSpeed)){Walk(0);until=now;return;}
            Walk(attackSpeed);
            if(now>=pulse)
            {
                CreatureEffect.Flash(art,Center-Forward*Radius,Signal,.87f,CreatureFx.Crescent,.2f);
                pulse=now+.09f;
            }
            return;
        }
        if(now<pulse || shots>=beats)return;
        int i=shots++;
        pulse=now+interval;
        var dir=(aim-origin).normalized;
        if(dir.sqrMagnitude<.01f)dir=Forward;
        switch(skill)
        {
            case Skill.Thrust:
                Beam(Center,Center+Forward*reach,.32f,6);break;
            case Skill.Arrows: case Skill.Wings:
                FireShot(Center+Vector2.up*(i%2==0?-.23f:.42f),dir,
                    skill==Skill.Arrows?CreatureFx.Feather:CreatureFx.Crescent,skill==Skill.Arrows?.19f:.38f);
                break;
            case Skill.Toll: case Skill.Quake: Waves();break;
            case Skill.Blades:
                var end=Center+Forward*reach*(i==0?1:-1);
                Beam(Center,end,.82f,4);
                CreatureEffect.Flash(art,(Center+end)*.5f,Signal,1.5f,CreatureFx.Crescent);
                if(i==0)Guide(Center,Center-Forward*reach,interval);
                break;
            case Skill.Hook: case Skill.Chains:
                if(i==0)
                {
                    Beam(origin,rayEnd,.37f,-8);
                    CreatureEffect.Flash(art,aim,Signal,1,CreatureFx.Ring);
                    if(beats>1)CreatureEffect.Mark(art,Feet,reach,Signal,interval);
                }
                else Waves();
                break;
            case Skill.Ray: case Skill.Hands:
                Beam(origin,rayEnd,.38f,5);
                if(shots<beats)
                {
                    rayEnd=origin+(Target-origin).normalized*reach;
                    Guide(origin,rayEnd,interval);
                }
                break;
            case Skill.Runes: case Skill.Roots: case Skill.Hammer: case Skill.Chimes: case Skill.EclipseWall:
                var p=Pillar(i);
                Beam(p,p+Vector2.up*(skill==Skill.EclipseWall?4:skill==Skill.Hammer?1.45f:2.4f),1.32f,5);
                CreatureEffect.Flash(art,p,Signal,1.5f,CreatureFx.Ring);
                if(skill==Skill.Chimes && shots<beats)
                {
                    aim=Target;
                    CreatureEffect.Mark(art,Pillar(shots),.7f,Signal,interval);
                }
                break;
            case Skill.Bomb: case Skill.Rain: case Skill.Coals:
                CreatureEffect.Lob(art,victim,Muzzle(),BombSite(i),.87f,skill==Skill.Rain?4:1.7f,damage,false,1.08f);
                break;
            case Skill.Fan: case Skill.Dust: case Skill.Stars:
                bool ring=skill==Skill.Stars;
                int count=ring?(furious?14:10):furious?7:5;
                float degrees=ring?360f/count:14;
                var volley=new CreatureEffect.Volley();
                for(int j=0;j<count;j++)
                {
                    float angle=(j-count/2+i%2*.5f)*degrees;
                    FireShot(Center,Quaternion.Euler(0,0,angle)*dir,ring?CreatureFx.Bolt:CreatureFx.Feather,.23f,volley);
                }
                break;
        }
    }
}
