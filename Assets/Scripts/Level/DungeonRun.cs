using System.Collections.Generic;
using System.Linq;
using DungeonDACN.Networking;
using DungeonDACN.Inventory;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public sealed class DungeonRun : MonoBehaviour
{
    public static DungeonRun Current {get;private set;}
    public static int Floor {get;private set;}
    static int gold,keys,defeated;
    static bool resumeRoom,restoreBag;
    internal RestHall hall;
    internal static readonly string[] Titles={"Phế tích lối vào","Vực pha lê xanh","Hầm mộ cổ","Tháp canh","Thánh đường"};
    static readonly string[] Lords={"Vệ sĩ Phế Tích","Pháp quan Pha Lê","Kẻ giữ mộ","Chỉ huy Tháp Canh","Tử thần Lưỡi Hái"};
    // Do cao tung doan duong, moi doan dai 10 o.
    static readonly int[][] Heights={
        new[]{0,0,0,1,1,0,0,0,1,2,1,0,0},
        new[]{0,0,-1,-2,-3,-2,-1,0,0,-1,-2,-1,0},
        new[]{0,-1,-2,-3,-4,-4,-3,-2,-2,-3,-2,-1,0},
        new[]{0,1,2,3,4,5,6,6,5,4,3,2,1},
        new[]{0,0,1,2,2,1,0,0,1,2,2,1,0}
    };
    internal static int Elevation(int floor,int x)=>Heights[floor][Mathf.Clamp(x/10,0,12)];
    internal static int Elevation(int x)=>Elevation(Floor,x);
    internal static readonly int[] Posts={15,25,45,55,65,85,95,104,108,115,104,108,115,104,108,115};
    internal static bool Ranged(int floor,int slot)=>slot<7 ? slot!=4 && (slot+floor)%3==2 : slot==12;
    BakedFloor baked;
    internal readonly List<Health> guards=new();
    internal BossAI lord;
    internal LevelPortal exit;
    internal PlayerMovement hero;
    PlayerInventory bag;
    int mask;
    bool loading;
    internal bool Loading => loading;
    internal int Defeated => mask;
    internal MultiWaveArena arena;
    internal bool Client => P2PNetworkManager.Instance?.IsClient == true && P2PNetworkManager.Instance.IsConnected;
    internal int Remaining=>guards.Count(g=>g && g.Current>0);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetCampaign(){Floor=gold=keys=defeated=RestHall.Power=0; resumeRoom=restoreBag=false;}

    internal void SaveProgress(bool inHall=false)
    {
        PlayerPrefs.SetInt("Halls.Room",inHall?1:0);
        PlayerPrefs.SetInt("Halls.Power",RestHall.Power);
        var grid=DungeonDACN.Inventory.GridInventoryManager.Instance;
        PlayerPrefs.SetString("Halls.Items",grid?grid.Capture():"");
        PlayerPrefs.SetInt("Halls.Map",Floor);
        PlayerPrefs.SetInt("Halls.Kills",mask);
        PlayerPrefs.SetInt("Halls.Waves",1);
        PlayerPrefs.SetInt("Halls.Gold",bag.Coins);
        PlayerPrefs.SetInt("Halls.Keys",bag.Keys);
        defeated=mask; gold=bag.Coins; keys=bag.Keys;
    }

    public static void RestoreProgress()
    {
        resumeRoom=PlayerPrefs.GetInt("Halls.Room")==1;
        restoreBag=true;
        RestHall.Power=Mathf.Clamp(PlayerPrefs.GetInt("Halls.Power"),0,10);
        Floor=Mathf.Clamp(PlayerPrefs.GetInt("Halls.Map"),0,4);
        defeated=PlayerPrefs.GetInt("Halls.Kills");
        // Ban cu co 9 linh. Khong khoa lai cong neu da vuot hai tram cuoi.
        if (!PlayerPrefs.HasKey("Halls.Waves"))
            defeated = (defeated & 0x180) == 0x180 || resumeRoom ? defeated | 0xff80 : defeated & 0x7f;
        gold=PlayerPrefs.GetInt("Halls.Gold");
        keys=PlayerPrefs.GetInt("Halls.Keys");
    }

    internal static bool Build(Scene scene,PlayerMovement player,EnemyAI sword,RangedEnemyAI bow,BossAI boss)
    {
        var root=scene.GetRootGameObjects().FirstOrDefault(o=>o.name=="GOTY_5_Zones");
        if(!root || !root.TryGetComponent<DungeonScenery>(out var art)) return false;
        var floors=root.GetComponentsInChildren<BakedFloor>(true);
        var selected=floors.FirstOrDefault(f=>f.index==Floor);
        if(floors.Length>0)
        {
            if(!selected || !selected.Valid)
            {
                Debug.LogError("Du lieu tang khong day du. Kiem tra Bake Map.",root);
                return true;
            }
            foreach(var f in floors) f.gameObject.SetActive(f==selected);
            art.ground=selected.ground;
            art.wood=selected.wood;
        }
        var gate=root.GetComponentInChildren<LevelPortal>(true);
        var shrine=root.GetComponentInChildren<CheckpointShrine>(true);
        var chest=root.GetComponentInChildren<Chest>(true);
        if(!gate || !shrine || !art.ground || !art.wood) return false;
        if (!player || !player.TryGetComponent(out PlayerInventory inventory) ||
            !player.TryGetComponent<Health>(out _) || !player.TryGetComponent<PlayerInputReader>(out _) ||
            !boss || !boss.TryGetComponent<Health>(out _) || !sword || !bow ||
            !selected && !art.ground.HasTile(new Vector3Int(4,-1,0)))
        {
            Debug.LogError("Khong the tao tang. Kiem tra Player, Boss va san gach.");
            return false;
        }
        Current=root.AddComponent<DungeonRun>();
        var run=Current;
        run.baked=selected;
        run.hero=player;
        run.bag=inventory;
        run.bag.AddCoins(gold); run.bag.AddKey(keys);
        run.mask=defeated;
        run.exit=gate;
        run.lord=boss;
        foreach(Transform child in root.transform)
            if(child.name.StartsWith("Zone_") || child.name=="RouteGuides") child.gameObject.SetActive(false);
        gate.enabled=false;
        gate.gameObject.SetActive(false);
        gate.transform.SetParent(root.transform,true);
        gate.transform.position=selected ? selected.exit.position : new Vector3(155,1.5f);
        boss.gameObject.SetActive(false);
        boss.transform.SetParent(root.transform,true);
        boss.transform.position=selected ? selected.boss.position : new Vector3(141,1);
        boss.name=Lords[Floor];
        if(!selected) DrawFloor(art.ground,art.wood,Floor,root.transform,shrine,chest);
        run.BuildEncounters(sword,bow,player.GetComponent<Health>());
        run.hall=root.AddComponent<RestHall>();
        return true;
    }

    internal static void DrawFloor(Tilemap rock,Tilemap deck,int floor,Transform parent,CheckpointShrine shrine,Chest chest)
    {
        var stone=rock.GetTile(new Vector3Int(4,-1,0));
        var fill=rock.GetTile(new Vector3Int(4,-2,0))??stone;
        var plank=deck.GetTile(new Vector3Int(10,2,0));
        if(!plank) plank=deck.GetTilesBlock(deck.cellBounds).FirstOrDefault(t=>t) ?? stone;
        rock.ClearAllTiles(); deck.ClearAllTiles();
        var heights=Heights[floor];
        void Ledge(int a,int b,int y)
        {
            for(int x=a;x<b;x++) deck.SetTile(new Vector3Int(x,y-1,0),plank);
        }
        void Copy(Component template,int x,float y)
        {
            if(!template) return;
            var obj=Instantiate(template.gameObject,new Vector3(x,y),Quaternion.identity,parent);
            obj.SetActive(true);
        }
        for(int x=-2;x<162;x++)
        {
            int top=x<0 || x>=160 ? 22 : x>=130 ? 0 : heights[x/10];
            bool bridge=floor==1 && x>=30 && x<60;
            if(bridge)
            {
                Ledge(x,x+1,top);
                top=-6;
            }
            for(int y=-14;y<top;y++) rock.SetTile(new Vector3Int(x,y,0),y==top-1?stone:fill);
            if(x>0 && x<130 && x%10==0)
            {
                int prev=heights[x/10-1];
                if(prev!=top && !bridge) Ledge(x-2,x+2,Mathf.Max(prev,top));
            }
        }
        if(floor==1)
        {
            Ledge(32,38,-4); Ledge(52,58,-4); Copy(chest,45,-5.4f);
        }
        for(int n=0;n<3;n++)
        {
            int x=10+40*n+floor%2*3;
            int y=heights[x/10];
            Ledge(x,x+7,y+3);
            Ledge(x+5,x+15,y+6);
            Ledge(x+13,x+20,y+3);
            if(floor==3) { Ledge(x+12,x+21,y+9); Ledge(x+5,x+13,y+12); }
            Copy(chest,x+10,y+(floor==3?12:6)+.6f);
        }
        foreach(int block in new[]{3,7,12}) Copy(shrine,block*10+2,heights[block]+.6f);

        foreach(var c in rock.GetComponents<TilemapCollider2D>()) c.ProcessTilemapChanges();
        foreach(var c in deck.GetComponents<TilemapCollider2D>()) c.ProcessTilemapChanges();
    }

    // Giu 16 vi tri co dinh cho du lieu luu va ma quai cua hai may.
    void BuildEncounters(EnemyAI sword,RangedEnemyAI bow,Health heroHp)
    {
        var normal = Resources.Load<EnemyCombatProfile>("Combat/Normal");
        var elite = Resources.Load<EnemyCombatProfile>("Combat/Elite");
        var boss = Resources.Load<EnemyCombatProfile>("Combat/Boss");
        float hpScale = 1f + Floor * .1f;
        float damageScale = 1f + Floor * .05f;
        if (boss)
        {
            if (!lord.TryGetComponent(out EnemyStatsApplier stats))
                stats = lord.gameObject.AddComponent<EnemyStatsApplier>();
            stats.profile = boss;
        }

        Health Place(bool captain, WaveData wave = null)
        {
            int slot=guards.Count;
            int bit=1<<slot;
            var unit=baked ? baked.guards[slot] : null;
            if ((mask & bit)!=0 || (baked && !unit))
            {
                if(unit) unit.gameObject.SetActive(false);
                guards.Add(null);
                mask|=bit;
                return null;
            }
            if(baked)
            {
                float center=unit.transform.position.x;
                unit.gameObject.SetActive(true);
                NightGuard.Assign(unit.gameObject,captain,center-2,center+2,heroHp,bow.Ammunition);
            }
            else
            {
                int x=Posts[slot];
                var pos = new Vector2(x, Elevation(x) + .55f);
                unit = NightGuard.Spawn(Ranged(Floor,slot) ? bow.gameObject : sword.gameObject, transform,
                    pos, heroHp, bow.Ammunition, captain);
            }
            guards.Add(unit);
            unit.Died += () => mask |= bit;
            if (!unit.TryGetComponent(out EnemyStatsApplier stats))
                stats = unit.gameObject.AddComponent<EnemyStatsApplier>();
            stats.profile = captain ? elite : normal;
            stats.ApplyScaling(wave?.hpMultiplier ?? hpScale, wave?.dmgMultiplier ?? damageScale, captain);
            if (wave != null) unit.gameObject.SetActive(false);
            return unit;
        }

        for (int i=0;i<7;i++) Place(i==4);

        var rounds = new List<WaveData>();
        for (int i = 0; i < 3; i++)
        {
            var round = new WaveData {
                hpMultiplier = hpScale, dmgMultiplier = damageScale,
                delayBeforeWave = i == 0 ? .7f : 2f
            };
            round.reserve = new[] {
                Place(false,round), Place(i==2,round), Place(false,round)
            };
            rounds.Add(round);
        }

        BoxCollider2D trigger;
        GameObject left,right;
        if (baked)
        {
            trigger=baked.arena;
            left=baked.leftDoor;
            right=baked.rightDoor;
        }
        else
        {
            var gate=GetComponentInChildren<LockedGate>(true);
            CreateArena(transform,Floor,gate,out trigger,out left,out right);
        }
        arena=trigger.gameObject.AddComponent<MultiWaveArena>();
        arena.Configure(this, rounds, left, right, (mask & 0xff80) == 0xff80,
            () => { if (bag) bag.AddCoins(10 + Floor * 2); });
    }

    internal static void CreateArena(Transform parent,int floor,LockedGate gate,out BoxCollider2D trigger,out GameObject left,out GameObject right)
    {
        var area=new GameObject("Dau truong - "+Titles[floor]);
        area.transform.SetParent(parent,false);
        area.transform.position=new Vector3(109,6);
        trigger=area.AddComponent<BoxCollider2D>();
        trigger.isTrigger=true;
        trigger.size=new Vector2(18,36);
        var sprite=gate ? gate.GetComponentInChildren<SpriteRenderer>(true) : null;
        left=Barrier(area.transform,floor,"Cua vao",98,sprite);
        right=Barrier(area.transform,floor,"Cua ra",119,sprite);
    }

    static GameObject Barrier(Transform parent,int floor,string title, int x, SpriteRenderer source)
    {
        var door = new GameObject(title);
        door.transform.SetParent(parent, false);
        door.transform.position = new Vector3(x, Elevation(floor,x) + 8);
        door.layer = parent.gameObject.layer;
        door.AddComponent<BoxCollider2D>().size = new Vector2(.75f, 18f);
        // Dung lai hinh cua sat, khong gan logic tieu chia khoa.
        if (source && source.sprite)
        {
            var size = source.sprite.bounds.size;
            for (int i = 0; i < 4; i++)
            {
                var panel = new GameObject("Song sat").AddComponent<SpriteRenderer>();
                panel.transform.SetParent(door.transform, false);
                panel.sprite = source.sprite;
                panel.sortingOrder = 8;
                panel.transform.localScale = new Vector3(1.2f / size.x, 4.25f / size.y, 1);
                panel.transform.localPosition = Vector3.up * (-5.875f + i * 4.25f)
                    - Vector3.Scale(source.sprite.bounds.center,panel.transform.localScale);
            }
        }
        return door;
    }

    void Start()
    {
        var grid=DungeonDACN.Inventory.GridInventoryManager.Instance;
        if(restoreBag && grid) grid.Restore(PlayerPrefs.GetString("Halls.Items",""));
        else if(grid) grid.RecalculateStats();
        restoreBag=false;
        if(!resumeRoom) return;
        resumeRoom=false;
        Destroy(lord.gameObject);
        lord=null;
        exit.gameObject.SetActive(true);
        hall.Open(true);
    }

    void Update()
    {
        if(loading || RestHall.Active || hall.ClosedFrame==Time.frameCount || Time.timeScale<=0 || !hero) return;
        if (Remaining == 0 && arena.Cleared) ActivateBoss();
        if (!Client && exit && exit.gameObject.activeSelf &&
            Vector2.Distance(hero.transform.position,exit.transform.position)<=2.5f && PlayerInputReader.TryInteract()) Enter();
    }

    void ActivateBoss()
    {
        if(lord && !lord.gameObject.activeSelf)
        {
            lord.gameObject.SetActive(true);
            lord.EquipScythe();
            lord.GetComponent<Health>().Died+=()=>{
                if (Floor == Titles.Length - 1) TowerAscentManager.UnlockTowerMode();
                bag.AddCoins(20+5*Floor);
                if (exit) exit.gameObject.SetActive(true);
            };
        }

    }

    internal void Enter()
    {
        if(Client || loading || !hero || !exit || !hall || !exit.gameObject.activeSelf || Remaining>0 ||
            Vector2.Distance(hero.transform.position,exit.transform.position)>2.5f) return;
        if (Floor == Titles.Length-1) Advance();
        else hall.Open();
    }

    internal void ApplyCampaign(int kills, bool cleared, bool inside, byte phase)
    {
        if (!Client || !exit || !hall) return;
        for (int i=0; i<guards.Count; i++)
        {
            if ((kills & (1<<i)) == 0 || !guards[i]) continue;
            if (!guards[i].gameObject.activeSelf) Destroy(guards[i].gameObject);
            else guards[i].SyncHealth(0);
            guards[i] = null;
        }
        mask |= kills;
        arena.SyncPhase(phase);
        if (Remaining == 0 && arena.Cleared) ActivateBoss();
        if (cleared && !exit.gameObject.activeSelf)
        {
            if (lord && lord.TryGetComponent(out Health bossHp)) bossHp.SyncHealth(0);
            exit.gameObject.SetActive(true);
        }
        if (inside && !RestHall.Active)
        {
            GridInventoryUI.Instance?.SetOpen(false);
            hall.Open();
        }
        else if (!inside && RestHall.Active) hall.Close();
    }

    internal void Advance()
    {
        if (loading || Client || !GameManager.Instance || !exit || !exit.gameObject.activeSelf) return;
        if (Floor == Titles.Length-1)
        {
            if (!Application.CanStreamedLevelBeLoaded(MainMenuManager.Tower))
            {
                Debug.LogError("Thieu TowerHardMode trong Build Profiles.");
                return;
            }
            PrepareAscent();
            MainMenuManager.Load(MainMenuManager.Tower);
            return;
        }
        ChangeFloor(Floor+1);
    }

    internal void PrepareAscent()
    {
        loading=true;
        if (hall && RestHall.Active) hall.Close();
        GridInventoryUI.Instance?.SetOpen(false);
        CheckpointShrine.ForgetSpawn();
        TowerAscentManager.UnlockTowerMode();
        TowerAscentManager.Carry(bag);
    }

    internal void ChangeFloor(int next)
    {
        if (loading || !GameManager.Instance || !bag || next<0 || next>=Titles.Length) return;
        loading=true;
        GridInventoryUI.Instance?.SetOpen(false);
        if (hall && RestHall.Active) hall.Close();
        gold=bag.Coins; keys=bag.Keys; defeated=0;
        Floor=next;
        resumeRoom=restoreBag=false;
        CheckpointShrine.ForgetSpawn();
        GameManager.Instance.RestartLevelFromNetwork();
    }

    void OnGUI()
    {
        if(Time.timeScale<=0 || !hero || !exit) return;
        string status;
        if (arena && arena.Status.Length > 0) status = arena.Status;
        else if(Remaining>0)
        {
            var nearest=guards.Where(h=>h && h.Current>0).OrderBy(h=>Mathf.Abs(h.transform.position.x-hero.transform.position.x)).First();
            status=$"Còn {Remaining} lính  ·  "+(nearest.transform.position.x<hero.transform.position.x?"←":"→");
        }
        else status=exit.gameObject.activeSelf ? (Client ? "Chờ chủ phòng vào cổng" : Floor == Titles.Length-1 ? "E  ·  Leo Tháp" : "E  ·  Phòng nghỉ") : Lords[Floor]+"  →";
        float w=Mathf.Min(310,Screen.width*.35f);
        var style=new GUIStyle(GUI.skin.box){fontSize=Mathf.Clamp((int)(w/18),10,17),alignment=TextAnchor.MiddleCenter};
        style.normal.textColor=new Color(1,.86f,.58f);
        GUI.Box(new Rect(Screen.width-w-16,15,w,58),$"{Floor+1}/5    {Titles[Floor]}\n{status}",style);
    }
}
