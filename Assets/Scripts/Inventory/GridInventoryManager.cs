using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonDACN.Inventory
{
    public struct BagComputedStats
    {
        public int BonusDamage;
        public int BonusMaxHp;
        public float PotionHealPercent;
        public float BonusMoveSpeed;
        public float AttackSpeedPercent;
        public float CritChancePercent;
        public float KnockbackBonus;

        public int BurnDamage;
        public int LifeStealAmount;
        public int LightningDamage;

        public bool HasHealingPulse;
        public int HealingPulseValue;
        public float HealingPulseCooldown;

        public bool HasShockwave;
        public int ShockwaveDamage;
        public float ShockwaveCooldown;

        public int ActiveSynergiesCount;
    }

    /// <summary>
    /// Manages the 2D polyomino backpack grid (4x4 initial, expandable up to 5x6),
    /// Synergy Tiles, adjacency bonuses, item merging/upgrading, and periodic procs.
    /// </summary>
    public class GridInventoryManager : MonoBehaviour
    {
        public const int MaxCols = 6;
        public const int MaxRows = 5;
        public const int ExpandSlotCost = 10;

        public static GridInventoryManager Instance { get; private set; }

        readonly bool[,] _unlockedCells = new bool[MaxCols, MaxRows];
        readonly bool[,] _synergyTiles = new bool[MaxCols, MaxRows];
        readonly BagItemInstance[,] _grid = new BagItemInstance[MaxCols, MaxRows];
        readonly List<BagItemInstance> _allItems = new();

        public BagComputedStats Stats { get; private set; }
        public IReadOnlyList<BagItemInstance> AllItems => _allItems;
        public int UnlockedCount { get; private set; }

        public event Action InventoryChanged;
        public event Action<string> ProcTriggered;

        int _basePlayerMaxHp = -1;
        float _nextHealProcTime;
        float _nextShockwaveProcTime;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("GridInventoryManager");
            go.AddComponent<GridInventoryManager>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            InitializeGrid();
            if (!LoadFromPrefs())
                PopulateStarterItems();
            RecalculateStats();
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        [Serializable] class Slot { public string id; public int x,y,rotation; }
        [Serializable] class Snapshot { public int slots; public Slot[] items; }

        internal static bool ValidSnapshot(string json)
        {
            if (string.IsNullOrEmpty(json)) return true;
            var data = JsonUtility.FromJson<Snapshot>(json);
            if (data?.items == null || data.slots < 0 || data.slots > MaxCols * MaxRows) return false;
            foreach (var item in data.items)
                if (item == null || string.IsNullOrEmpty(item.id) || item.x < -1 || item.x >= MaxCols ||
                    (item.x >= 0 && (item.y < 0 || item.y >= MaxRows))) return false;
            return true;
        }

        public string Capture()
        {
            var data=new Snapshot{slots=UnlockedCount,items=new Slot[_allItems.Count]};
            for(int i=0;i<_allItems.Count;i++)
            {
                var item=_allItems[i];
                data.items[i]=new Slot{id=item.Def.Id,x=item.IsInBag?item.GridX:-1,y=item.GridY,rotation=item.Rotation};
            }
            return JsonUtility.ToJson(data);
        }

        const string InventorySaveKey = "Dungeon_GridInventory_Save";

        public void SaveToPrefs()
        {
            PlayerPrefs.SetString(InventorySaveKey, Capture());
            PlayerPrefs.Save();
        }

        internal bool LoadFromPrefs()
        {
            string json = PlayerPrefs.GetString(InventorySaveKey, string.Empty);
            if (string.IsNullOrEmpty(json)) return false;
            Restore(json);
            return true;
        }

        public void Restore(string json)
        {
            var data=string.IsNullOrEmpty(json)?null:JsonUtility.FromJson<Snapshot>(json);
            InitializeGrid();
            _allItems.Clear();
            if(data?.items==null) PopulateStarterItems();
            else
            {
                for(int i=16;i<Mathf.Min(data.slots,MaxCols*MaxRows);i++) TryExpandNextSlot(true);
                foreach(var slot in data.items)
                {
                    var item=CreateInstance(slot.id);
                    if(item!=null && slot.x>=0) PlaceItem(item,slot.x,slot.y,slot.rotation);
                }
            }
            RecalculateStats();
            InventoryChanged?.Invoke();
        }

        void InitializeGrid()
        {
            UnlockedCount = 0;
            for (int x = 0; x < MaxCols; x++)
            {
                for (int y = 0; y < MaxRows; y++)
                {
                    // Start with 4x4 unlocked (cols 0..3, rows 0..3)
                    bool unlocked = x < 4 && y < 4;
                    _unlockedCells[x, y] = unlocked;
                    if (unlocked) UnlockedCount++;
                    _grid[x, y] = null;
                }
            }

            // Highlighted Synergy Tiles on the grid
            _synergyTiles[1, 1] = true;
            _synergyTiles[2, 2] = true;
            _synergyTiles[4, 1] = true;
            _synergyTiles[3, 3] = true;
            _synergyTiles[5, 2] = true;
        }

        void PopulateStarterItems()
        {
            _allItems.Clear();

            // Place Knight's Blade + Ember Charm in bag to demonstrate immediate synergy
            var blade = CreateInstance("knight_blade");
            PlaceItem(blade, 0, 0, 0);

            var ember = CreateInstance("ember_charm");
            PlaceItem(ember, 1, 1, 0); // On Synergy Tile AND adjacent to Knight's Blade

            // Put a few basic items in Stash so player can rotate & arrange right away
            AddToStash("vampire_fang");
            AddToStash("swift_dagger");
            AddToStash("aegis_core");
            AddToStash("thunder_sigil");
        }

        public BagItemInstance CreateInstance(string defId)
        {
            var def = BagItemCatalog.Get(defId);
            if (def == null) return null;
            var inst = new BagItemInstance
            {
                InstanceId = Guid.NewGuid().ToString("N").Substring(0, 8),
                Def = def,
                IsInBag = false
            };
            _allItems.Add(inst);
            return inst;
        }

        public BagItemInstance AddToStash(string defId)
        {
            var inst = CreateInstance(defId);
            if (inst != null)
                InventoryChanged?.Invoke();
            return inst;
        }

        public BagItemInstance AddRandomItemToStash()
        {
            var def = BagItemCatalog.GetRandom();
            if (def == null) return null;
            var inst = AddToStash(def.Id);
            if (inst != null)
                ProcTriggered?.Invoke($"Nhặt được {def.DisplayName}");
            return inst;
        }

        /// <summary>
        /// Attempts to automatically place an item into the first available unlocked grid slot
        /// across all 4 rotations.
        /// </summary>
        public bool TryAutoPlaceItem(BagItemInstance item)
        {
            if (item == null || item.Def == null) return false;
            for (int rot = 0; rot < 4; rot++)
            {
                for (int y = 0; y < MaxRows; y++)
                {
                    for (int x = 0; x < MaxCols; x++)
                    {
                        if (CanPlaceItem(item, x, y, rot))
                        {
                            return PlaceItem(item, x, y, rot);
                        }
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// Picks up a world item: auto-places it in the grid if space exists,
        /// otherwise leaves it in the pending/staging area for manual arrangement.
        /// </summary>
        public BagItemInstance PickupItem(BagItemDefinition def, out bool autoPlaced)
        {
            autoPlaced = false;
            if (def == null) return null;
            var inst = CreateInstance(def.Id);
            if (inst == null) return null;

            autoPlaced = TryAutoPlaceItem(inst);
            if (autoPlaced)
            {
                ProcTriggered?.Invoke($"Đã xếp {def.DisplayName} vào túi đồ");
            }
            else
            {
                InventoryChanged?.Invoke();
                ProcTriggered?.Invoke($"Túi đồ đầy! Hãy xếp {def.DisplayName}.");
            }
            return inst;
        }

        /// <summary>
        /// Removes and returns all items currently waiting in the pending/staging area (!IsInBag).
        /// </summary>
        public List<BagItemInstance> ExtractPendingItems()
        {
            var pending = new List<BagItemInstance>();
            for (int i = _allItems.Count - 1; i >= 0; i--)
            {
                var item = _allItems[i];
                if (!item.IsInBag)
                {
                    pending.Add(item);
                    _allItems.RemoveAt(i);
                }
            }
            if (pending.Count > 0)
            {
                pending.Reverse();
                InventoryChanged?.Invoke();
            }
            return pending;
        }

        public bool IsCellUnlocked(int x, int y) =>
            x >= 0 && x < MaxCols && y >= 0 && y < MaxRows && _unlockedCells[x, y];

        public bool IsSynergyTile(int x, int y) =>
            x >= 0 && x < MaxCols && y >= 0 && y < MaxRows && _synergyTiles[x, y];

        public BagItemInstance GetItemAt(int x, int y) =>
            (x >= 0 && x < MaxCols && y >= 0 && y < MaxRows) ? _grid[x, y] : null;

        public bool CanPlaceItem(BagItemInstance item, int originX, int originY, int rotation)
        {
            if (item == null || item.Def == null) return false;
            var cells = item.Def.GetRotatedCells(rotation);
            for (int i = 0; i < cells.Length; i++)
            {
                int gx = originX + cells[i].x;
                int gy = originY + cells[i].y;
                if (!IsCellUnlocked(gx, gy)) return false;
                var existing = _grid[gx, gy];
                if (existing != null && existing != item) return false;
            }
            return true;
        }

        public bool PlaceItem(BagItemInstance item, int originX, int originY, int rotation)
        {
            if (!CanPlaceItem(item, originX, originY, rotation)) return false;

            ClearItemFromGrid(item);
            item.GridX = originX;
            item.GridY = originY;
            item.Rotation = ((rotation % 4) + 4) % 4;
            item.IsInBag = true;

            var cells = item.GetCells();
            for (int i = 0; i < cells.Length; i++)
                _grid[originX + cells[i].x, originY + cells[i].y] = item;

            RecalculateStats();
            return true;
        }

        public void MoveToStash(BagItemInstance item)
        {
            if (item == null) return;
            ClearItemFromGrid(item);
            item.IsInBag = false;
            item.GridX = -1;
            item.GridY = -1;
            RecalculateStats();
            InventoryChanged?.Invoke();
        }

        public bool RemoveItem(BagItemInstance item)
        {
            if (item == null) return false;
            ClearItemFromGrid(item);
            bool removed = _allItems.Remove(item);
            if (removed)
                RecalculateStats();
            return removed;
        }

        void ClearItemFromGrid(BagItemInstance item)
        {
            for (int x = 0; x < MaxCols; x++)
            {
                for (int y = 0; y < MaxRows; y++)
                {
                    if (_grid[x, y] == item)
                        _grid[x, y] = null;
                }
            }
        }

        public bool CanExpandSlot() => UnlockedCount < MaxCols * MaxRows;

        public bool TryExpandNextSlot(bool bypassCost = false)
        {
            if (!CanExpandSlot()) return false;

            if (!bypassCost)
            {
                var inv = FindAnyObjectByType<PlayerInventory>();
                if (inv == null || !inv.SpendCoins(ExpandSlotCost))
                    return false;
            }

            // Expand row 4 first (cols 0..3 -> 5x4), then col 4 (5x5), then col 5 (5x6)
            for (int x = 0; x < MaxCols; x++)
            {
                for (int y = 0; y < MaxRows; y++)
                {
                    if (!_unlockedCells[x, y])
                    {
                        _unlockedCells[x, y] = true;
                        UnlockedCount++;
                        InventoryChanged?.Invoke();
                        return true;
                    }
                }
            }
            return false;
        }

        public void RecalculateStats()
        {
            var stats = new BagComputedStats();
            var dirs = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

            foreach (var item in _allItems)
            {
                item.ActiveSynergyLinks = 0;
                item.OnSynergyTile = false;
                if (!item.IsInBag) continue;

                var cells = item.GetCells();
                var uniqueNeighbors = new HashSet<BagItemInstance>();

                for (int i = 0; i < cells.Length; i++)
                {
                    int gx = item.GridX + cells[i].x;
                    int gy = item.GridY + cells[i].y;

                    if (IsSynergyTile(gx, gy))
                        item.OnSynergyTile = true;

                    for (int d = 0; d < dirs.Length; d++)
                    {
                        var neighbor = GetItemAt(gx + dirs[d].x, gy + dirs[d].y);
                        if (neighbor != null && neighbor != item)
                            uniqueNeighbors.Add(neighbor);
                    }
                }

                float mult = item.OnSynergyTile ? 1.5f : 1f;

                stats.BonusDamage += Mathf.RoundToInt(item.Def.BonusDamage * mult);
                stats.BonusMaxHp += Mathf.RoundToInt(item.Def.BonusMaxHp * mult);
                stats.PotionHealPercent += item.Def.PotionHealPercent * mult;
                stats.BonusMoveSpeed += item.Def.BonusMoveSpeed * mult;
                stats.AttackSpeedPercent += item.Def.AttackSpeedPercent * mult;
                stats.CritChancePercent += item.Def.CritChancePercent * mult;
                stats.KnockbackBonus += item.Def.KnockbackBonus * mult;

                switch (item.Def.OnHitEffect)
                {
                    case OnHitEffectType.Burn:
                        stats.BurnDamage += Mathf.RoundToInt(item.Def.OnHitValue * mult);
                        break;
                    case OnHitEffectType.LifeSteal:
                        stats.LifeStealAmount += Mathf.RoundToInt(item.Def.OnHitValue * mult);
                        break;
                    case OnHitEffectType.ChainLightning:
                        stats.LightningDamage += Mathf.RoundToInt(item.Def.OnHitValue * mult);
                        break;
                }

                if (item.Def.ProcEffect == ProcEffectType.HealingPulse)
                {
                    stats.HasHealingPulse = true;
                    stats.HealingPulseValue += Mathf.RoundToInt(item.Def.ProcValue * mult);
                    stats.HealingPulseCooldown = stats.HealingPulseCooldown <= 0f
                        ? item.Def.ProcCooldown
                        : Mathf.Min(stats.HealingPulseCooldown, item.Def.ProcCooldown);
                }
                else if (item.Def.ProcEffect == ProcEffectType.Shockwave)
                {
                    stats.HasShockwave = true;
                    stats.ShockwaveDamage += Mathf.RoundToInt(item.Def.ProcValue * mult);
                    stats.ShockwaveCooldown = stats.ShockwaveCooldown <= 0f
                        ? item.Def.ProcCooldown
                        : Mathf.Min(stats.ShockwaveCooldown, item.Def.ProcCooldown);
                }

                if (item.Def.HasAdjacencySynergy)
                {
                    foreach (var n in uniqueNeighbors)
                    {
                        if (n.Def.Category == item.Def.SynergyWithCategory)
                        {
                            item.ActiveSynergyLinks++;
                            stats.ActiveSynergiesCount++;
                            stats.BonusDamage += item.Def.SynergyDamageBonus;
                            stats.AttackSpeedPercent += item.Def.SynergyAttackSpeedPercent;
                            stats.CritChancePercent += item.Def.SynergyCritPercent;
                        }
                    }
                }
            }

            stats.AttackSpeedPercent = Mathf.Clamp(stats.AttackSpeedPercent, 0f, 75f);
            stats.CritChancePercent = Mathf.Clamp(stats.CritChancePercent, 0f, 100f);
            Stats = stats;

            ApplyMaxHpToPlayer();
            SaveToPrefs();
            InventoryChanged?.Invoke();
        }

        void ApplyMaxHpToPlayer()
        {
            var player = GameObject.Find("Player");
            if (player == null || !player.TryGetComponent(out Health health)) return;

            if (_basePlayerMaxHp < 0)
                _basePlayerMaxHp = health.Max;

            int targetMax = Mathf.Max(1, _basePlayerMaxHp + Stats.BonusMaxHp);
            if (health.Max != targetMax)
            {
                // Swapping equipment must not grant a free full heal.
                health.SetMaxHealth(targetMax, false);
            }
        }

        void Update()
        {
            if (Time.timeScale <= 0f) return;
            if (GameManager.Instance != null && GameManager.Instance.IsPausedOrEnded) return;

            var player = GameObject.Find("Player");
            if (player == null || !player.TryGetComponent(out Health hp) || hp.Current <= 0) return;

            if (Stats.HasHealingPulse && Stats.HealingPulseCooldown > 0f && Time.time >= _nextHealProcTime)
            {
                _nextHealProcTime = Time.time + Stats.HealingPulseCooldown;
                if (hp.Current < hp.Max)
                {
                    hp.Heal(Stats.HealingPulseValue);
                }
            }

            if (Stats.HasShockwave && Stats.ShockwaveCooldown > 0f && Time.time >= _nextShockwaveProcTime)
            {
                _nextShockwaveProcTime = Time.time + Stats.ShockwaveCooldown;
                TriggerShockwave(player.transform.position, player);
            }
        }

        void TriggerShockwave(Vector3 origin, GameObject source)
        {
            var hits = Physics2D.OverlapCircleAll(origin, 3.8f);
            bool hitEnemy = false;
            foreach (var h in hits)
            {
                if (h.gameObject == source || h.CompareTag("Player")) continue;
                if (h.GetComponentInParent<EnemyAI>() == null &&
                    h.GetComponentInParent<RangedEnemyAI>() == null &&
                    h.GetComponentInParent<BossAI>() == null)
                    continue;

                var dmg = h.GetComponentInParent<IDamageable>();
                if (dmg != null)
                {
                    float dir = Mathf.Sign(h.transform.position.x - origin.x);
                    if (dir == 0f) dir = 1f;
                    dmg.TakeDamage(new DamageInfo
                    {
                        Amount = Stats.ShockwaveDamage,
                        Knockback = new Vector2(dir * 5f, 3f),
                        Source = source
                    });
                    hitEnemy = true;
                }
            }
            if (hitEnemy)
                ProcTriggered?.Invoke($"Sóng xung kích gây {Stats.ShockwaveDamage} sát thương");
        }
    }
}
