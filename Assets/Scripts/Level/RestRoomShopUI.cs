using System.Collections.Generic;
using DungeonDACN.Inventory;
using UnityEngine;
using UnityEngine.InputSystem;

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

        static readonly string[] TierNames = { "Trắng", "Xanh lục", "Xanh lam", "Vàng" };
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

        GUIStyle _titleStyle, _labelStyle, _smallStyle, _btnStyle;

        static readonly Color Backdrop = new Color(0.03f, 0.02f, 0.06f, 0.86f);
        static readonly Color PanelBg = new Color(0.11f, 0.08f, 0.13f, 0.98f);
        static readonly Color SlotBg = new Color(0.17f, 0.13f, 0.20f, 1f);
        static readonly Color BorderCol = new Color(0.68f, 0.50f, 0.28f, 1f);
        static readonly Color InkCol = new Color(0.96f, 0.91f, 0.81f, 1f);
        static readonly Color GoldCol = new Color(1.00f, 0.82f, 0.30f, 1f);
        static readonly Color MutedCol = new Color(0.68f, 0.63f, 0.62f, 1f);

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
            Notify($"Đã bán {item.Def.DisplayName} (+{sellPrice} vàng)");
        }

        void EnsureStyles()
        {
            if (_titleStyle != null) return;
            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 24,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            _titleStyle.normal.textColor = GoldCol;

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            _labelStyle.normal.textColor = InkCol;

            _smallStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            _smallStyle.normal.textColor = MutedCol;

            _btnStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            _btnStyle.normal.textColor = InkCol;
        }

        static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        static void Frame(Rect r, Color border, Color bg, float thick = 2f)
        {
            Fill(r, border);
            Fill(new Rect(r.x + thick, r.y + thick, r.width - thick * 2f, r.height - thick * 2f), bg);
        }

        bool Button(Rect r, string label, Color border, Color bg)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            Frame(r, border, hover ? Color.Lerp(bg, Color.white, 0.14f) : bg, 2f);
            GUI.Label(r, label, _btnStyle);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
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
            if (!IsOpen) return;
            EnsureStyles();

            GUI.depth = -350;
            Fill(new Rect(0, 0, Screen.width, Screen.height), Backdrop);

            const float W = 980f;
            const float H = 620f;
            float x = (Screen.width - W) * 0.5f;
            float y = (Screen.height - H) * 0.5f;

            Frame(new Rect(x, y, W, H), BorderCol, PanelBg, 3f);

            // Header
            GUI.Label(new Rect(x + 24, y + 14, 420, 38), "CỬA HÀNG VẬT PHẨM (6×2)", _titleStyle);
            GUI.Label(new Rect(x + W - 300, y + 14, 180, 38), $"Vàng: {(_wallet != null ? _wallet.Coins : 0)}", _titleStyle);
            if (Button(new Rect(x + W - 104, y + 16, 82, 34), "Đóng", BorderCol, new Color(0.28f, 0.12f, 0.14f)))
            {
                Close();
                return;
            }

            // 6x2 Shop Grid
            float gridX = x + 24f;
            float gridY = y + 66f;
            const float slotW = 148f;
            const float slotH = 128f;
            const float gap = 8f;

            for (int row = 0; row < GridRows; row++)
            {
                for (int col = 0; col < GridCols; col++)
                {
                    int idx = row * GridCols + col;
                    var slot = _slots[idx];
                    Rect r = new Rect(gridX + col * (slotW + gap), gridY + row * (slotH + gap), slotW, slotH);

                    if (slot.Def == null || slot.Sold)
                    {
                        Frame(r, new Color(0.32f, 0.28f, 0.34f), new Color(0.11f, 0.09f, 0.12f), 2f);
                        GUI.Label(r, slot.Sold ? "ĐÃ BÁN" : "TRỐNG", _smallStyle);
                        continue;
                    }

                    Color tCol = TierColors[Mathf.Clamp(slot.Tier, 0, 3)];
                    bool hover = !_showTypePicker && r.Contains(Event.current.mousePosition);
                    Frame(r, tCol, hover ? Color.Lerp(SlotBg, tCol, 0.16f) : SlotBg, 2f);

                    var icon = GetIcon(slot.Def);
                    if (icon != null)
                        GUI.DrawTexture(new Rect(r.x + (r.width - 42f) * 0.5f, r.y + 8f, 42f, 42f), icon, ScaleMode.ScaleToFit);
                    else
                    {
                        Fill(new Rect(r.x + (r.width - 34f) * 0.5f, r.y + 12f, 34f, 34f), tCol);
                    }

                    GUI.Label(new Rect(r.x + 6, r.y + 52, r.width - 12, 36), slot.Def.DisplayName, _labelStyle);
                    GUI.Label(new Rect(r.x + 6, r.y + 86, r.width - 12, 18), TierNames[slot.Tier], _smallStyle);

                    var oldCol = GUI.color;
                    GUI.color = GoldCol;
                    GUI.Label(new Rect(r.x + 6, r.y + 104, r.width - 12, 20), $"{slot.Price} vàng", _labelStyle);
                    GUI.color = oldCol;

                    if (!_showTypePicker && GUI.Button(r, GUIContent.none, GUIStyle.none))
                        TryBuySlot(idx);
                }
            }

            // Refresh controls bar (2 clean buttons; category picker pops up only when clicked)
            float barY = gridY + GridRows * (slotH + gap) + 10f;
            int normalCost = GetNormalRefreshCost();
            int typeCost = GetTypeRefreshCost();

            string normalTxt = normalCost == 0
                ? "Làm mới thường (0 vàng)"
                : $"Làm mới thường ({normalCost} vàng)";
            if (Button(new Rect(gridX, barY, 320, 40), normalTxt, BorderCol, new Color(0.18f, 0.25f, 0.34f)))
                TryNormalRefresh();

            string typeTxt = typeCost == 0
                ? "Làm mới theo loại (0 vàng)"
                : $"Làm mới theo loại ({typeCost} vàng)";
            if (Button(new Rect(gridX + 340f, barY, 320, 40), typeTxt, BorderCol, new Color(0.28f, 0.16f, 0.34f)))
                _showTypePicker = !_showTypePicker;

            // Only show the category choices when the user clicks "Làm mới theo loại"
            if (_showTypePicker)
            {
                Rect pickerBox = new Rect(gridX + 340f, barY - 56f, 392f, 50f);
                Frame(pickerBox, BorderCol, new Color(0.10f, 0.07f, 0.14f, 0.98f), 2f);
                for (int c = 0; c < Categories.Length; c++)
                {
                    Rect cr = new Rect(pickerBox.x + 8f + c * 128f, pickerBox.y + 7f, 120f, 36f);
                    if (Button(cr, CategoryNames[c], CategoryColors[c], new Color(0.18f, 0.13f, 0.22f)))
                        TryCategoryRefresh(c);
                }
            }

            // Sell section
            float sellY = barY + 56f;
            GUI.Label(new Rect(gridX, sellY, 480, 26), "BÁN VẬT PHẨM TRONG TÚI (nhận 50% giá mua)", _labelStyle);
            if (Time.unscaledTime < _noticeUntil && !string.IsNullOrEmpty(_notice))
            {
                var oldC = GUI.color;
                GUI.color = GoldCol;
                GUI.Label(new Rect(gridX + 490, sellY, 440, 26), _notice, _labelStyle);
                GUI.color = oldC;
            }

            Rect sellBox = new Rect(gridX, sellY + 30f, W - 48f, H - (sellY - y) - 48f);
            Frame(sellBox, BorderCol, new Color(0.08f, 0.06f, 0.10f), 2f);

            var mgr = GridInventoryManager.Instance;
            int count = mgr != null ? mgr.AllItems.Count : 0;
            float rowH = 38f;
            _sellScroll = GUI.BeginScrollView(
                new Rect(sellBox.x + 4, sellBox.y + 4, sellBox.width - 8, sellBox.height - 8),
                _sellScroll,
                new Rect(0, 0, sellBox.width - 28, Mathf.Max(sellBox.height - 8, count * rowH)));

            if (mgr != null && count > 0)
            {
                for (int i = 0; i < count; i++)
                {
                    var item = mgr.AllItems[i];
                    if (item?.Def == null) continue;
                    int tier = GetTierOf(item.Def);
                    int sellPrice = Mathf.Max(1, Mathf.RoundToInt(TierBuyPrices[tier] * 0.5f));
                    Rect row = new Rect(4, i * rowH + 2, sellBox.width - 36, rowH - 4);
                    Fill(row, i % 2 == 0 ? new Color(0.14f, 0.11f, 0.17f) : new Color(0.11f, 0.09f, 0.14f));
                    Fill(new Rect(row.x, row.y, 4, row.height), TierColors[tier]);
                    GUI.Label(new Rect(row.x + 12, row.y, 380, row.height), $"{item.Def.DisplayName}  ({TierNames[tier]})", _labelStyle);
                    if (Button(new Rect(row.xMax - 142, row.y + 3, 134, row.height - 6), $"Bán (+{sellPrice}g)", GoldCol, new Color(0.28f, 0.20f, 0.10f)))
                    {
                        TrySellItem(item);
                        break;
                    }
                }
            }
            else
            {
                GUI.Label(new Rect(0, 30, sellBox.width - 28, 40), "Túi đồ hiện đang trống.", _smallStyle);
            }
            GUI.EndScrollView();
        }
    }
}
