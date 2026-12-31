using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using static RealmLayout;

[ExecuteAlways, DisallowMultipleComponent]
public sealed class RealmMap : MonoBehaviour
{
    public PlayerMovement player;
    public GameObject sword, bow, chest, spikes, pendulum;
    public BossAI boss;
    public GameObject bossBar;
    public Camera view;
    public Material unlit;

    RealmLayout map;
    internal void UpdateMinimap(RealmMinimap ui)
    {
        if(map!=null) ui.Refresh(map,sealBits,closed,fight,wave,Waves,nextWave>0,recall);
    }
    BakedRealm baked;
    RealmGuard[] guards;
    RealmSpawner spawner;
    float Entrance(int i)=>map.doorX[2*i];
    float End(int i)=>map.doorX[2*i+1];
    RealmArt art;

    Health hero;
    Rigidbody2D body;
    readonly List<Health> guardians=new();
    readonly List<CreatureEnemy> placed=new();
    readonly List<RealmDevice> machines=new();
    readonly BoxCollider2D[] gates=new BoxCollider2D[4];
    readonly bool[] closed=new bool[4];
    readonly bool[] cleared=new bool[2];
    readonly bool[] bonus=new bool[2];
    int fight=-1, wave, sealBits;
    bool loading;
    float recall, nextWave;
    static int runSeed;
    internal static int RunSeed => runSeed;
    internal static void StartRun(int seed)
    {
        ResetRun();
        runSeed = seed;
    }
    static int savedSeals, savedScene=-1;
    static float savedX;

    internal static bool UsesHero(Scene scene) =>
        RoguelikeRoute.Number(scene.name)>0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetRun()
    {
        runSeed=System.Environment.TickCount;
        savedScene=-1;
        savedSeals=0;
        savedX=0;
    }

    void OnEnable()
    {
        int id=System.Array.IndexOf(Scenes,gameObject.scene.name);
        if(!UsesHero(gameObject.scene)) return;
        bool play=Application.IsPlaying(gameObject);
        baked=GetComponentInChildren<BakedRealm>(true);
        // A duplicated map keeps the source biome, independently of its route number.
        if(id<0)
        {
            id = baked ? System.Array.FindIndex(Titles,t=>baked.name=="Map - "+t) : -1;
            if(id<0) id=0;
        }
        if(baked && !baked.Valid)
        {
            Debug.LogError("Thieu lien ket tren BakedRealm. Kiem tra cua, an va cac lop canh.",baked);
            return;
        }
        map=baked ? baked.Read(id) : new RealmLayout(id,play ? runSeed : 77532);
        if(!play)
        {
            for(int i=0;i<4;i++) closed[i]=true;
            return;
        }

        hero=player.GetComponent<Health>();
        body=player.GetComponent<Rigidbody2D>();
        bossBar.SetActive(false);
        var table=Resources.Load<RealmSpawnTable>("RealmSpawnTable");
        var pool=table ? table.ForMap(RoguelikeRoute.Number(gameObject.scene.name)) : null;
        if(pool!=null)
            spawner=new RealmSpawner(this,map,table,pool,runSeed ^ RoguelikeRoute.Number(gameObject.scene.name));
        if(baked)
        {
            guards=baked.GetComponentsInChildren<RealmGuard>(true);
            System.Array.Copy(baked.gates,gates,4);
            foreach(var g in guards)
                if(spawner!=null) g.gameObject.SetActive(false);
                else if(g.wing<0 && g.gameObject.activeInHierarchy) g.Activate(hero,bow.GetComponent<RangedEnemyAI>().Ammunition);
                else if(g.wing>=0) g.gameObject.SetActive(false);
        }
        else
        {
            boss.transform.position=new Vector3(151,1);
            foreach(var (a,b,y,deck) in map.spans)
            {
                float h=deck ? .32f : y+17;
                var box=Solid(deck?"Bệ":"Nền",(a+b)*.5f,y-h*.5f,b-a,h);
                if(deck) OneWay(box);
            }
            Solid("Biên trái",-.5f,5,1,50);
            Solid("Biên phải",Width+.5f,5,1,50);
            for(int i=0;i<4;i++)
                gates[i]=Solid("Cửa "+i,i%2==0 ? Gates[i/2] : Ends[i/2],11,.65f,24);
        }
        if(savedScene==gameObject.scene.buildIndex && CheckpointShrine.TryGetRespawnPoint(gameObject.scene.buildIndex,out var spawn))
        {
            sealBits=savedSeals;
            cleared[0]=spawn.x>=70;
            for(int i=0;i<2;i++) bonus[i]=Count(i)==2;
        }
        RefreshDoors();

        if(baked) return;
        foreach(var (x,y) in map.chests) Place(chest,x,y+.51f);
        foreach(var (x,y) in map.spikes) Place(spikes,x+.5f,y+.5f);
        foreach(var (x,y) in map.swings) Place(pendulum,x,y+5);
        if(spawner==null)
            foreach(var (left,right,y,archer) in map.patrols)
                Guard(left,right,y,archer,false);
    }

    void Start()
    {
        if(!Application.IsPlaying(gameObject) || map==null) return;
        HubProgressionManager.Ensure();
        // Include prefabs dropped at the scene root as well as under the terrain.
        placed.Clear();
        foreach(var unit in FindObjectsByType<CreatureEnemy>())
        {
            if(!unit.joinArena || !unit.isActiveAndEnabled || unit.gameObject.scene!=gameObject.scene) continue;
            float x=unit.transform.position.x;
            for(int i=0;i<2;i++)
            {
                if(x<=Entrance(i) || x>=End(i)) continue;
                unit.room=i;
                unit.round=Mathf.Clamp(unit.wave,1,WaveCount(map.id,i));
                placed.Add(unit);
                unit.gameObject.SetActive(false);
                break;
            }
        }
        if(spawner!=null)
        {
            spawner.Build(guards,placed);
            spawner.Spawn(-1,1,null);
        }

        player.GetComponent<PlayerInputReader>().InteractPressed+=EnterPortal;
    }

    BoxCollider2D Solid(string label,float x,float y,float w,float h)
    {
        GameObject go=new(label){layer=LayerMask.NameToLayer("Ground")};
        go.transform.SetParent(transform,false);
        go.transform.position=new Vector3(x,y);
        var box=go.AddComponent<BoxCollider2D>();
        box.size=new Vector2(w,h);
        return box;
    }

    static void OneWay(BoxCollider2D box)
    {
        var effect=box.gameObject.AddComponent<PlatformEffector2D>();
        effect.useOneWay=true;
        effect.surfaceArc=160;
        box.usedByEffector=true;
    }

    GameObject Place(GameObject prefab,float x,float y)
    {
        var go=Instantiate(prefab,new Vector3(x,y),Quaternion.identity,transform);
        go.SetActive(true);
        return go;
    }

    Health Guard(int a,int b,int y,bool archer,bool elite)
    {
        var go=Place(archer ? bow : sword,(a+b)*.5f,y+.53f);
        NightGuard.Assign(go,elite,a,b,hero,bow.GetComponent<RangedEnemyAI>().Ammunition);
        return go.GetComponent<Health>();
    }

    int Count(int wing)
    {
        int bits=sealBits>>(wing*2);
        return (bits&1)+((bits>>1)&1);
    }

    void RefreshDoors()
    {
        for(int i=0;i<2;i++)
        {
            closed[i*2]=!cleared[i] && (Count(i)==0 || fight==i);
            closed[i*2+1]=!cleared[i];
        }
        for(int i=0;i<4;i++) gates[i].enabled=closed[i];
    }

    void Collect(Vector2 pos)
    {
        for(int i=0;i<map.seals.Count;i++)
        {
            if((sealBits&(1<<i))!=0 || (pos-map.seals[i]).sqrMagnitude>1.45f) continue;
            sealBits|=1<<i;
            hero.Heal(12);
            int wing=i/2;
            if(!bonus[wing] && Count(wing)==2)
            {
                bonus[wing]=true;
                Reward(wing,Entrance(wing)-3);
                hero.Heal(18);
            }
            art.Burst(map.seals[i]);
            RefreshDoors();
        }
    }

    void Reward(int index,float x)
    {
        var reward=baked ? baked.rewards[index] : Place(chest,x,.51f);
        if(!reward) return;
        reward.SetActive(true);
        if(index<2 && spawner!=null && spawner.Cursed(index) && reward.TryGetComponent(out Chest box))
            box.Curse(hero);
    }

    internal static int WaveCount(int id,int wing) =>
        wing==1 && id==4 ? 1 : 1+(id+wing>=2 ? 1 : 0)+(id==3 && wing==1 ? 1 : 0);
    int Waves => WaveCount(map.id,fight);
#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if(Application.isPlaying || map==null)return;
        for(int i=0;i<2;i++)
        {
            if(i==1 && map.id==4) continue;
            RealmSpawnAnchor.Draw(RealmSpawner.Perch(Entrance(i),false),RealmSpawnAnchor.Role.Ground);
            RealmSpawnAnchor.Draw(RealmSpawner.Perch(Entrance(i),true),RealmSpawnAnchor.Role.Air);
        }
    }
#endif
    void SpawnWave()
    {
        guardians.Clear();
        nextWave=0;
        wave++;
        int a=Gates[fight],b=Ends[fight];
        foreach(var unit in placed)
        {
            if(!unit || unit.room!=fight || unit.round!=wave)continue;
            unit.gameObject.SetActive(true);
            guardians.Add(unit.GetComponent<Health>());
            art.Burst(unit.transform.position);
        }
        if(fight==1 && map.id==4)
        {
            boss.gameObject.SetActive(true);
            boss.EquipScythe();
            guardians.Add(boss.GetComponent<Health>());
            return;
        }
        if(spawner!=null)
        {
            int first=guardians.Count;
            spawner.Spawn(fight,wave,guardians);
            for(int i=first;i<guardians.Count;i++) art.Burst(guardians[i].transform.position);
            return;
        }
        if(baked)
        {
            foreach(var g in guards)
            {
                if(!g || g.wing!=fight || g.wave!=wave) continue;
                guardians.Add(g.Activate(hero,bow.GetComponent<RangedEnemyAI>().Ammunition));
                art.Burst(g.transform.position);
            }
            return;
        }
        bool left=player.transform.position.x>(a+b)/2;
        int mid=left?a+5:b-6;
        guardians.Add(Guard(mid-3,mid+3,0,false,wave>1 || map.id>=2 || fight==1));
        if(map.id+fight>0)
        {
            int perch=left ? a+4 : b-5;
            guardians.Add(Guard(perch-1,perch+1,3,true,false));
        }
        if((map.id==4 || fight==1 && map.id>=2) && wave==1)
            guardians.Add(Guard(a+7,b-7,0,false,false));
        art.Burst(new Vector2(mid,1));
    }

    void Combat(float x)
    {
        if(fight<0)
        {
            for(int i=0;i<2;i++)
                if(!cleared[i] && Count(i)>0 && x>Entrance(i)+1.1f && x<End(i))
                {
                    fight=i; wave=0;
                    RefreshDoors();
                    SpawnWave();
                    break;
                }
            return;
        }
        if(guardians.Exists(h=>h && h.Current>0)) return;
        if(wave<Waves)
        {
            if(nextWave==0) nextWave=Time.time+1.6f;
            if(Time.time>=nextWave) SpawnWave();
            return;
        }
        cleared[fight]=true;
        if(fight==0 || map.id<4) Reward(fight+2,End(fight)-2);
        art.Burst(new Vector2(End(fight),2));
        fight=-1;
        RefreshDoors();
    }

#if UNITY_EDITOR
    internal void RefreshPreview()
    {
        if(Application.isPlaying || !isActiveAndEnabled) return;
        OnDisable();
        OnEnable();
    }
#endif

    void Update()
    {
        if(map==null || !view) return;
        bool play=Application.IsPlaying(gameObject);
        if(art==null)
        {
            art=new RealmArt(transform,map,unlit,baked);
            foreach(var d in map.devices)
            {
                var machine=art.Machine(d.type,d.x,d.y,d.size);
                if(!play) continue;
                BoxCollider2D box=null;
                if(d.type==Device.Ferry || d.type==Device.Crumble)
                {
                    box=Solid("Bệ động",d.type==Device.Ferry?d.x:d.x+d.size*.5f,d.y-.18f,d.type==Device.Ferry?3.6f:d.size,.36f);
                    OneWay(box);
                    var rb=box.gameObject.AddComponent<Rigidbody2D>();
                    rb.bodyType=RigidbodyType2D.Kinematic;
                }
                machine.Bind(body,hero,box);
                machines.Add(machine);
            }
        }
        if(!play || loading || !hero || hero.Current<=0 || Time.timeScale==0) return;
        Vector2 p=body.position;
        Collect(p);
        Combat(p.x);
        if(CheckpointShrine.TryGetRespawnPoint(gameObject.scene.buildIndex,out var point) &&
            (savedScene!=gameObject.scene.buildIndex || point.x!=savedX))
        {
            savedScene=gameObject.scene.buildIndex; savedX=point.x; savedSeals=sealBits;
        }
        // Recall outside combat lets players abandon a dead end or try the other path.
        recall=fight<0 && Keyboard.current!=null && Keyboard.current.rKey.isPressed ? recall+Time.deltaTime : 0;
        if(recall>=1.2f)
        {
            int wing=p.x>=80 ? 1 : 0;
            body.position=new Vector2(wing*80+3,1);
            body.linearVelocity=Vector2.zero;
            recall=0;
        }

    }

    void FixedUpdate()
    {
        if(!Application.IsPlaying(gameObject) || !hero || hero.Current<=0) return;
        foreach(var device in machines) device.Step(Time.fixedTime,Time.fixedDeltaTime);
    }

    void EnterPortal()
    {
        if(!cleared[1] || loading || Time.timeScale==0 || !hero || hero.Current<=0) return;
        var p=player.transform.position;
        if(Mathf.Abs(p.x-map.portal.x)>1.5f || Mathf.Abs(p.y-map.portal.y)>3) return;
        var hub=HubProgressionManager.Ensure();
        hub.CompleteMapAndReturnToRestRoom();
        loading=hub.Loading;
        if(loading) savedScene=-1;
    }

    void LateUpdate()
    {
        if(view && art!=null)
            art.Animate(view.transform.position,Application.IsPlaying(gameObject)?Time.time:0,closed,cleared[1],sealBits);
    }

    void OnDisable()
    {
        if(player && Application.IsPlaying(gameObject))
            player.GetComponent<PlayerInputReader>().InteractPressed-=EnterPortal;
        machines.Clear();
        guardians.Clear();
        art?.Dispose();
        art=null;
        map=null;
    }
}
