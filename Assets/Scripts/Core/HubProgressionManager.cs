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
        [Range(1, 5)] public int mapIndex;
        public string displayName, sceneName, subtitle;
    }

    [Serializable]
    struct PlayerState
    {
        public int hp, maxHp, coins, keys, staff, vitality, dash, baseHp;
        public string items;
    }

    public const string Room = "RestRoom";
    const string Highest = "Hub.v1.highest";
    const string CompletionMask = "Hub.v2.completed";
    const int AllMaps = 0b11111;
    const string Cleared = "Hub.v1.last";
    const string RoomSave = "Hub.v1.room";
    const string MapSave = "Hub.v1.checkpoint.";
    public static HubProgressionManager Instance { get; private set; }

    [Header("Phong nghi va nam ban do")]
    public string restRoomSceneName = Room;
    public MapEntry[] maps = DefaultMaps();
    public bool unlockAllForDemo;
    int completed;
    public int CompletedCount { get; private set; }
    public int lastClearedMap { get; private set; }
    public bool Loading { get; private set; }
    public bool TowerOpen => completed == AllMaps;

    public int Vitality { get; private set; }
    public int DashLevel { get; private set; }
    public int VitalityPrice => 20 + 10 * Vitality;
    public int DashPrice => 20 + 10 * DashLevel;
    int baseHp;
    PlayerState state;
    string destination;
    bool initialized;
    bool returning;

    static MapEntry[] DefaultMaps()
    {
        var entries = new MapEntry[5];
        for (int i = 0; i < entries.Length; i++)
            entries[i] = new MapEntry {
                mapIndex = i + 1, sceneName = RealmLayout.Scenes[i], displayName = RealmLayout.Titles[i],
                subtitle = RealmLayout.Wings[i, 0] + " / " + RealmLayout.Wings[i, 1]
            };
        return entries;
    }

    public MapEntry GetMap(int index)
    {
        if (maps != null && index >= 1 && index <= 5)
            foreach (var entry in maps)
                if (entry.mapIndex == index) return entry;
        return default;
    }

    public bool HasCleared(int index) =>
        index >= 1 && index <= 5 && (completed & (1 << (index - 1))) != 0;

    public void EnterRandomMap()
    {
        if (Loading) return;
        // Rut deu trong cac map con lai. Khi du nam dau an, cong vao cho phep choi lai.
        int pick = UnityEngine.Random.Range(0, TowerOpen ? 5 : 5 - CompletedCount);
        for (int i = 1; i <= 5; i++)
        {
            if (!TowerOpen && HasCleared(i)) continue;
            if (pick-- != 0) continue;
            EnterMap(i);
            return;
        }
    }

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
        // Ban luu cu mo cong theo thu tu, vi du mo cong 4 nghia la da qua 1, 2, 3.
        int previous = Mathf.Clamp(PlayerPrefs.GetInt(Highest, 1), 1, 6) - 1;
        completed = PlayerPrefs.GetInt(CompletionMask, (1 << previous) - 1) & AllMaps;
        for (int i = 1; i <= 5; i++)
            if (HasCleared(i)) CompletedCount++;
        lastClearedMap = Mathf.Clamp(PlayerPrefs.GetInt(Cleared), 0, 5);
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
        if (!initialized && Instance == this) ApplyState(SceneManager.GetActiveScene());
    }

    void OnLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;
        Loading = false;
        if (scene.name != restRoomSceneName && !IsMap(scene.name) && scene.name != destination)
        {
            Destroy(gameObject);
            return;
        }
        // Lan dau khoi dong, doi Start de tui do khoi tao xong.
        if (initialized || GridInventoryManager.Instance) ApplyState(scene);
    }

    bool IsMap(string scene)
    {
        if (maps != null)
            foreach (var entry in maps)
                if (entry.sceneName == scene) return true;
        return false;
    }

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
        bool room = scene.name == restRoomSceneName;
        bool transfer = destination == scene.name;
        destination = null;
        var hp = FindHero(scene);
        if (!hp)
        {
            Debug.LogError($"Khong tim thay PlayerMovement va Health trong {scene.name}.");
            return;
        }
        if (!hp.TryGetComponent(out PlayerInventory wallet))
            wallet = hp.gameObject.AddComponent<PlayerInventory>();
        if (!transfer)
        {
            bool respawn = CheckpointShrine.TryGetRespawnPoint(scene.buildIndex, out _);
            string key = room ? RoomSave : MapSave + scene.name;
            if ((room || respawn) && PlayerPrefs.HasKey(key))
            {
                try { state = JsonUtility.FromJson<PlayerState>(PlayerPrefs.GetString(key)); }
                catch (ArgumentException) { Debug.LogWarning("Ban luu phong nghi khong hop le."); }
            }
        }
        var grid = GridInventoryManager.Instance;
        if (state.maxHp > 0)
        {
            RestHall.Power = Mathf.Clamp(state.staff, 0, 10);
            if (grid && !string.IsNullOrEmpty(state.items) && grid.Capture() != state.items)
                grid.Restore(state.items);
            wallet.RestoreWallet(state.keys, state.coins);
            Vitality = Mathf.Clamp(state.vitality, 0, 5);
            DashLevel = Mathf.Clamp(state.dash, 0, 5);
            baseHp = state.baseHp > 0 ? state.baseHp : Mathf.Max(1, state.maxHp - (grid ? grid.Stats.BonusMaxHp : 0));
            int max = baseHp + Vitality * 10 + (grid ? grid.Stats.BonusMaxHp : 0);
            hp.RestoreVitals(state.hp, max);
        }
        else baseHp = hp.MaxHealth;
        if (grid) grid.BindHubHealth(hp, baseHp + Vitality * 10);
        if (room && returning) SaveRoom(hp);
        returning = false;
    }

    public string Train(Health hero, bool dash)
    {
        if (!hero || Loading || hero.gameObject.scene.name != restRoomSceneName ||
            !hero.TryGetComponent(out PlayerInventory wallet)) return "Không thể nâng cấp";
        if ((dash ? DashLevel : Vitality) >= 5) return "Đã đạt cấp tối đa";
        if (!wallet.SpendCoins(dash ? DashPrice : VitalityPrice)) return "Không đủ vàng";
        if (dash)
        {
            DashLevel++;
            return $"Lướt +{DashLevel}  ·  Hồi nhanh hơn";
        }
        Vitality++;
        var grid = GridInventoryManager.Instance;
        if (grid) grid.BindHubHealth(hero, baseHp + Vitality * 10);
        else hero.SetMaxHealth(hero.MaxHealth + 10, false);
        hero.Heal(10);
        return $"Sinh lực +{Vitality}  ·  {hero.MaxHealth} máu tối đa";
    }

    bool Capture(Health hp)
    {
        if (!hp || hp.Current <= 0) return false;
        var bag = hp.GetComponent<PlayerInventory>();
        var grid = GridInventoryManager.Instance;
        state = new PlayerState {
            vitality = Vitality, dash = DashLevel, baseHp = baseHp,
            hp = hp.Current, maxHp = hp.MaxHealth, coins = bag ? bag.Coins : 0,
            keys = bag ? bag.Keys : 0, staff = RestHall.Power, items = grid ? grid.Capture() : null
        };
        return true;
    }

    internal void SaveMapCheckpoint(Health hp)
    {
        if (!hp || !IsMap(hp.gameObject.scene.name) || !Capture(hp)) return;
        state.hp = state.maxHp;
        PlayerPrefs.SetString(MapSave + hp.gameObject.scene.name, JsonUtility.ToJson(state));
    }

    internal bool SaveRoom(Health hp)
    {
        if (Loading || SceneManager.GetActiveScene().name != restRoomSceneName || !Capture(hp)) return false;
        PlayerPrefs.SetString(RoomSave, JsonUtility.ToJson(state));
        CheckpointShrine.SaveRoom(hp.transform.position);
        return true;
    }

    bool Prepare(string target)
    {
        if (Loading) return false;
        if (string.IsNullOrWhiteSpace(target) || !Application.CanStreamedLevelBeLoaded(target))
        {
            Debug.LogError($"Can them va bat scene '{target}' trong Build Profiles > Scene List.");
            return false;
        }
        if (!Capture(FindHero(SceneManager.GetActiveScene())))
        {
            Debug.LogWarning("Khong the qua cong khi thieu Player hoac Player da het mau.");
            return false;
        }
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
        SceneManager.LoadScene(destination, LoadSceneMode.Single);
    }

    public void CompleteMapAndReturnToRestRoom(int clearedMapIndex)
    {
        if (clearedMapIndex < 1 || clearedMapIndex > 5 || !Prepare(restRoomSceneName)) return;
        lastClearedMap = clearedMapIndex;
        if (!HasCleared(clearedMapIndex))
        {
            completed |= 1 << (clearedMapIndex - 1);
            CompletedCount++;
        }
        PlayerPrefs.SetInt(CompletionMask, completed);
        PlayerPrefs.SetInt(Cleared, lastClearedMap);
        if (TowerOpen) TowerAscentManager.UnlockTowerMode();
        PlayerPrefs.Save();
        returning = true;
        Travel();
    }

    public void EnterMap(int mapIndex)
    {
        if (mapIndex < 1 || mapIndex > 5 || (!unlockAllForDemo && !TowerOpen && HasCleared(mapIndex))) return;
        if (Prepare(GetMap(mapIndex).sceneName)) Travel();
    }

    public void EnterTower()
    {
        if (!TowerOpen || !Prepare(MainMenuManager.Tower)) return;
        // Vi da nap tui tien theo gia tri tuyet doi, khong cong lan hai trong Start cua thap.
        TowerAscentManager.Carry(null);
        Travel();
    }
}
