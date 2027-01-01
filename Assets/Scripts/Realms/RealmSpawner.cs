using System.Collections.Generic;
using UnityEngine;
using DungeonDACN.Inventory;
using Role = RealmSpawnAnchor.Role;

// Plan all waves once so patrols and later arenas share a single map budget.
internal sealed class RealmSpawner
{
    internal sealed class Point
    {
        public Vector2 feet;
        public int room, wave;
        public float radius;
        public Role role;
        public int type=-1;
        public bool Ranged => type==1 || type==3 || type==4 || type==6 || type==8 || type==10 || type==13 || type==16;
    }

    readonly RealmMap owner;
    readonly RealmLayout layout;
    readonly RealmSpawnTable.Pool pool;
    readonly GameObject[] sources;
    readonly Health hero;
    readonly System.Random random;
    readonly List<Point> anchors=new();
    readonly List<Point> plan=new();
    readonly List<Point> fixedUnits=new();
    readonly List<Vector2> occupied=new();
    readonly int[] cost={1,2,2,3,3,2,3, 2,2,3,3,3,3,2,3,2,3};
    readonly int ground=LayerMask.GetMask("Ground");
    readonly int obstacles=LayerMask.GetMask("Ground","Enemy","Player");
    int budget, target;
    internal int Count => plan.Count+fixedUnits.Count;
    internal int Spent => pool.budget-budget;
    internal bool Cursed(int branch) => pool.cursedWing==branch+1;

    internal RealmSpawner(RealmMap map,RealmLayout data,RealmSpawnTable table,RealmSpawnTable.Pool row,int seed)
    {
        owner=map;
        layout=data;
        pool=row;
        random=new System.Random(seed);
        hero=owner.player.GetComponent<Health>();
        sources=new[]{
            map.sword,map.bow,
            table.thornback,table.twinReaper,table.plagueCap,table.ironRoller,table.duskOwl,
            table.pike,table.ashBow,table.bell,table.grimoire,table.duelist,table.jailer,table.firepot,table.mantis,table.scarab,table.prism
        };
        for(int i=2;i<sources.Length;i++)
        {
            if(!sources[i])continue;
            if(sources[i].TryGetComponent(out CreatureEnemy enemy)) continue;
            Debug.LogWarning($"Prefab không có CreatureEnemy ở ô {i-1} của bảng quái.",table);
            sources[i]=null;
        }
        budget=pool.budget;
    }

    internal static Vector2 Perch(float gate,bool air) =>
        new Vector2(gate+(air?8.6f:7.8f),air?1.65f:0);

    int Room(float x)
    {
        for(int i=0;i<2;i++)
            if(x>layout.doorX[2*i] && x<layout.doorX[2*i+1]) return i;
        return -1;
    }

    void Add(Vector2 p,int room,int wave,float radius,Role role)
    {
        if(room==1 && layout.id==4) return; // Never populate the final boss arena.
        if(room>=0) wave=Mathf.Clamp(wave,1,RealmMap.WaveCount(layout.id,room));
        else wave=1;
        anchors.Add(new Point{feet=p,room=room,wave=wave,radius=radius,role=role});
    }

    internal void Build(RealmGuard[] guards, List<CreatureEnemy> manual)
    {
        Physics2D.SyncTransforms();
        if(guards!=null)
        {
            foreach(var g in guards)
            {
                if(!g || !g.enabled) continue;
                Add((Vector2)g.transform.position-Vector2.up*.53f,g.wing,g.wave,g.radius,
                    g.elite?Role.Elite:Role.Ground);
            }
        }
        else
        {
            foreach(var g in layout.patrols)
                Add(new Vector2((g.left+g.right)*.5f,g.y),-1,1,(g.right-g.left)*.5f,Role.Ground);
        }
        for(int room=0;room<2;room++)
        for(int wave=1;wave<=RealmMap.WaveCount(layout.id,room);wave++)
        {
            float gate=layout.doorX[room*2], exit=layout.doorX[room*2+1];
            if(guards==null)
            {
                Add(new Vector2(exit-6,0),room,wave,2,room==1?Role.Elite:Role.Ground);
                Add(new Vector2(exit-5,3),room,wave,1,Role.Ground);
            }
            Add(Perch(gate,false),room,wave,1.5f,Role.Ground);
            Add(Perch(gate,true),room,wave,2.2f,Role.Air);
        }
        foreach(var unit in Object.FindObjectsByType<CreatureEnemy>())
            if(unit.gameObject.scene==owner.gameObject.scene) AccountFor(unit,-1,1);
        foreach(var unit in manual) AccountFor(unit,unit.room,unit.round);

        foreach(var marker in Object.FindObjectsByType<RealmSpawnAnchor>())
        {
            if(!marker.isActiveAndEnabled || marker.gameObject.scene!=owner.gameObject.scene)continue;
            Vector2 p=marker.transform.position;
            int room=Room(p.x);
            if(marker.role==Role.Item || marker.role==Role.Spikes)
            {
                if(room==1 && layout.id==4 || !Clear(p,false) || !Separated(p) ||
                   fixedUnits.Exists(u=>(u.feet-p).sqrMagnitude<4))continue;
                if(marker.role==Role.Item)
                    BagItemDrop.Spawn(BagItemCatalog.GetRandom(),p+Vector2.up*.45f,Vector2.zero);
                else
                    Object.Instantiate(owner.spikes,(Vector3)p+Vector3.up*.5f,Quaternion.identity,owner.transform).SetActive(true);
                occupied.Add(p);
            }
            else Add(p,room,marker.wave,marker.patrolRadius,marker.role);
        }

        anchors.RemoveAll(p=>!Clear(p.feet,p.role==Role.Air));
        foreach(var p in anchors)
            if(p.role==Role.Elite && Free(p) &&
               Count<pool.maxEnemies && budget>=3) Choose(p,0,3);

        int min=Mathf.Clamp(pool.minEnemies,0,pool.maxEnemies);
        target=random.Next(min,pool.maxEnemies+1);
        // Cover every combat wave before filling optional slots, including patrols.
        for(int room=0;room<2;room++)
        for(int wave=1;wave<=RealmMap.WaveCount(layout.id,room);wave++)
        {
            if(room==1 && layout.id==4) continue;
            if(plan.Exists(p=>p.room==room && p.wave==wave) ||
               fixedUnits.Exists(p=>p.room==room && p.wave==wave))continue;
            if(Count<pool.maxEnemies) Draw(room,wave);
        }
        while(Count<target && Draw(null,0)) {}
        if(Count<min || Count>pool.maxEnemies)
            Debug.LogWarning($"Quái {owner.gameObject.scene.name}: {Count}/{min}–{pool.maxEnemies}. Kiểm tra điểm an toàn, quái đặt tay và ngân sách.",owner);
    }

    void AccountFor(CreatureEnemy unit,int room,int wave)
    {
        if(unit.Boss) { occupied.Add(unit.transform.position); return; }
        int type=unit.kind switch
        {
            CreatureKind.Thornback=>2,CreatureKind.TwinReaper=>3,CreatureKind.PlagueCap=>4,
            CreatureKind.IronRoller=>5,CreatureKind.DuskOwl=>6,_=>0
        };
        fixedUnits.Add(new Point{feet=unit.transform.position,room=room,wave=wave,type=type});
        budget-=cost[type];
    }

    bool Separated(Vector2 p) => !occupied.Exists(q=>(q-p).sqrMagnitude<3.24f);

    bool Free(Point p)
    {
        bool Near(Point other) => (p.room<0 || other.room<0 || p.wave==other.wave) &&
            (p.feet-other.feet).sqrMagnitude<4f;
        return Separated(p.feet) && !plan.Exists(Near) && !fixedUnits.Exists(Near);
    }

    bool AllowsRanged(Point p, Point moving=null)
    {
        int inWave=0;
        bool Conflict(Point other)
        {
            if(other==moving || !other.Ranged)return false;
            if(p.room>=0 && p.room==other.room)
            {
                if(p.wave!=other.wave)return false;
                inWave++;
                return Vector2.Distance(p.feet,other.feet)<5;
            }
            return Mathf.Abs(p.feet.y-other.feet.y)<3.5f &&
                   Mathf.Abs(p.feet.x-other.feet.x)<pool.rangedSpacing;
        }
        return !plan.Exists(Conflict) && !fixedUnits.Exists(Conflict) && inWave<pool.rangedPerWave;
    }

    bool Draw(int? room,int wave)
    {
        // Reservoir sampling picks one eligible anchor per species. More ground
        // markers must not multiply a ground enemy's configured weight.
        int total=0, chosen=-1;
        Point selected=null;
        int allowance=budget-Mathf.Max(0,target-Count-1);
        for(int type=0;type<sources.Length;type++)
        {
            int weight=pool.Weight(type);
            if(weight<=0 || !sources[type] || cost[type]>Mathf.Max(1,allowance) || cost[type]>budget)continue;
            Point pick=null;
            int n=0;
            foreach(var p in anchors)
            {
                if(room.HasValue && (p.room!=room.Value || p.wave!=wave))continue;
                if(p.role==Role.Elite || p.type>=0 || (type==6)!=(p.role==Role.Air) || !Free(p))continue;
                if((type==1 || type==3 || type==4 || type==6) && !AllowsRanged(p))continue;
                if(random.Next(++n)==0)pick=p;
            }
            if(pick==null)continue;
            total+=weight;
            if(random.Next(total)<weight){chosen=type;selected=pick;}
        }
        if(selected==null)return false;
        Choose(selected,chosen,cost[chosen]);
        return true;
    }

    void Choose(Point p,int type,int price)
    {
        p.type=type;
        plan.Add(p);
        budget-=price;
    }

    // Feet are in world units. The box encloses the largest regular creature.
    bool Clear(Vector2 feet,bool air)
    {
        if(Vector2.Distance(feet,hero.transform.position)<2.25f)return false;
        if(!air)
        {
            for(int i=-1;i<=1;i++)
            {
                var hit=Physics2D.Raycast(feet+new Vector2(.74f*i,.23f),Vector2.down,.42f,ground);
                if(!hit.collider || hit.collider.isTrigger || hit.normal.y<.9f ||
                   Mathf.Abs(hit.point.y-feet.y)>.075f || hit.collider.attachedRigidbody)return false;
            }
        }
        Vector2 center=feet+new Vector2(0,.88f);
        foreach(var hit in Physics2D.OverlapBoxAll(center,new Vector2(1.55f,1.58f),0))
        {
            if(!hit.isTrigger && (obstacles & (1 << hit.gameObject.layer))!=0)return false;
            if(hit.GetComponentInParent<SpikeTrap>() || hit.GetComponentInParent<Chest>() ||
                hit.GetComponentInParent<CheckpointShrine>())return false;
        }
        foreach(var hazard in layout.spikes)
            if(Mathf.Abs(hazard.x+.5f-feet.x)<1.25f && Mathf.Abs(hazard.y-feet.y)<1.4f)return false;
        foreach(var hazard in layout.devices)
            if(feet.x>hazard.x-.8f && feet.x<hazard.x+hazard.size+.8f && Mathf.Abs(feet.y-hazard.y)<1.5f)return false;
        return true;
    }

    internal void Spawn(int room,int wave,List<Health> guardians)
    {
        Physics2D.SyncTransforms();
        foreach(var p in plan)
        {
            if(p.room!=room || p.wave!=wave)continue;
            Vector2 feet=p.feet;
            if(!Clear(feet,p.role==Role.Air))
            {
                // The player may have moved onto a marker while waiting for the wave.
                var backup=anchors.Find(q=>q.room==room && q.wave==wave &&
                    (q.role==p.role || (p.role==Role.Elite && q.role==Role.Ground)) &&
                    q.type<0 && Free(q) && (!p.Ranged || AllowsRanged(q,p)) && Clear(q.feet,q.role==Role.Air));
                if(backup==null)
                {
                    Debug.LogWarning($"Bỏ điểm sinh bị chắn tại {feet}, phòng {room+1}, đợt {wave}.",owner);
                    continue;
                }
                feet=backup.feet;
                p.feet=feet;
                p.radius=backup.radius;
            }
            bool guard=p.type<=1;
            float radius=guard ? PatrolRadius(feet,p.radius) : p.radius;
            Vector3 pos=feet+Vector2.up*(guard?.53f:.04f);
            var unit=Object.Instantiate(sources[p.type],pos,Quaternion.identity,owner.transform);
            unit.SetActive(true);
            if(guard)
            {
                NightGuard.Assign(unit,p.role==Role.Elite,feet.x-radius,feet.x+radius,
                    hero,owner.bow.GetComponent<RangedEnemyAI>().Ammunition);
            }
            else
            {
                var ai=unit.GetComponent<CreatureEnemy>();
                ai.joinArena=false;
                ai.patrolRadius=p.radius;
                if(p.role==Role.Air)ai.HoverAtAnchor();
            }
            guardians?.Add(unit.GetComponent<Health>());
        }
    }

    float PatrolRadius(Vector2 feet,float radius)
    {
        float safe=0;
        for(float x=.25f;x<=radius;x+=.25f)
        {
            if(!Clear(feet+Vector2.right*x,false) || !Clear(feet-Vector2.right*x,false))break;
            safe=x;
        }
        return safe;
    }
}
