using System;
using DungeonDACN.Inventory;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class HubProgressionManager : MonoBehaviour
{
    [Serializable]
    public struct MapEntry
    {
        [Min(1)] public int mapIndex;
        public string displayName, sceneName, subtitle;
    }

    [Serializable]
    struct PlayerState
    {
        public int hp, maxHp, coins, keys, staff, spentPotions;
        public string items;
    }

    public const string Room = "RestRoom";
    // A single slot, committed only by the room. Never serialize live combat progress.
    const string Slot = "Hub.rest.v2";
    [Serializable]
    sealed class SaveData
    {
        public RoguelikeRoute route;
        public PlayerState player;
        public string target;
        public int seed;
        public Vector3 roomPosition;
        public bool hasPosition;
    }

    static SaveData ReadSlot()
    {
        try
        {
            SaveData data;
            if (PlayerPrefs.HasKey(Slot))
                data = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(Slot));
            else if (PlayerPrefs.HasKey("Hub.v1.room"))
                data = new SaveData {
                    player = JsonUtility.FromJson<PlayerState>(PlayerPrefs.GetString("Hub.v1.room")),
                    route = JsonUtility.FromJson<RoguelikeRoute>(PlayerPrefs.GetString("Hub.route.v1","{}")),
                    target = Room, seed = Environment.TickCount
                };
            else return null;
            if (data?.route == null || data.player.hp <= 0 || data.player.maxHp < data.player.hp ||
                !GridInventoryManager.ValidSnapshot(data.player.items)) return null;
            return data;
        }
        catch (ArgumentException) { return null; }
    }

    public static bool HasSave => ReadSlot() != null;

    internal static bool TryResume()
    {
        var data = ReadSlot();
        if (data == null || !Application.CanStreamedLevelBeLoaded(Room)) return false;
        var hub = Ensure();
        if (hub.Loading) return false;
        hub.SetRoute(data.route);
        string target = data.target;
        if (string.IsNullOrEmpty(target) || (!hub.IsMap(target) && target != MainMenuManager.Tower) ||
            !Application.CanStreamedLevelBeLoaded(target)) target = Room;
        hub.state = data.player;
        hub.roomSpawn = target == Room && data.hasPosition ? data.roomPosition : (Vector3?)null;
        hub.destination = target;
        hub.returning = false;
        hub.Loading = true;
        RealmMap.StartRun(data.seed);
        if (target == MainMenuManager.Tower) TowerAscentManager.Carry(null);
        hub.Travel();
        return true;
    }

    Vector3? roomSpawn;
    public static HubProgressionManager Instance { get; private set; }

    [Header("Phòng nghỉ và tên hiển thị")]
    public string restRoomSceneName = Room;
    public MapEntry[] maps = DefaultMaps();
    public bool unlockAllForDemo;
    readonly System.Random random = new System.Random();
    RoguelikeRoute route;
    public bool Loading { get; private set; }
    public bool TowerOpen => TowerAscentManager.IsUnlocked || route.Finished;
    public bool Finished => route.Finished;
    public int Total => route.order.Count;
    public int Step => Mathf.Min(route.cleared + 1, Total);
    // The current room has five physical gates. Reuse gate 1 for additional scenes.
    public int NextObjective
    {
        get
        {
            int id = RoguelikeRoute.Number(route.Next);
            return id >= 1 && id <= 5 ? id : 1;
        }
    }

    void SetRoute(RoguelikeRoute saved)
    {
        route = saved ?? new RoguelikeRoute();
        var scenes = new System.Collections.Generic.List<string>();
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
            scenes.Add(System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i)));
        route.Sync(scenes, random);
        if (Total == 0) Debug.LogError("Không có scene Map_<số> trong Build Profiles.");
    }

    bool CommitRoom(Health hp, string target)
    {
        if (SceneManager.GetActiveScene().name != restRoomSceneName || !hp ||
            hp.gameObject.scene != SceneManager.GetActiveScene() || state.maxHp <= 0) return false;
        var data = new SaveData {
            player = state, route = route, target = target, seed = RealmMap.RunSeed,
            roomPosition = hp.transform.position, hasPosition = true
        };
        PlayerPrefs.SetString(Slot, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
        return true;
    }

    PlayerState state;
    string destination;
    bool initialized;
    bool returning;

    static MapEntry[] DefaultMaps()
    {
        var entries = new MapEntry[RealmLayout.Scenes.Length];
        for (int i = 0; i < entries.Length; i++)
            entries[i] = new MapEntry {
                mapIndex = i + 1, sceneName = RealmLayout.Scenes[i], displayName = RealmLayout.Titles[i],
                subtitle = RealmLayout.Wings[i, 0] + " / " + RealmLayout.Wings[i, 1]
            };
        return entries;
    }

    public MapEntry GetMap(int index)
    {
        if (maps != null && index >= 1)
            foreach (var entry in maps)
                if (entry.mapIndex == index) return entry;
        return default;
    }

    public MapEntry PortalTarget(int slot)
    {
        if (slot != NextObjective || Finished) return GetMap(slot);
        if (maps != null)
            foreach (var entry in maps)
                if (entry.sceneName == route.Next) return entry;
        return new MapEntry {
            mapIndex = RoguelikeRoute.Number(route.Next), sceneName = route.Next,
            displayName = RoguelikeRoute.Label(route.Next), subtitle = "Khám phá"
        };
    }

    public bool IsMapUnlocked(int slot) =>
        (Total > 0 && slot == NextObjective) ||
        (unlockAllForDemo && route.order.Contains(GetMap(slot).sceneName));

    // Chi tao bo quan ly khi choi truc tiep mot ban do, khong chen vao chien dich cu.
    internal static HubProgressionManager Ensure()
    {
        if (!Instance) new GameObject(nameof(HubProgressionManager)).AddComponent<HubProgressionManager>();
        return Instance;
    }

    void Awake()
    {
        if (Instance && Instance != this)
        {
            // Uu tien cau hinh trong phong khi vao tu ban do mo truc tiep.
            Instance.maps = maps;
            Instance.unlockAllForDemo = unlockAllForDemo;
            Instance.restRoomSceneName = restRoomSceneName;
            Destroy(gameObject);
            return;
        }
        Instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
        SetRoute(ReadSlot()?.route);
        SceneManager.sceneLoaded += OnLoaded;
    }

    void OnDestroy()
    {
        if (Instance != this) return;
        SceneManager.sceneLoaded -= OnLoaded;
        Instance = null;
    }

    void Start()
    {
        if (!initialized && !Loading && Instance == this) ApplyState(SceneManager.GetActiveScene());
    }

    void OnLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;
        Loading = false;
        if (scene.name != MainMenuManager.FirstRoom && scene.name != restRoomSceneName && !IsMap(scene.name) && scene.name != destination)
        {
            Destroy(gameObject);
            return;
        }
        // Lan dau khoi dong, doi Start de tui do khoi tao xong.
        if (initialized || GridInventoryManager.Instance) ApplyState(scene);
    }

    bool IsMap(string scene) => route.order.Contains(scene);

    static Health FindHero(Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            var motor = root.GetComponentInChildren<PlayerMovement>();
            if (motor && motor.TryGetComponent(out Health hp)) return hp;
        }
        return null;
    }

    void ApplyState(Scene scene)
    {
        initialized = true;
        if (scene.name == MainMenuManager.FirstRoom)
        {
            // Keep the previous save until the new run reaches RestRoom.
            SetRoute(new RoguelikeRoute());
            if (route.order.Remove(RealmLayout.Scenes[0])) route.order.Insert(0, RealmLayout.Scenes[0]);
            RealmMap.StartRun(random.Next());
            state = default;
            destination = null;
            returning = false;
            roomSpawn = null;
            RestHall.Power = 0;
            if (GridInventoryManager.Instance) GridInventoryManager.Instance.Restore(null);
            return;
        }
        bool room = scene.name == restRoomSceneName;
        bool transfer = destination == scene.name;
        destination = null;
        var hp = FindHero(scene);
        if (!hp)
        {
            if (room) return; // RestRoomController spawns fallback Player right after scene load.
            Debug.LogError($"Khong tim thay PlayerMovement va Health trong {scene.name}.");
            return;
        }
        if (!hp.TryGetComponent(out PlayerInventory wallet))
            wallet = hp.gameObject.AddComponent<PlayerInventory>();
        if (!transfer && room)
        {
            var saved = ReadSlot();
            state = saved?.player ?? default;
            if (saved != null)
            {
                SetRoute(saved.route);
                RealmMap.StartRun(saved.seed);
            }
            else
            {
                RestHall.Power = 0;
                if (GridInventoryManager.Instance) GridInventoryManager.Instance.Restore(null);
            }
        }
        if (room && roomSpawn.HasValue)
        {
            hp.transform.position = roomSpawn.Value;
            roomSpawn = null;
        }
        if (state.maxHp > 0)
        {
            RestHall.Power = Mathf.Clamp(state.staff, 0, 10);
            var grid = GridInventoryManager.Instance;
            if (grid && !string.IsNullOrEmpty(state.items) && grid.Capture() != state.items)
                grid.Restore(state.items);
            wallet.RestoreWallet(state.keys, state.coins);
            hp.RestoreVitals(state.hp, state.maxHp);
            if (hp.TryGetComponent(out PlayerPotions potions)) potions.Restore(state.spentPotions);
        }
        if (room && returning) SaveRoom(hp);
        returning = false;
    }

    bool Capture(Health hp)
    {
        if (!hp || hp.Current <= 0) return false;
        var bag = hp.GetComponent<PlayerInventory>();
        var grid = GridInventoryManager.Instance;
        state = new PlayerState {
            hp = hp.Current, maxHp = hp.MaxHealth, coins = bag ? bag.Coins : 0,
            spentPotions = hp.TryGetComponent(out PlayerPotions potions) ? potions.Spent : 0,
            keys = bag ? bag.Keys : 0, staff = RestHall.Power, items = grid ? grid.Capture() : null
        };
        return true;
    }

    internal bool SaveRoom(Health hp)
    {
        return !Loading && SceneManager.GetActiveScene().name == restRoomSceneName &&
            Capture(hp) && CommitRoom(hp, restRoomSceneName);
    }

    bool Prepare(string target)
    {
        if (Loading) return false;
        if (string.IsNullOrWhiteSpace(target) || !Application.CanStreamedLevelBeLoaded(target))
        {
            Debug.LogError($"Can them va bat scene '{target}' trong Build Profiles > Scene List.");
            return false;
        }
        var hp = FindHero(SceneManager.GetActiveScene());
        if (!Capture(hp))
        {
            Debug.LogWarning("Khong the qua cong khi thieu Player hoac Player da het mau.");
            return false;
        }
        // Snapshot the exact inventory and vitals before crossing the portal.
        if (target != restRoomSceneName && hp.gameObject.scene.name != MainMenuManager.FirstRoom &&
            !CommitRoom(hp, target)) return false;
        destination = target;
        Loading = true;
        return true;
    }

    void Travel()
    {
        CheckpointShrine.ForgetSpawn();
        if (GridInventoryUI.Instance) GridInventoryUI.Instance.SetOpen(false);
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneFader.LoadScene(destination);
    }

    public static int RoomsSinceLastBoss;
    public static bool PendingBossRoom;

    public void CompleteMapAndReturnToRestRoom()
    {
        string scene = SceneManager.GetActiveScene().name;
        if (!IsMap(scene))
        {
            Debug.LogError($"Không tìm thấy {scene} trong danh sách map của lượt chơi.");
            return;
        }
        RoomsSinceLastBoss++;
        if (RoomsSinceLastBoss >= 3 && Application.CanStreamedLevelBeLoaded("BossRoom"))
            PendingBossRoom = true;

        // Always visit RestRoom first; after 3 maps, the RestRoom exit portal leads into BossRoom.
        if (!Prepare(restRoomSceneName)) return;
        if (route.Complete(scene) && Finished) TowerAscentManager.UnlockTowerMode();
        returning = true;
        Travel();
    }

    public void EnterMap(int slot)
    {
        if (Loading || !IsMapUnlocked(slot)) return;
        bool restart = Finished && slot == NextObjective;
        if (restart)
        {
            route.Restart(random);
            RealmMap.StartRun(random.Next());
        }
        string target = restart || slot == NextObjective ? route.Next : GetMap(slot).sceneName;
        if (!Prepare(target))
        {
            if (restart) route.cleared = Total;
            return;
        }

        Travel();
    }

    public void EnterTower()
    {
        if (!TowerOpen || !Prepare(MainMenuManager.Tower)) return;
        // Vi da nap tui tien theo gia tri tuyet doi, khong cong lan hai trong Start cua thap.
        TowerAscentManager.Carry(null);
        Travel();
    }
}
