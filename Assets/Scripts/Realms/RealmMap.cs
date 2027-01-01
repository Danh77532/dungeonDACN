using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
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
    BakedRealm baked;
    RealmGuard[] guards;
    float Entrance(int i)=>map.doorX[2*i];
    float End(int i)=>map.doorX[2*i+1];
    RealmArt art;
    RealmMinimap minimap;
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
    bool loading, hasFinalBoss;
    float recall, nextWave;
    static int runSeed, destination=-1, keys, coins;
    static int savedSeals, savedScene=-1;
    static float savedX;

    internal static bool UsesHero(Scene scene) =>
        System.Array.IndexOf(Scenes,scene.name)>=0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetRun()
    {
        runSeed=System.Environment.TickCount;
        destination=savedScene=-1;
        keys=coins=savedSeals=0;
        savedX=0;
    }

    void OnEnable()
    {
        int id=System.Array.IndexOf(Scenes,gameObject.scene.name);
        if(id<0) return;
        bool play=Application.IsPlaying(gameObject);
        baked=GetComponentInChildren<BakedRealm>(true);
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
        if(destination==id && player.TryGetComponent(out PlayerInventory bag))
        {
            bag.AddCoins(coins);
            bag.AddKey(keys);
        }
        bossBar.SetActive(false);
        // Luu co rieng vi Unity huy doi tuong Boss sau khi het mau.
        hasFinalBoss=baked && baked.finalBoss && baked.finalBoss.Boss;
        if(hasFinalBoss)
        {
            baked.finalBoss.gameObject.SetActive(false);
            if(boss) boss.gameObject.SetActive(false);
        }
        if(baked)
        {
            guards=baked.GetComponentsInChildren<RealmGuard>(true);
            System.Array.Copy(baked.gates,gates,4);
            foreach(var g in guards)
                if(g.wing<0 && g.gameObject.activeInHierarchy) g.Activate(hero,bow.GetComponent<RangedEnemyAI>().Ammunition);
                else if(g.wing>=0) g.gameObject.SetActive(false);
        }
        else
        {
            boss.transform.position=new Vector3(151,1);
            var shrine=transform.Find("Checkpoint_02");
            shrine.position=new Vector3(73,.6f);
            Instantiate(shrine,new Vector3(134,.6f),Quaternion.identity,transform).name="Đền trước đại sảnh";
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
        if(savedScene==id && CheckpointShrine.TryGetRespawnPoint(gameObject.scene.buildIndex,out var spawn))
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
        foreach(var (left,right,y,archer) in map.patrols)
            Guard(left,right,y,archer,false);
    }

    void Start()
    {
        if(!Application.IsPlaying(gameObject) || map==null) return;
        if (Application.CanStreamedLevelBeLoaded(HubProgressionManager.Room))
            HubProgressionManager.Ensure();
        // Cho phep ban phep ngay tu cua vao, ke ca khi toan bo quai con cho den dot.
        if(hasFinalBoss)
        {
            if(!player.TryGetComponent(out RuneShot spell)) spell=player.gameObject.AddComponent<RuneShot>();
            spell.art=baked.finalBoss.art;
        }
        // Nhan ca quai dat o goc scene va trong nhom dia hinh.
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
        minimap=RealmMinimap.Create(map,player.transform,transform.Find("Canvas"));
        player.GetComponent<PlayerInputReader>().InteractPressed+=EnterPortal;
        if(map.id==4)
        {
            var replay=transform.Find("Canvas/VictoryPanel").GetComponentInChildren<Button>(true);
            replay.onClick=new Button.ButtonClickedEvent();
            replay.onClick.AddListener(()=>RealmSession.Instance.LoadScene(Scenes[0]));
        }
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
        if(!baked) Place(chest,x,.51f);
        else if(baked.rewards[index]) baked.rewards[index].SetActive(true);
    }

    internal static int WaveCount(int id,int wing) =>
        wing==1 && id==4 ? 1 : 1+(id+wing>=2 ? 1 : 0)+(id==3 && wing==1 ? 1 : 0);
    int Waves => WaveCount(map.id,fight)+(fight==1 && hasFinalBoss ? 1 : 0);
    bool BossRound => fight==1 && hasFinalBoss && wave==Waves;

    void Deploy(CreatureEnemy unit)
    {
        unit.gameObject.SetActive(true);
        var health=unit.GetComponent<Health>();
        if(hasFinalBoss && unit.Academy)
        {
            // Chi so dat trong scene la muc khoi diem. Thu tu qua cong moi quyet dinh do kho.
            int depth=DungeonDACN.Inventory.InventoryBalance.Depth-1;
            unit.maxHealth=Mathf.RoundToInt(unit.maxHealth*(1+depth*(unit.Boss ? .17f : .10f)));
            unit.damage=Mathf.RoundToInt(unit.damage*(1+depth*.10f));
            unit.cooldown*=1-depth*.045f;
            unit.warning=Mathf.Max(.45f,unit.warning*(1-depth*.025f));
            health.SetMaxHealth(unit.maxHealth);
        }
        guardians.Add(health);
        art.Burst(unit.transform.position);
    }

    void SpawnWave()
    {
        guardians.Clear();
        nextWave=0;
        wave++;
        if(BossRound)
        {
            Deploy(baked.finalBoss);
            return;
        }
        int a=Gates[fight],b=Ends[fight];
        foreach(var unit in placed)
        {
            if(!unit || unit.room!=fight || unit.round!=wave)continue;
            Deploy(unit);
        }
        if(fight==1 && map.id==4 && !hasFinalBoss)
        {
            boss.gameObject.SetActive(true);
            boss.EquipScythe();
            guardians.Add(boss.GetComponent<Health>());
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
            if(nextWave==0)
            {
                bool beforeBoss=hasFinalBoss && fight==1 && wave+1==Waves;
                nextWave=Time.time+(beforeBoss?2.6f:1.6f);
                if(beforeBoss)
                {
                    hero.Heal(Mathf.RoundToInt(hero.Max*.20f));
                    CreatureEffect.Mark(baked.finalBoss.art,baked.finalBoss.transform.position,1.4f,Color.yellow,2.6f);
                }
            }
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
            (savedScene!=map.id || point.x!=savedX))
        {
            savedScene=map.id; savedX=point.x; savedSeals=sealBits;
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
        if(minimap) minimap.Refresh(sealBits,closed,fight,wave,Waves,nextWave>0,recall,hasFinalBoss?baked.bossTitle:null);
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
        // Giu dieu kien ha het quai va Boss cua tung ban do.
        if (HubProgressionManager.Instance || Application.CanStreamedLevelBeLoaded(HubProgressionManager.Room))
        {
            var hub = HubProgressionManager.Ensure();
            hub.CompleteMapAndReturnToRestRoom(map.id + 1);
            loading = hub.Loading;
            if (loading) savedScene = destination = -1;
            return;
        }
        if (map.id < 4 && !Application.CanStreamedLevelBeLoaded(Scenes[map.id + 1]))
        {
            Debug.LogError($"Can them RestRoom hoac {Scenes[map.id + 1]} vao Build Profiles.");
            return;
        }
        loading=true;
        CheckpointShrine.ClearCheckpoint();
        if(map.id==4)
        {
            ResetRun();
            RealmSession.Instance.TriggerVictory();
            return;
        }
        savedScene=-1;
        savedSeals=0;
        destination=map.id+1;
        if(player.TryGetComponent(out PlayerInventory bag))
        {
            coins=bag.Coins;
            keys=bag.Keys;
        }
        RealmSession.Instance.LoadScene(Scenes[destination]);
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
