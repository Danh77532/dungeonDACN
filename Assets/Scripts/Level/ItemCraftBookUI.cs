using System.Collections.Generic;
using DungeonDACN.Inventory;
using UnityEngine;
using UnityEngine.InputSystem;
using static DungeonDACN.UI.AstralUI;

namespace DungeonDACN.Level
{
    /// <summary>
    /// Open-book Item Crafting UI for Station #2 in the Safe Room:
    /// - Left page: 5-pointed pentagram with 5 input slots at vertices + 1 center result slot.
    /// - Right page: 3x3 scrollable grid of the player's inventory items.
    /// Crafting rules:
    /// - 2 to 5 items per craft.
    /// - 3+ same tier: 99% chance to upgrade +1 tier (3 White->Green, 3 Green->Blue, 3 Blue->Gold).
    /// - 2 items:
    ///     * 1 White + 1 Blue: 60% Green.
    ///     * 2 same tier: 60% same tier.
    ///     * Other 2-item mixes: 60% nearest rounded tier.
    /// - Result item category/type is always chosen randomly within the rolled tier.
    /// </summary>
    public class ItemCraftBookUI : MonoBehaviour
    {
        public static ItemCraftBookUI Instance { get; private set; }
        public bool IsOpen { get; private set; }

        const int MaxInputs = 5;
        static readonly string[] TierNames = { "Trắng", "Xanh lục", "Xanh dương", "Vàng" };
        static readonly Color[] TierColors =
        {
            new Color(0.94f, 0.94f, 0.94f),
            new Color(0.28f, 0.90f, 0.42f),
            new Color(0.32f, 0.68f, 1.00f),
            new Color(1.00f, 0.82f, 0.22f)
        };

        readonly List<BagItemInstance> _selected = new();
        readonly List<BagItemDefinition>[] _tierPools = { new(), new(), new(), new() };
        readonly Dictionary<string, Texture2D> _icons = new();

        BagItemDefinition _lastResult;
        int _lastResultTier;
        float _resultShownTime;
        Vector2 _bagScroll;
        string _notice;
        float _noticeUntil;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("ItemCraftBookUI");
            go.AddComponent<ItemCraftBookUI>();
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

        public void Open()
        {
            EnsurePools();
            _selected.Clear();
            _lastResult = null;
            _noticeUntil = 0f;
            IsOpen = true;
        }

        public void Close()
        {
            _selected.Clear();
            IsOpen = false;
        }

        void Update()
        {
            if (!IsOpen) return;
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
                Close();
        }

        void Notify(string msg)
        {
            _notice = msg;
            _noticeUntil = Time.unscaledTime + 3.0f;
        }

        void ToggleItemSelection(BagItemInstance item)
        {
            if (item == null) return;
            if (_selected.Contains(item))
            {
                _selected.Remove(item);
                return;
            }
            if (_selected.Count >= MaxInputs)
            {
                Notify("Tối đa 5 vật phẩm mỗi lần ghép!");
                return;
            }
            _selected.Add(item);
            _lastResult = null;
        }

        /// <summary>
        /// Computes the expected main tier and probability (for display & crafting).
        /// </summary>
        void ComputeOdds(out int targetTier, out int chancePercent, out string ruleNote)
        {
            int count = _selected.Count;
            if (count < 2)
            {
                targetTier = 0;
                chancePercent = 0;
                ruleNote = "Chọn 2 đến 5 vật phẩm ở trang phải.";
                return;
            }

            int[] tierCounts = new int[4];
            float sum = 0f;
            for (int i = 0; i < count; i++)
            {
                int t = GetTierOf(_selected[i].Def);
                tierCounts[t]++;
                sum += t;
            }

            if (count == 2)
            {
                int t0 = GetTierOf(_selected[0].Def);
                int t1 = GetTierOf(_selected[1].Def);

                // Special rule: 1 White (0) + 1 Blue (2) -> 60% Green (1)
                if ((t0 == 0 && t1 == 2) || (t0 == 2 && t1 == 0))
                {
                    targetTier = 1;
                    chancePercent = 60;
                    ruleNote = "1 Trắng + 1 Xanh dương → 60% ra Xanh lục";
                    return;
                }

                // 2 same tier -> 60% same tier
                if (t0 == t1)
                {
                    targetTier = t0;
                    chancePercent = 60;
                    ruleNote = $"2 {TierNames[t0]} → 60% ra {TierNames[t0]}";
                    return;
                }

                targetTier = Mathf.Clamp(Mathf.RoundToInt((t0 + t1) * 0.5f), 0, 3);
                chancePercent = 60;
                ruleNote = $"2 vật phẩm → 60% ra {TierNames[targetTier]}";
                return;
            }

            // 3 to 5 items: 99% chance to hit the upgraded tier
            int dominantTier = 0;
            int maxCount = -1;
            for (int t = 0; t < 4; t++)
            {
                if (tierCounts[t] >= maxCount)
                {
                    maxCount = tierCounts[t];
                    dominantTier = t;
                }
            }

            if (maxCount >= 3)
            {
                targetTier = Mathf.Min(3, dominantTier + 1);
                chancePercent = 99;
                ruleNote = maxCount == count && dominantTier < 3
                    ? $"{count} {TierNames[dominantTier]} → 99% ra {TierNames[targetTier]}"
                    : $"3+ vật phẩm → 99% ra {TierNames[targetTier]}";
            }
            else
            {
                int avg = Mathf.RoundToInt(sum / count);
                targetTier = Mathf.Clamp(avg + 1, 0, 3);
                chancePercent = 99;
                ruleNote = $"{count} vật phẩm → 99% ra {TierNames[targetTier]}";
            }
        }

        void ExecuteCraft()
        {
            if (_selected.Count < 2)
            {
                Notify("Cần ít nhất 2 vật phẩm để ghép!");
                return;
            }

            var mgr = GridInventoryManager.Instance;
            if (mgr == null) return;

            ComputeOdds(out int targetTier, out int chancePercent, out _);
            bool success = Random.Range(0, 100) < chancePercent;

            int resultTier = targetTier;
            if (!success)
            {
                // Alternate tier on miss
                var alt = new List<int>();
                for (int t = 0; t < 4; t++)
                    if (t != targetTier) alt.Add(t);
                resultTier = alt[Random.Range(0, alt.Count)];
            }

            EnsurePools();
            var pool = _tierPools[Mathf.Clamp(resultTier, 0, 3)];
            if (pool.Count == 0)
            {
                Notify("Không tìm thấy vật phẩm trong nhóm độ hiếm.");
                return;
            }

            // Always random item type/category within the rolled tier
            var resultDef = pool[Random.Range(0, pool.Count)];

            // Consume ingredients
            for (int i = 0; i < _selected.Count; i++)
                mgr.RemoveItem(_selected[i]);
            _selected.Clear();

            // Grant result item
            mgr.PickupItem(resultDef, out _);
            AudioManager.Instance?.PlaySfx("01_ui_confirm");

            _lastResult = resultDef;
            _lastResultTier = resultTier;
            _resultShownTime = Time.unscaledTime;
            Notify($"Ghép thành công: {resultDef.DisplayName} ({TierNames[resultTier]})!");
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

        readonly List<BagItemInstance> _available = new();

        void OnGUI()
        {
            if (IsOpen) Window("Grimoire", -360, DrawBook);
        }

        void DrawBook()
        {
            if (CloseButton()) { Close(); return; }
            Text(new Rect(70, 43, 460, 48), "Ghép vật phẩm", 30, Gold, bold:true, title:true);
            Text(new Rect(657, 43, 386, 48), "Túi nguyên liệu", 30, Gold, bold:true, title:true);
            Vector2 center = new Vector2(300, 311);
            float pulse = Mathf.Sin(Time.unscaledTime * 3f);
            for (int i = 0; i < MaxInputs; i++)
            {
                float angle = (-90f + i * 72f) * Mathf.Deg2Rad;
                var point = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 150;
                var r = Square(point, 82);
                var item = i < _selected.Count ? _selected[i] : null;
                if (item == null)
                {
                    ArtAt(r, "Socket");
                    Text(r, (i+1).ToString(), 23, Lilac, title:true);
                    continue;
                }
                Color tier = TierColors[GetTierOf(item.Def)];
                for (int j = 1; j <= 5; ++j)
                {
                    float t = .27f + Mathf.Repeat(Time.unscaledTime * .25f + j * .1f, .48f);
                    ArtAt(Square(Vector2.Lerp(point, center, t), 17), "Glow", tier);
                }
                ArtAt(r, "Socket", tier);
                Icon(Square(point, Over(r) ? 58 : 48), GetIcon(item.Def));
                if (Hit(r)) _selected.RemoveAt(i);
            }

            Color light = _lastResult == null ? Gold : TierColors[_lastResultTier];
            float grow = _lastResult == null ? 0 : 24 * Mathf.Exp(-5 * (Time.unscaledTime - _resultShownTime));
            ArtAt(Square(center, 137 + 10 * pulse + grow), "Glow", light);
            ArtAt(Square(center, 99 + grow), "Socket");
            if (_lastResult == null)
                ArtAt(Square(center, 77 + pulse * 5), "Nova");
            else
                Icon(Square(center, 64 + grow), GetIcon(_lastResult));

            ComputeOdds(out int target, out int chance, out _);
            bool ready = _selected.Count >= 2;
            string result = _lastResult != null ? $"{_lastResult.DisplayName}  ·  {TierNames[_lastResultTier]}" :
                ready ? $"{chance}% nhận vật phẩm bậc {TierNames[target]}" : "Chọn từ 2 đến 5 vật phẩm";
            Text(new Rect(59, 530, 482, 30), result, 18, ready ? TierColors[target] : Cream, bold:true);
            if (Action(new Rect(121, 565, 358, 47), $"Ghép vật phẩm  ·  {_selected.Count}/5", ready))
                ExecuteCraft();

            DrawBag();
            bool notice = Time.unscaledTime < _noticeUntil;
            Text(new Rect(640, 567, 434, 48), notice ? _notice : "Chọn vật phẩm để thêm vào vòng sao.\nNhấn lại trên vòng sao để gỡ.",
                16, notice ? Gold : Lilac, wrap:true);
        }

        void DrawBag()
        {
            var mgr = GridInventoryManager.Instance;
            _available.Clear();
            if (mgr != null)
                foreach (var item in mgr.AllItems)
                    if (item?.Def != null && !_selected.Contains(item)) _available.Add(item);

            int rows = Mathf.Max(3, (_available.Count + 2) / 3);
            var view = new Rect(618, 115, 488, 431);
            _bagScroll = GUI.BeginScrollView(view, _bagScroll, new Rect(0, 0, 464, rows * 145 - 5));
            for (int i = 0; i < rows * 3; i++)
            {
                var cell = new Rect(i % 3 * 157, i / 3 * 145, 150, 140);
                if (i >= _available.Count)
                {
                    ArtAt(cell, "Tile", new Color(.67f,.62f,.76f,.55f));
                    ArtAt(Square(new Vector2(cell.center.x, cell.y + 43), 38), "Nova", new Color(1,1,1,.24f));
                    continue;
                }

                var item = _available[i];
                int tier = GetTierOf(item.Def);
                Item(cell, item.Def, GetIcon(item.Def), TierColors[tier], TierNames[tier], Over(cell), false);
                if (Hit(cell)) ToggleItemSelection(item);
            }
            GUI.EndScrollView();
            if (_available.Count == 0)
            {
                Fill(new Rect(626, 296, 447, 54), new Color32(20,15,38,247));
                Text(new Rect(626, 296, 447, 54), _selected.Count > 0 ? "Đã chọn hết nguyên liệu" : "Túi đồ đang trống", 18, Cream);
            }
        }
    }
}
