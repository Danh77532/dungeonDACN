using System.Collections.Generic;
using DungeonDACN.Inventory;
using UnityEngine;
using UnityEngine.InputSystem;
using static DungeonDACN.UI.AstralUI;

namespace DungeonDACN.Level
{
    /// <summary>
    /// 6x2 buy/sell shop for the Safe Room (Rest Room).
    /// Supports:
    /// - Buying items from a 6x2 grid (12 slots)
    /// - Selling items from the player's bag/stash
    /// - Normal refresh button & targeted 4-type refresh button
    /// - Refresh cost: 1st refresh = 0 gold, 2nd+ increases by +30% per refresh
    /// </summary>
    public class RestRoomShopUI : MonoBehaviour
    {
        public static RestRoomShopUI Instance { get; private set; }
        public bool IsOpen { get; private set; }

        const int GridCols = 6;
        const int GridRows = 2;
        const int SlotCount = GridCols * GridRows;
        const int NormalRefreshBaseCost = 10;
        const int TypeRefreshBaseCost = 15;

        static readonly string[] TierNames = { "Trắng", "Xanh lục", "Xanh dương", "Vàng" };
        static readonly Color[] TierColors =
        {
            new Color(0.92f, 0.92f, 0.92f),
            new Color(0.30f, 0.90f, 0.44f),
            new Color(0.35f, 0.70f, 1.00f),
            new Color(1.00f, 0.82f, 0.24f)
        };
        static readonly int[] TierBuyPrices = { 12, 22, 35, 55 };

        static readonly string[] CategoryNames = { "Vũ khí", "Di vật", "Bùa" };
        static readonly BagItemCategory[] Categories =
        {
            BagItemCategory.Weapon,
            BagItemCategory.Relic,
            BagItemCategory.Charm
        };
        static readonly Color[] CategoryColors =
        {
            new Color(0.96f, 0.56f, 0.30f),
            new Color(0.72f, 0.48f, 0.96f),
            new Color(0.34f, 0.88f, 0.72f)
        };

        struct ShopSlot
        {
            public BagItemDefinition Def;
            public int Tier; // 0..3
            public int Price;
            public bool Sold;
        }

        readonly ShopSlot[] _slots = new ShopSlot[SlotCount];
        readonly List<BagItemDefinition>[] _tierPools =
        {
            new(), new(), new(), new()
        };
        readonly Dictionary<string, Texture2D> _icons = new();

        PlayerInventory _wallet;
        bool _showTypePicker;
        int _normalRefreshCount;
        int _typeRefreshCount;
        bool _initializedStock;
        Vector2 _sellScroll;
        string _notice;
        float _noticeUntil;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("RestRoomShopUI");
            go.AddComponent<RestRoomShopUI>();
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
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void EnsurePools()
        {
            if (_tierPools[0].Count > 0) return;
            var all = BagItemCatalog.All;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] != null)
                    _tierPools[i % 4].Add(all[i]);
            }
        }

        int GetTierOf(BagItemDefinition def)
        {
            if (def == null) return 0;
            EnsurePools();
            for (int t = 0; t < 4; t++)
            {
                if (_tierPools[t].Contains(def))
                    return t;
            }
            return 0;
        }

        public int GetNormalRefreshCost() => ComputeRefreshCost(NormalRefreshBaseCost, _normalRefreshCount);
        public int GetTypeRefreshCost() => ComputeRefreshCost(TypeRefreshBaseCost, _typeRefreshCount);

        /// <summary>
        /// 1st refresh (count == 0) = 0 gold.
        /// 2nd refresh (count == 1) = baseCost.
        /// Each subsequent refresh multiplies by 1.3 (+30%).
        /// </summary>
        static int ComputeRefreshCost(int baseCost, int refreshCount)
        {
            if (refreshCount <= 0) return 0;
            return Mathf.RoundToInt(baseCost * Mathf.Pow(1.3f, refreshCount - 1));
        }

        public void Open(PlayerInventory wallet)
        {
            _wallet = wallet;
            _showTypePicker = false;
            EnsurePools();
            if (!_initializedStock)
            {
                RollAllSlots(null);
                _initializedStock = true;
            }
            IsOpen = true;
            _noticeUntil = 0f;
        }

        public void Close()
        {
            _showTypePicker = false;
            IsOpen = false;
        }

        void Update()
        {
            if (!IsOpen) return;
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                if (_showTypePicker) _showTypePicker = false;
                else Close();
            }
        }

        static void Shuffle(List<BagItemDefinition> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        void RollAllSlots(BagItemCategory? filterCategory)
        {
            EnsurePools();
            var usedIds = new HashSet<string>();
            var primaryPool = new List<BagItemDefinition>();
            var fallbackPool = new List<BagItemDefinition>();

            var all = BagItemCatalog.All;
            for (int i = 0; i < all.Count; i++)
            {
                var def = all[i];
                if (def == null) continue;
                if (filterCategory.HasValue)
                {
                    if (def.Category == filterCategory.Value) primaryPool.Add(def);
                    else fallbackPool.Add(def);
                }
                else
                {
                    primaryPool.Add(def);
                }
            }

            Shuffle(primaryPool);
            Shuffle(fallbackPool);

            // Guarantee NO duplicate items across all 12 slots
            int slotIdx = 0;
            void FillFrom(List<BagItemDefinition> pool)
            {
                for (int i = 0; i < pool.Count && slotIdx < SlotCount; i++)
                {
                    var def = pool[i];
                    if (def == null || !usedIds.Add(def.Id)) continue;
                    int tier = GetTierOf(def);
                    _slots[slotIdx++] = new ShopSlot
                    {
                        Def = def,
                        Tier = tier,
                        Price = TierBuyPrices[tier],
                        Sold = false
                    };
                }
            }

            FillFrom(primaryPool);
            FillFrom(fallbackPool);
            while (slotIdx < SlotCount)
                _slots[slotIdx++] = default;
        }

        void Notify(string msg)
        {
            _notice = msg;
            _noticeUntil = Time.unscaledTime + 2.5f;
        }

        void TryNormalRefresh()
        {
            _showTypePicker = false;
            int cost = GetNormalRefreshCost();
            if (cost > 0 && (_wallet == null || !_wallet.SpendCoins(cost)))
            {
                Notify("Không đủ vàng để làm mới shop!");
                return;
            }
            _normalRefreshCount++;
            RollAllSlots(null);
            Notify(cost == 0 ? "Đã làm mới shop (miễn phí lần đầu)!" : $"Đã làm mới shop (-{cost} vàng)");
        }

        void TryCategoryRefresh(int catIndex)
        {
            _showTypePicker = false;
            int cost = GetTypeRefreshCost();
            if (cost > 0 && (_wallet == null || !_wallet.SpendCoins(cost)))
            {
                Notify("Không đủ vàng để làm mới theo loại!");
                return;
            }
            _typeRefreshCount++;
            RollAllSlots(Categories[catIndex]);
            Notify(cost == 0
                ? $"Đã làm mới loại {CategoryNames[catIndex]} (miễn phí lần đầu)!"
                : $"Đã làm mới loại {CategoryNames[catIndex]} (-{cost} vàng)");
        }

        void TryBuySlot(int index)
        {
            if (index < 0 || index >= SlotCount) return;
            var slot = _slots[index];
            if (slot.Def == null || slot.Sold) return;

            if (_wallet == null || !_wallet.SpendCoins(slot.Price))
            {
                Notify($"Bạn cần {slot.Price} vàng để mua {slot.Def.DisplayName}.");
                return;
            }

            var mgr = GridInventoryManager.Instance;
            if (mgr != null)
            {
                mgr.PickupItem(slot.Def, out bool autoPlaced);
                AudioManager.Instance?.PlaySfx("01_ui_confirm");
                Notify(autoPlaced
                    ? $"Đã mua & xếp {slot.Def.DisplayName} vào túi!"
                    : $"Đã mua {slot.Def.DisplayName} (để ở khu chờ xếp).");
            }

            slot.Sold = true;
            _slots[index] = slot;
        }

        void TrySellItem(BagItemInstance item)
        {
            if (item == null || item.Def == null) return;
            var mgr = GridInventoryManager.Instance;
            if (mgr == null || !mgr.RemoveItem(item)) return;

            int tier = GetTierOf(item.Def);
            int sellPrice = Mathf.Max(1, Mathf.RoundToInt(TierBuyPrices[tier] * 0.5f));
            _wallet?.AddCoins(sellPrice);
            AudioManager.Instance?.PlaySfx("01_ui_confirm");
            Notify($"Đã bán {item.Def.DisplayName} (+{sellPrice} vàng)");
        }

        Texture2D GetIcon(BagItemDefinition d)
        {
            if (d == null) return null;
            if (!_icons.TryGetValue(d.Id, out var tex))
            {
                tex = Resources.Load<Texture2D>("InventoryIcons/" + d.Id);
                _icons[d.Id] = tex;
            }
            return tex;
        }

        void OnGUI()
        {
            if (IsOpen) Window("Market", -350, DrawShop);
        }

        void DrawShop()
        {
            Text(new Rect(143, 22, 260, 43), "Tiệm Cú", 34, Gold, true, true, true);
            Text(new Rect(145, 64, 260, 26), "Chọn vật phẩm để mua", 16, Cream, true);
            ArtAt(new Rect(866, 41, 42, 42), "Coin");
            Text(new Rect(916, 39, 146, 44), $"{(_wallet != null ? _wallet.Coins : 0)} vàng", 21, Gold, true, true);
            if (CloseButton()) { Close(); return; }

            int hovered = -1;
            for (int i = 0; i < SlotCount; i++)
            {
                Rect r = new Rect(43 + i % GridCols * 181, 117 + i / GridCols * 147, 169, 138);
                var slot = _slots[i];
                if (slot.Def == null || slot.Sold)
                {
                    ArtAt(r, "Tile", new Color(.64f,.62f,.74f));
                    ArtAt(Square(new Vector2(r.center.x, r.y + 43), 46), "Nova", new Color(1,1,1,.38f));
                    Text(new Rect(r.x, r.y + 78, r.width, 38), slot.Sold ? "Đã bán" : "Trống", 16, Lilac);
                    continue;
                }
                bool hover = !_showTypePicker && Over(r);
                if (hover) hovered = i;
                Item(r, slot.Def, GetIcon(slot.Def), TierColors[slot.Tier], slot.Price.ToString(), hover, true);
                if (!_showTypePicker && Hit(r)) TryBuySlot(i);
            }

            if (Action(new Rect(44, 424, 345, 49), "Làm mới  ·  " + Cost(GetNormalRefreshCost())))
                TryNormalRefresh();
            if (Action(new Rect(407, 424, 346, 49), "Đổi theo loại  ·  " + Cost(GetTypeRefreshCost())))
                _showTypePicker = !_showTypePicker;
            if (Action(new Rect(771, 424, 345, 49), $"+1 điểm kỹ năng  ·  {PlayerSkillSystem.SkillPointGoldCost} vàng"))
            {
                if (_wallet != null && _wallet.SpendCoins(PlayerSkillSystem.SkillPointGoldCost))
                {
                    PlayerSkillSystem.Instance?.AddSkillPoints(1);
                    Notify($"Đã mua +1 Điểm kĩ năng (Hiện có: {PlayerSkillSystem.Instance?.SkillPoints ?? 0} SP)!");
                }
                else
                {
                    Notify($"Bạn cần {PlayerSkillSystem.SkillPointGoldCost} vàng để mua 1 điểm kĩ năng.");
                }
            }

            Text(new Rect(46, 491, 408, 34), "Bán từ túi  ·  Nhận 50% giá mua", 17, Gold, true, true);
            if (Time.unscaledTime < _noticeUntil)
                Text(new Rect(452, 489, 664, 38), _notice, 16, Cream, wrap:true);
            DrawSales();

            if (_showTypePicker)
            {
                Rect panel = new Rect(353, 346, 454, 70);
                Fill(panel, Gold);
                Fill(new Rect(355, 348, 450, 66), new Color32(23,18,43,255));
                for (int c = 0; c < Categories.Length; c++)
                {
                    Rect r = new Rect(365 + 145 * c, 359, 139, 44);
                    ArtAt(r, "Pill");
                    Text(r, CategoryNames[c], 17, Over(r) ? Cream : CategoryColors[c], bold:true);
                    if (Hit(r)) TryCategoryRefresh(c);
                }
            }
            else if (hovered >= 0) DrawDetails(_slots[hovered]);
        }

        static string Cost(int value) => value == 0 ? "Miễn phí" : $"{value} vàng";

        void DrawSales()
        {
            var mgr = GridInventoryManager.Instance;
            int count = mgr != null ? mgr.AllItems.Count : 0;
            if (count == 0)
            {
                Text(new Rect(47, 535, 1066, 86), "Túi đồ đang trống", 18, Lilac);
                return;
            }
            _sellScroll = GUI.BeginScrollView(new Rect(46, 534, 1068, 89), _sellScroll,
                new Rect(0, 0, 1046, ((count + 2) / 3) * 44));
            for (int i = 0; i < count; i++)
            {
                var item = mgr.AllItems[i];
                if (item?.Def == null) continue;
                int tier = GetTierOf(item.Def);
                int price = Mathf.Max(1, Mathf.RoundToInt(TierBuyPrices[tier] * .5f));
                Rect row = new Rect(i % 3 * 350, i / 3 * 44 + 1, 344, 41);
                Fill(row, new Color32(41, 34, 64, 255));
                Fill(new Rect(row.x, row.y, 3, 41), TierColors[tier]);
                Icon(new Rect(row.x + 9, row.y + 4, 33, 33), GetIcon(item.Def));
                Text(new Rect(row.x + 48, row.y, 185, 41), item.Def.DisplayName, 15, TierColors[tier], true, wrap:true);
                Rect sell = new Rect(row.x + 235, row.y + 3, 104, 35);
                ArtAt(sell, "Pill");
                Text(sell, $"Bán  +{price}", 15, Over(sell) ? Cream : Gold, bold:true);
                if (Hit(sell)) { TrySellItem(item); break; }
            }
            GUI.EndScrollView();
        }

        BagItemDefinition _inspected;
        string _bonuses;

        void DrawDetails(ShopSlot slot)
        {
            if (Event.current.type != EventType.Repaint) return;
            var d = slot.Def;
            if (_inspected != d)
            {
                _inspected = d;
                _bonuses = DescribeStats(d);
            }
            ArtAt(new Rect(337, 17, 516, 94), "Info");
            Text(new Rect(349, 20, 492, 26), $"{d.DisplayName}  ·  {TierNames[slot.Tier]}",
                17, TierColors[slot.Tier], bold:true);
            Text(new Rect(350, 46, 490, 36), d.Description, 15, Cream, wrap:true);
            Text(new Rect(349, 82, 492, 24), _bonuses, 15, Gold);
        }

        static string DescribeStats(BagItemDefinition d)
        {
            var stats = new List<string>();
            if (d.BonusDamage != 0) stats.Add($"Sát thương {d.BonusDamage:+0;-0}");
            if (d.BonusMaxHp != 0) stats.Add($"Máu {d.BonusMaxHp:+0;-0}");
            if (d.CritChancePercent != 0) stats.Add($"Chí mạng {d.CritChancePercent:+0.#;-0.#}%");
            if (d.AttackSpeedPercent != 0) stats.Add($"Tốc đánh {d.AttackSpeedPercent:+0.#;-0.#}%");
            if (d.BonusMoveSpeed != 0) stats.Add($"Tốc chạy {d.BonusMoveSpeed:+0.#;-0.#}");
            if (d.PotionHealPercent != 0) stats.Add($"Bình máu {d.PotionHealPercent:+0.#;-0.#}%");
            if (d.KnockbackBonus != 0) stats.Add($"Đẩy lùi {d.KnockbackBonus:+0.#;-0.#}");
            if (d.OnHitValue > 0)
            {
                string label = d.OnHitEffect switch
                {
                    OnHitEffectType.Burn => "Đốt",
                    OnHitEffectType.LifeSteal => "Hút máu",
                    _ => "Sét lan"
                };
                stats.Add($"{label} {d.OnHitValue}");
            }
            if (d.ProcValue > 0)
            {
                string label = d.ProcEffect == ProcEffectType.HealingPulse ? "Hồi máu" : "Sóng xung kích";
                stats.Add($"{label} {d.ProcValue} mỗi {d.ProcCooldown:0.#} giây");
            }
            return stats.Count == 0 ? CategoryNames[Mathf.Max(0, System.Array.IndexOf(Categories, d.Category))] : string.Join("   ·   ", stats);
        }
    }
}
