using System;
using System.Collections.Generic;
using UnityEngine;

// World units. A span's y is the exact top of its collider. Each 48-unit
// expedition connects two flat thresholds. Either of its two seals opens the lock.
internal sealed class RealmLayout
{
    public const int Width=168, Exit=164;
    public static readonly int[] Gates={48,138}, Ends={68,162};
    public static readonly string[] Scenes={
        "Map_01_Moonwood","Map_02_Geode","Map_03_Foundry","Map_04_SkyTemple","Map_05_Eclipse"
    };
    public static readonly string[] Titles={
        "RỪNG TRĂNG BẠC","HANG THỦY TINH","LÒ RÈN DUNG NHAM","ĐỀN TRÊN MÂY","THÁNH ĐƯỜNG NHẬT THỰC"
    };
    public static readonly string[,] Wings={
        {"Rễ cổ thụ","Tán cây treo"},{"Giếng lam ngọc","Mỏ pha lê"},
        {"Đường ống áp suất","Dây chuyền đúc"},{"Bậc thang gió","Tháp chuông"},
        {"Hành lang sám hối","Hầm thánh tích"}
    };
    public enum Device { Vent, Lightning, Crumble, Ferry, Spring }
    public readonly List<(int left,int right,int y,bool deck)> spans=new();
    public readonly List<(int x,int y)> spikes=new(), chests=new(), swings=new();
    public readonly List<(int left,int right,int y,bool archer)> patrols=new();
    public readonly List<(Device type,float x,float y,int size)> devices=new();
    public readonly List<Vector2> seals=new();
    public readonly int id, seed;
    public readonly int[] order;
    int offset, variation;

    void Rock(int a,int b,int y=0) => spans.Add((offset+a,offset+b,y,false));
    void Deck(int a,int b,int y) => spans.Add((offset+a,offset+b,y,true));
    void Guard(int a,int b,int y,bool bow=false) => patrols.Add((offset+a,offset+b,y,bow));
    void Spike(int x,int y) => spikes.Add((offset+x,y));
    void Swing(int x,int y) => swings.Add((offset+x,y));
    void Loot(int x,int y) => chests.Add((offset+x,y));
    void Seal(int x,int y) => seals.Add(new Vector2(offset+x,y+1.2f));
    void Trap(Device type,int x,int y,int n=3) => devices.Add((type,offset+x,y,n));

    public readonly float[] doorX={Gates[0],Ends[0],Gates[1],Ends[1]};
    public Vector2 portal=new(Exit,0);
    public Vector2[] stations={new(73,0),new(134,0),new(Exit,0)};
    public RealmLayout(int id,int seed,int bakedWing=-1)
    {
        this.id=id; this.seed=seed;
        if(bakedWing>=0){ order=new[]{bakedWing,1-bakedWing}; return; }
        var rng=new System.Random(seed ^ (id*3361));
        order=rng.Next(2)==0 ? new[]{0,1} : new[]{1,0};
        for(int wing=0;wing<2;wing++)
        {
            offset=wing*80;
            variation=rng.Next(-1,2);
            switch(id*2+order[wing])
            {
                case 0: Hollow(); break;
                case 1: Canopy(); break;
                case 2: Well(); break;
                case 3: Mine(); break;
                case 4: Boiler(); break;
                case 5: Foundry(); break;
                case 6: SkySteps(); break;
                case 7: Belfry(); break;
                case 8: Procession(); break;
                case 9: Crypt(); break;
            }
        }
        offset=0;
        Rock(48,80); Rock(128,Width);
        // Battlefields have flanking decks and an exposed centre. The last boss
        // needs an unobstructed landing lane for his leap and spinning attacks.
        for(int i=0;i<2;i++)
        {
            int a=Gates[i], b=Ends[i];
            if(id==4 && i==1) continue;
            Deck(a+2,a+7,3); Deck(b-7,b-2,3);
            if(id==1 || id==3) Deck(a+8,b-8,6);
            if(id==2) Trap(Device.Vent,a+9,0,2);
            if(id==3 || id==4) Trap(Device.Lightning,a+9,0,3);
        }
    }

    void Hollow()
    {
        Rock(0,10); Deck(10,15,0); Rock(15,23,-7); Rock(23,30,-5);
        Rock(30,36,-7); Rock(36,42,-4); Rock(42,48);
        // Drop through the bridge into a grotto, or take the canopy and return
        // via the stone steps at the far end.
        Rock(10,15,-6); Deck(10,14,-3); Deck(15,20,2);
        Deck(6,10,3); Deck(11,15,6); Deck(17,22,9); Deck(24,30,11);
        Deck(31,36,8); Deck(37,41,5); Deck(31,35,1); Deck(36,40,-1);
        Deck(26+variation,30+variation,4); Deck(22,26,-1);
        Seal(27,11); Seal(33,-7); Loot(19,-7); Loot(39,5);
        Guard(16,21,-7); Guard(24,29,11,true); Guard(16,19,2);
        Spike(25,-5); Spike(26,-5); Swing(38,-4);
        Trap(Device.Crumble,20,4,4);
    }

    void Canopy()
    {
        Rock(0,9); Rock(12,18,2); Rock(21,26,0); Rock(35,41,2); Rock(44,48);
        Deck(6,10,3); Deck(12,16,6); Deck(17,22,9); Deck(23,28,12);
        Deck(30,35,10); Deck(38,43,8); Deck(33,38,5);
        Trap(Device.Ferry,28,1,5); Trap(Device.Crumble,25,5,4);
        Rock(26,34,-7); Deck(27,31,-4); Deck(31,35,-1);
        Seal(20,9); Seal(29,-7); Loot(25,12); Loot(40,8);
        Guard(13,17,2); Guard(31,34,10,true); Guard(36,40,2);
        Swing(23,0); Spike(15+variation,2);
    }

    void Well()
    {
        Rock(0,9); Rock(10,17,-4); Rock(18,25,-8); Rock(26,33,-6);
        Rock(34,40,-3); Rock(42,48);
        Deck(9,13,-1); Deck(15,20,-2); Deck(19,23,-5); Deck(28,32,-3);
        Deck(34,38,0); Deck(39,44,3);
        Deck(5,9,3); Deck(11,15,6); Deck(17,21,8);
        Trap(Device.Ferry,23,9,6); Deck(30,35,11); Deck(36,40,8);
        Trap(Device.Crumble,24,2,4); Deck(29,33,4);
        Seal(21,-8); Seal(33,11); Loot(19,8); Loot(36,-3);
        Guard(11,15,-4,true); Guard(27,32,-6); Guard(37,39,8,true);
        Spike(30+variation,-6); Swing(13,6);
    }

    void Mine()
    {
        Rock(0,8); Rock(10,15,2); Rock(26,31,3); Rock(34,39,1); Rock(42,48);
        Trap(Device.Ferry,17,3,7); Deck(12,17,5); Deck(7,11,8);
        Deck(13,17,11); Deck(19,24,13); Trap(Device.Crumble,26,11,4);
        Deck(32,37,9); Deck(38,43,6); Deck(28,32,6);
        Rock(16,25,-6); Deck(17,21,-3); Deck(21,25,0);
        Seal(21,13); Seal(19,-6); Loot(9,8); Loot(35,9);
        Guard(11,14,2); Guard(27,30,3,true); Guard(35,38,1);
        Swing(23,-6); Spike(36+variation,1);
        Trap(Device.Lightning,33,9,2);
    }

    void Boiler()
    {
        Rock(0,11); Rock(13,21,1); Rock(24,29,3); Rock(32,38,1); Rock(41,48);
        Trap(Device.Vent,7,0,2); Trap(Device.Vent,16,1); Trap(Device.Vent,33,1);
        Deck(4,8,3); Deck(10,14,6); Deck(16,21,9);
        Trap(Device.Crumble,23,11,4); Deck(29,34,12); Deck(36,41,9);
        Deck(40,44,6); Deck(34,38,4); Deck(26,31,6);
        Seal(19,9); Seal(39,9); Loot(31,12); Loot(25,3);
        Guard(14,20,1); Guard(30,33,12,true); Guard(42,46,0);
        Swing(27,3); Spike(44+variation,0);
    }

    void Foundry()
    {
        Rock(0,8); Rock(18,25,1); Rock(35,40,2); Rock(43,48);
        Trap(Device.Ferry,10,0,6); Trap(Device.Ferry,27,2,6);
        Trap(Device.Vent,20,1,2); Trap(Device.Vent,36,2,2);
        Deck(5,9,3); Deck(11,15,6); Trap(Device.Crumble,17,8,4);
        Deck(23,28,10); Deck(30,35,12); Deck(37,41,9);
        Deck(41,46,6); Deck(32,36,5); Deck(22,26,4);
        Trap(Device.Crumble,26,7,4);
        Seal(13,6); Seal(32,12); Loot(25,10); Loot(44,6);
        Guard(19,24,1); Guard(24,27,10,true); Guard(44,47,0,true);
        Swing(38,9); Spike(23,1);
    }

    void SkySteps()
    {
        Rock(0,9); Rock(12,17,2); Rock(20,25,4); Rock(28,34,6);
        Rock(37,41,3); Rock(44,48);
        Trap(Device.Spring,6,0,2); Deck(8,13,7);
        Deck(14,18,10); Trap(Device.Crumble,20,12,4); Deck(25,30,14);
        Deck(32,37,12); Deck(39,43,9); Deck(34,38,6);
        Trap(Device.Spring,29,6,2); Trap(Device.Lightning,21,4,3);
        Seal(16,10); Seal(41,9); Loot(27,14); Loot(31,6);
        Guard(13,16,2,true); Guard(29,33,6); Guard(33,36,12,true);
        Swing(39,3); Spike(34+variation,12);
    }

    void Belfry()
    {
        Rock(0,11); Rock(14,20,0); Rock(23,30,2); Rock(38,44,1); Rock(44,48);
        Deck(5,10,3); Deck(12,16,6); Deck(7,11,9); Deck(13,18,12);
        Deck(19,23,15); Deck(25,30,12); Deck(32,37,10); Deck(39,43,7);
        Trap(Device.Spring,17,0,2); Trap(Device.Spring,25,2,2);
        Deck(24,28,8); Deck(30,34,5); Trap(Device.Ferry,32,2,4);
        Trap(Device.Lightning,13,12); Trap(Device.Lightning,40,1);
        Seal(9,9); Seal(35,10); Loot(21,15); Loot(41,7);
        Guard(14,19,0); Guard(26,29,12,true); Guard(39,43,1);
        Spike(27+variation,2); Swing(14,6);
    }

    void Procession()
    {
        Rock(0,10); Rock(13,19,2); Rock(22,27,0); Rock(30,36,2); Rock(39,48);
        Deck(6,10,3); Deck(12,17,6); Deck(19,24,9); Deck(26,30,12);
        Trap(Device.Crumble,32,11,4); Deck(38,42,9); Deck(34,38,6);
        Deck(40,44,3); Deck(25,30,4); Trap(Device.Crumble,20,5,3);
        Trap(Device.Lightning,14,2,3); Trap(Device.Vent,31,2,3);
        Trap(Device.Lightning,20,9,3); Trap(Device.Lightning,41,0,3);
        Seal(21,9); Seal(40,9); Loot(28,12); Loot(42,3);
        Guard(14,18,2); Guard(26,29,12,true); Guard(31,35,2,true); Guard(40,46,0);
        Swing(24,0); Spike(45+variation,0);
    }

    void Crypt()
    {
        Rock(0,9); Deck(9,14,0); Rock(9,15,-6); Rock(17,24,-8);
        Rock(26,32,-6); Rock(34,41,-4); Rock(43,48);
        Deck(10,14,-3); Deck(17,21,-5); Deck(23,27,-3); Deck(31,35,-1);
        Deck(38,42,-1); Deck(5,9,3); Deck(11,15,6); Deck(17,21,9);
        Trap(Device.Ferry,23,8,6); Deck(31,36,10); Deck(38,42,7); Deck(42,46,4);
        Deck(27,32,4); Trap(Device.Crumble,20,2,4); Deck(15,19,2);
        Trap(Device.Lightning,10,-6,3); Trap(Device.Vent,27,-6,3);
        Trap(Device.Lightning,32,10,3); Trap(Device.Lightning,18,9,2);
        Seal(20,-8); Seal(34,10); Loot(19,9); Loot(39,-4);
        Guard(16,18,2,true); Guard(18,23,-8); Guard(35,40,-4,true); Guard(39,41,7);
        Swing(13,6); Spike(36+variation,-4);
    }
}
