using System.Collections.Generic;
using DungeonDACN.Inventory;
using UnityEngine;
using UnityEngine.InputSystem;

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

        GUIStyle _titleStyle, _labelStyle, _smallStyle, _btnStyle;

        static readonly Color Backdrop = new Color(0.03f, 0.02f, 0.06f, 0.86f);
        static readonly Color CoverCol = new Color(0.22f, 0.13f, 0.26f, 1f);
        static readonly Color PageCol = new Color(0.93f, 0.85f, 0.70f, 1f);
        static readonly Color SpineCol = new Color(0.14f, 0.08f, 0.16f, 1f);
        static readonly Color InkCol = new Color(0.20f, 0.12f, 0.16f, 1f);
        static readonly Color LineCol = new Color(0.46f, 0.25f, 0.56f, 0.92f);
        static readonly Color GoldCol = new Color(0.56f, 0.30f, 0.08f, 1f);
        static readonly Color SlotBg = new Color(0.84f, 0.74f, 0.58f, 1f);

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

        void EnsureStyles()
        {
            if (_titleStyle != null) return;
            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 23,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            _titleStyle.normal.textColor = InkCol;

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
            _smallStyle.normal.textColor = new Color(0.32f, 0.22f, 0.24f, 1f);

            _btnStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            _btnStyle.normal.textColor = new Color(0.98f, 0.94f, 0.85f, 1f);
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

        static void DrawLine(Vector2 a, Vector2 b, float width, Color color)
        {
            var oldMatrix = GUI.matrix;
            var oldColor = GUI.color;
            float angle = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
            float len = Vector2.Distance(a, b);
            GUI.color = color;
            GUI.matrix = oldMatrix * Matrix4x4.TRS(new Vector3(a.x, a.y, 0f), Quaternion.Euler(0f, 0f, angle), Vector3.one);
            GUI.DrawTexture(new Rect(0f, -width * 0.5f, len, width), Texture2D.whiteTexture);
            GUI.matrix = oldMatrix;
            GUI.color = oldColor;
        }

        bool Button(Rect r, string label, Color border, Color bg)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            Frame(r, border, hover ? Color.Lerp(bg, Color.white, 0.16f) : bg, 2f);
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

        void DrawItemIcon(Rect r, BagItemDefinition d, int tier)
        {
            var tex = GetIcon(d);
            if (tex != null)
                GUI.DrawTexture(r, tex, ScaleMode.ScaleToFit);
            else
                Fill(new Rect(r.x + 6, r.y + 6, r.width - 12, r.height - 12), TierColors[Mathf.Clamp(tier, 0, 3)]);
        }

        void OnGUI()
        {
            if (!IsOpen) return;
            EnsureStyles();

            GUI.depth = -360;
            Fill(new Rect(0, 0, Screen.width, Screen.height), Backdrop);

            const float W = 980f;
            const float H = 600f;
            float scale = Mathf.Min(Screen.width / (W + 68f), Screen.height / (H + 68f));
            var oldMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(
                new Vector3((Screen.width - W * scale) * 0.5f, (Screen.height - H * scale) * 0.5f, 0f),
                Quaternion.identity,
                Vector3.one * scale);
            try
            {
                DrawBookWindow(0f, 0f, W, H);
            }
            finally
            {
                GUI.matrix = oldMatrix;
            }
        }

        void DrawBookWindow(float x, float y, float W, float H)
        {
            // Book cover, drop shadow, spine shading & gold corner clasps
            Fill(new Rect(x - 20, y - 16, W + 44, H + 42), new Color(0.02f, 0.01f, 0.04f, 0.65f));
            Frame(new Rect(x - 14, y - 14, W + 28, H + 28), new Color(0.68f, 0.48f, 0.26f), CoverCol, 4f);
            Fill(new Rect(x, y, W * 0.5f - 8, H), PageCol);
            Fill(new Rect(x + W * 0.5f + 8, y, W * 0.5f - 8, H), PageCol);
            // Soft gutter shadows near the book spine
            Fill(new Rect(x + W * 0.5f - 26, y, 18, H), new Color(0.28f, 0.18f, 0.12f, 0.16f));
            Fill(new Rect(x + W * 0.5f + 8, y, 18, H), new Color(0.28f, 0.18f, 0.12f, 0.16f));
            Fill(new Rect(x + W * 0.5f - 8, y - 4, 16, H + 8), SpineCol);
            // Gold spine bands
            for (int b = 0; b < 4; b++)
                Fill(new Rect(x + W * 0.5f - 8, y + 65 + b * 145, 16, 6), new Color(0.82f, 0.62f, 0.30f, 0.85f));
            // Ornamental page corner accents
            Color clasp = new Color(0.76f, 0.56f, 0.28f, 0.8f);
            Fill(new Rect(x + 6, y + 6, 16, 3), clasp); Fill(new Rect(x + 6, y + 6, 3, 16), clasp);
            Fill(new Rect(x + W - 22, y + 6, 16, 3), clasp); Fill(new Rect(x + W - 9, y + 6, 3, 16), clasp);
            Fill(new Rect(x + 6, y + H - 9, 16, 3), clasp); Fill(new Rect(x + 6, y + H - 22, 3, 16), clasp);
            Fill(new Rect(x + W - 22, y + H - 9, 16, 3), clasp); Fill(new Rect(x + W - 9, y + H - 22, 3, 16), clasp);

            // Close button
            if (Button(new Rect(x + W - 92, y + 12, 78, 32), "Đóng", SpineCol, new Color(0.45f, 0.16f, 0.18f)))
            {
                Close();
                return;
            }

            DrawLeftPentagramPage(x, y, W * 0.5f - 8, H);
            DrawRightInventoryPage(x + W * 0.5f + 8, y, W * 0.5f - 8, H);
        }

        void DrawLeftPentagramPage(float px, float py, float pw, float ph)
        {
            Vector2 center = new Vector2(px + pw * 0.5f, py + 252f);
            const float radius = 148f;
            Vector2[] pts = new Vector2[MaxInputs];
            for (int i = 0; i < MaxInputs; i++)
            {
                float angleDeg = -90f + i * 72f;
                float rad = angleDeg * Mathf.Deg2Rad;
                pts[i] = center + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * radius;
            }

            // Draw double arcane circle framing the pentagram
            int circleSteps = 32;
            Color ringCol = new Color(LineCol.r, LineCol.g, LineCol.b, 0.36f);
            for (int i = 0; i < circleSteps; i++)
            {
                float a0 = (i / (float)circleSteps) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)circleSteps) * Mathf.PI * 2f;
                Vector2 p0 = center + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * radius;
                Vector2 p1 = center + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * radius;
                DrawLine(p0, p1, 2f, ringCol);
                Vector2 q0 = center + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * (radius - 12f);
                Vector2 q1 = center + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * (radius - 12f);
                DrawLine(q0, q1, 1.2f, ringCol);
            }

            // Draw the 5-pointed star lines (0->2->4->1->3->0)
            int[] starOrder = { 0, 2, 4, 1, 3, 0 };
            for (int i = 0; i < 5; i++)
                DrawLine(pts[starOrder[i]], pts[starOrder[i + 1]], 3.5f, LineCol);

            // Animated arcane energy beams connecting filled slots into the center result square
            float beamPulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.5f);
            for (int i = 0; i < _selected.Count && i < MaxInputs; i++)
            {
                int tier = GetTierOf(_selected[i].Def);
                Color bc = Color.Lerp(TierColors[tier], Color.white, 0.25f * beamPulse);
                bc.a = 0.55f + 0.35f * beamPulse;
                DrawLine(pts[i], center, 3f + beamPulse * 1.5f, bc);
            }

            // Draw 5 input slots on pentagram vertices
            const float slotSize = 68f;
            for (int i = 0; i < MaxInputs; i++)
            {
                Rect sr = new Rect(pts[i].x - slotSize * 0.5f, pts[i].y - slotSize * 0.5f, slotSize, slotSize);
                if (i < _selected.Count)
                {
                    var item = _selected[i];
                    int tier = GetTierOf(item.Def);
                    Frame(sr, TierColors[tier], Color.Lerp(SlotBg, TierColors[tier], 0.25f), 3f);
                    DrawItemIcon(new Rect(sr.x + 10, sr.y + 10, sr.width - 20, sr.height - 20), item.Def, tier);
                    if (GUI.Button(sr, GUIContent.none, GUIStyle.none))
                        _selected.RemoveAt(i);
                }
                else
                {
                    Frame(sr, LineCol, SlotBg, 2.5f);
                    GUI.Label(sr, $"{i + 1}", _smallStyle);
                }
            }

            // Center result square slot
            const float resSize = 82f;
            Rect rr = new Rect(center.x - resSize * 0.5f, center.y - resSize * 0.5f, resSize, resSize);
            if (_lastResult != null)
            {
                float pulse = 0.65f + 0.35f * Mathf.Sin((Time.unscaledTime - _resultShownTime) * 5f);
                Color tc = TierColors[Mathf.Clamp(_lastResultTier, 0, 3)];
                Frame(rr, tc, Color.Lerp(PageCol, tc, 0.28f * pulse), 4f);
                DrawItemIcon(new Rect(rr.x + 12, rr.y + 12, rr.width - 24, rr.height - 24), _lastResult, _lastResultTier);

                // Clearly display crafted result name & rarity right beneath the center slot
                Rect resTag = new Rect(center.x - 108f, rr.yMax + 6f, 216f, 40f);
                Frame(resTag, tc, new Color(0.11f, 0.08f, 0.14f, 0.92f), 2f);
                var oldC = GUI.color;
                GUI.color = tc;
                GUI.Label(resTag, $"{_lastResult.DisplayName}\n({TierNames[_lastResultTier]})", _btnStyle);
                GUI.color = oldC;
            }
            else
            {
                Frame(rr, GoldCol, new Color(0.90f, 0.80f, 0.62f), 3f);
                GUI.Label(rr, "?", _titleStyle);
            }

            // Odds readout + Craft button
            ComputeOdds(out _, out _, out string ruleNote);
            GUI.Label(new Rect(px + 24, py + 432, pw - 48, 36), ruleNote, _labelStyle);

            if (Time.unscaledTime < _noticeUntil && !string.IsNullOrEmpty(_notice))
                GUI.Label(new Rect(px + 24, py + 468, pw - 48, 28), _notice, _smallStyle);

            Rect craftBtn = new Rect(px + (pw - 220f) * 0.5f, py + 506f, 220f, 46f);
            bool canCraft = _selected.Count >= 2;
            if (Button(craftBtn, canCraft ? $"GHÉP ({_selected.Count}/5)" : "CHỌN ÍT NHẤT 2",
                    canCraft ? new Color(0.95f, 0.76f, 0.28f) : new Color(0.45f, 0.40f, 0.42f),
                    canCraft ? new Color(0.36f, 0.16f, 0.44f) : new Color(0.28f, 0.24f, 0.26f)))
            {
                if (canCraft) ExecuteCraft();
            }

            GUI.Label(new Rect(px + 16, py + 558, pw - 32, 26), "Bấm vào ô trên ngôi sao để bỏ ra", _smallStyle);
        }

        void DrawRightInventoryPage(float px, float py, float pw, float ph)
        {
            GUI.Label(new Rect(px + 20, py + 14, pw - 110, 34), "Inventory", _titleStyle);

            var mgr = GridInventoryManager.Instance;
            // Only show items that are NOT currently placed on the pentagram
            var available = new List<BagItemInstance>();
            if (mgr != null)
            {
                for (int i = 0; i < mgr.AllItems.Count; i++)
                {
                    var it = mgr.AllItems[i];
                    if (it != null && it.Def != null && !_selected.Contains(it))
                        available.Add(it);
                }
            }
            int total = available.Count;

            const int cols = 3;
            const float cellW = 128f;
            const float cellH = 128f;
            const float gap = 12f;
            int rows = Mathf.Max(3, Mathf.CeilToInt((float)total / cols));

            Rect viewRect = new Rect(px + 28f, py + 62f, pw - 56f, ph - 92f);
            Frame(new Rect(viewRect.x - 4, viewRect.y - 4, viewRect.width + 8, viewRect.height + 8), GoldCol, new Color(0.87f, 0.78f, 0.63f), 2f);

            float contentH = rows * (cellH + gap);
            _bagScroll = GUI.BeginScrollView(viewRect, _bagScroll, new Rect(0, 0, viewRect.width - 20f, Mathf.Max(viewRect.height, contentH)));

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    int idx = r * cols + c;
                    Rect cell = new Rect(c * (cellW + gap), r * (cellH + gap), cellW, cellH);

                    if (idx >= total)
                    {
                        Frame(cell, new Color(0.68f, 0.58f, 0.46f), SlotBg, 1.5f);
                        continue;
                    }

                    var item = available[idx];
                    int tier = GetTierOf(item.Def);
                    Color border = TierColors[tier];
                    Color bg = Color.Lerp(SlotBg, TierColors[tier], 0.16f);

                    Frame(cell, border, bg, 2.5f);
                    DrawItemIcon(new Rect(cell.x + (cell.width - 44f) * 0.5f, cell.y + 12f, 44f, 44f), item.Def, tier);
                    GUI.Label(new Rect(cell.x + 6, cell.y + 60, cell.width - 12, 42), item.Def.DisplayName, _labelStyle);
                    GUI.Label(new Rect(cell.x + 6, cell.y + 102, cell.width - 12, 20), TierNames[tier], _smallStyle);

                    if (GUI.Button(cell, GUIContent.none, GUIStyle.none))
                        ToggleItemSelection(item);
                }
            }

            GUI.EndScrollView();
        }
    }
}
