using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DungeonDACN.Inventory
{
    /// <summary>
    /// Open-book styled 2D Grid Inventory UI bound to 'I'.
    /// Left page: Looted Items & Item Details.
    /// Right page: Equipped 2D backpack grid (polyomino placement, rotation, synergy tiles) & Combat Stats.
    /// </summary>
    public class GridInventoryUI : MonoBehaviour
    {
        public static GridInventoryUI Instance { get; private set; }

        public bool IsOpen { get; private set; }

        [Header("Kich thuoc & Bo cuc sach")]
        [SerializeField] Vector2 bookSize = new Vector2(740f, 460f);
        [SerializeField] float cellSize = 46f;
        [SerializeField] float cellGap = 1f;
        [SerializeField] float lootListHeight = 232f;

        [Header("Mau sac chu & O luoi")]
        [SerializeField] Color inkDark = new Color(0.20f, 0.13f, 0.08f, 1f);
        [SerializeField] Color inkMid = new Color(0.32f, 0.22f, 0.14f, 1f);
        [SerializeField] Color inkSub = new Color(0.40f, 0.28f, 0.18f, 1f);
        [SerializeField] Color emptyCellColor = new Color(0.87f, 0.81f, 0.69f, 0.95f);
        [SerializeField] Color lockedCellColor = new Color(0.75f, 0.69f, 0.58f, 0.9f);
        [SerializeField] Color synergyCellColor = new Color(0.93f, 0.84f, 0.60f, 0.98f);
        [SerializeField] Color synergyBorderColor = new Color(0.76f, 0.53f, 0.14f, 1f);

        [Header("Co chu")]
        [SerializeField] int titleFontSize = 15;
        [SerializeField] int headerFontSize = 13;
        [SerializeField] int labelFontSize = 11;
        [SerializeField] int smallFontSize = 10;

        BagItemInstance _heldItem;
        int _heldRotation;
        BagItemInstance _hoveredItem;
        Vector2 _stashScroll;

        string _toastMessage;
        float _toastUntil;

        Texture2D _whiteTex;
        Texture2D _bookBgTex;
        Texture2D _scrollBgTex;
        Texture2D _btnNormalTex;
        Texture2D _btnHoverTex;
        Texture2D _btnActiveTex;

        readonly Dictionary<string, Texture2D> _iconCache = new();

        GUIStyle _titleStyle;
        GUIStyle _headerStyle;
        GUIStyle _labelStyle;
        GUIStyle _smallLabelStyle;
        GUIStyle _buttonStyle;
        GUIStyle _scrollBoxStyle;
        GUIStyle _cellTextStyle;
        GUIStyle _toastTextStyle;
        bool _stylesInit;

        PlayerInputReader _cachedInput;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("GridInventoryUI");
            go.AddComponent<GridInventoryUI>();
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

        void OnEnable()
        {
            if (GridInventoryManager.Instance != null)
                GridInventoryManager.Instance.ProcTriggered += ShowToast;
        }

        void OnDisable()
        {
            if (GridInventoryManager.Instance != null)
                GridInventoryManager.Instance.ProcTriggered -= ShowToast;
        }

        void ShowToast(string msg)
        {
            _toastMessage = msg;
            _toastUntil = Time.unscaledTime + 2.8f;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void Update()
        {
            if (DungeonDACN.UI.MainMenuUI.Instance != null && DungeonDACN.UI.MainMenuUI.Instance.IsOpen)
                return;

            bool togglePressed;
            bool rotatePressed;
            bool closePressed;

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            togglePressed = kb != null && kb.iKey.wasPressedThisFrame;
            rotatePressed = kb != null && kb.rKey.wasPressedThisFrame;
            closePressed = kb != null && kb.escapeKey.wasPressedThisFrame;
#else
            togglePressed = Input.GetKeyDown(KeyCode.I);
            rotatePressed = Input.GetKeyDown(KeyCode.R);
            closePressed = Input.GetKeyDown(KeyCode.Escape);
#endif

            if (togglePressed)
                SetOpen(!IsOpen);
            else if (IsOpen && closePressed)
                SetOpen(false);

            if (IsOpen && _heldItem != null && rotatePressed)
                _heldRotation = (_heldRotation + 1) % 4;
        }

        public void SetOpen(bool open)
        {
            if (IsOpen == open) return;
            IsOpen = open;

            if (!IsOpen && _heldItem != null)
            {
                GridInventoryManager.Instance?.MoveToStash(_heldItem);
                _heldItem = null;
            }

            bool isOnline = DungeonDACN.Networking.P2PNetworkManager.Instance != null &&
                            DungeonDACN.Networking.P2PNetworkManager.Instance.IsOnline;

            if (!isOnline)
                Time.timeScale = IsOpen ? 0f : 1f;

            if (_cachedInput == null)
            {
                var player = GameObject.Find("Player");
                if (player != null) _cachedInput = player.GetComponent<PlayerInputReader>();
            }
            if (_cachedInput != null)
                _cachedInput.enabled = !IsOpen;
        }

        void OnValidate()
        {
            _stylesInit = false;
        }

        void EnsureStyles()
        {
            if (_stylesInit) return;
            _stylesInit = true;

            _whiteTex = Texture2D.whiteTexture;
            _bookBgTex = CreateOpenBookTexture(Mathf.RoundToInt(bookSize.x), Mathf.RoundToInt(bookSize.y));
            _scrollBgTex = MakeSolidTex(new Color(0.86f, 0.80f, 0.68f, 0.78f));
            _btnNormalTex = MakeBorderedTex(new Color(0.84f, 0.77f, 0.64f, 1f), new Color(0.46f, 0.34f, 0.22f, 0.85f));
            _btnHoverTex = MakeBorderedTex(new Color(0.92f, 0.86f, 0.74f, 1f), new Color(0.62f, 0.44f, 0.24f, 1f));
            _btnActiveTex = MakeBorderedTex(new Color(0.74f, 0.65f, 0.50f, 1f), new Color(0.36f, 0.25f, 0.16f, 1f));

            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = titleFontSize,
                fontStyle = FontStyle.Bold,
                normal = { textColor = inkDark }
            };

            _headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = headerFontSize,
                fontStyle = FontStyle.Bold,
                normal = { textColor = inkDark }
            };

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = labelFontSize,
                fontStyle = FontStyle.Bold,
                wordWrap = true,
                normal = { textColor = inkMid }
            };

            _smallLabelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = smallFontSize,
                wordWrap = true,
                normal = { textColor = inkSub }
            };

            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(6, 6, 3, 3),
                normal = { background = _btnNormalTex, textColor = inkDark },
                hover = { background = _btnHoverTex, textColor = inkDark },
                active = { background = _btnActiveTex, textColor = inkDark },
                focused = { background = _btnHoverTex, textColor = inkDark }
            };

            _scrollBoxStyle = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(4, 4, 4, 4),
                normal = { background = _scrollBgTex }
            };

            _cellTextStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 9,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };

            _toastTextStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = inkDark }
            };
        }

        void OnGUI()
        {
            EnsureStyles();

            // Parchment toast notification when an enemy drops loot
            if (!string.IsNullOrEmpty(_toastMessage) && Time.unscaledTime < _toastUntil)
            {
                float tw = 310f;
                Rect toastRect = new Rect((Screen.width - tw) * 0.5f, 18f, tw, 30f);
                DrawSolidRect(toastRect, new Color(0.92f, 0.87f, 0.76f, 0.96f));
                DrawRectBorder(toastRect, new Color(0.42f, 0.28f, 0.16f, 0.95f), 2f);
                GUI.Label(toastRect, _toastMessage, _toastTextStyle);
            }

            if (!IsOpen) return;
            var mgr = GridInventoryManager.Instance;
            if (mgr == null) return;

            // Soft dimmed backdrop behind the open book
            DrawSolidRect(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.06f, 0.04f, 0.03f, 0.58f));

            float bookW = Mathf.Min(bookSize.x, Screen.width - 28f);
            float bookH = Mathf.Min(bookSize.y, Screen.height - 28f);
            Rect bookRect = new Rect((Screen.width - bookW) * 0.5f, (Screen.height - bookH) * 0.5f, bookW, bookH);

            // Drop shadow behind book
            DrawSolidRect(new Rect(bookRect.x + 6f, bookRect.y + 8f, bookRect.width, bookRect.height), new Color(0f, 0f, 0f, 0.45f));
            GUI.DrawTexture(bookRect, _bookBgTex, ScaleMode.StretchToFill);

            Event evt = Event.current;
            if (_heldItem != null && evt.type == EventType.MouseDown && evt.button == 1)
            {
                _heldRotation = (_heldRotation + 1) % 4;
                evt.Use();
            }

            // Close tab on top-right corner of the book
            Rect closeRect = new Rect(bookRect.xMax - 42f, bookRect.y + 18f, 24f, 22f);
            if (GUI.Button(closeRect, "X", _buttonStyle))
                SetOpen(false);

            // Compute left and right page inner bounds (aligned around the center spine)
            float spineX = bookRect.x + bookW * 0.5f;
            float leftPageX = bookRect.x + 42f;
            float pageW = (bookW * 0.5f) - 62f;
            float pageY = bookRect.y + 34f;
            float pageH = bookH - 68f;

            // LEFT PAGE: Looted Items & Item Details
            Rect leftPageRect = new Rect(leftPageX, pageY, pageW, pageH);
            GUILayout.BeginArea(leftPageRect);
            DrawLeftPage(mgr, evt, pageW);
            GUILayout.EndArea();

            // RIGHT PAGE: Equipped 2D Grid & Compact Stats
            Rect rightPageRect = new Rect(spineX + 20f, pageY, pageW, pageH);
            GUILayout.BeginArea(rightPageRect);
            DrawRightPage(mgr, evt, pageW);
            GUILayout.EndArea();

            // Footer hint along bottom of right page
            Rect hintRect = new Rect(bookRect.x + 46f, bookRect.yMax - 28f, bookW - 92f, 18f);
            GUI.Label(hintRect, "LMB: Pick/Place   •   R / RMB: Rotate 90°   •   RMB placed: Return   •   ✦: +50% Synergy Tile", _smallLabelStyle);

            if (_heldItem != null)
                DrawHeldItemCursor(evt.mousePosition);
        }

        Texture2D GetItemIcon(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return null;
            if (_iconCache.TryGetValue(itemId, out var tex)) return tex;

            tex = Resources.Load<Texture2D>($"InventoryIcons/{itemId}");
            if (tex != null)
            {
                tex.filterMode = FilterMode.Point;
                tex.wrapMode = TextureWrapMode.Clamp;
            }
            _iconCache[itemId] = tex;
            return tex;
        }

        void DrawLeftPage(GridInventoryManager mgr, Event evt, float pageW)
        {
            int lootedCount = 0;
            for (int i = 0; i < mgr.AllItems.Count; i++)
                if (!mgr.AllItems[i].IsInBag && mgr.AllItems[i] != _heldItem) lootedCount++;

            GUILayout.BeginHorizontal();
            GUILayout.Label($"Looted Items ({lootedCount})", _titleStyle);
            GUILayout.FlexibleSpace();
            if (_heldItem != null)
            {
                if (GUILayout.Button("Put Back", _buttonStyle, GUILayout.Width(72f), GUILayout.Height(20f)))
                {
                    mgr.MoveToStash(_heldItem);
                    _hoveredItem = _heldItem;
                    _heldItem = null;
                }
            }
            GUILayout.EndHorizontal();

            DrawRuleLine(pageW - 4f);
            GUILayout.Space(4f);

            // Scroll view directly inside vertical layout so items are never clipped by nested BeginArea
            _stashScroll = GUILayout.BeginScrollView(_stashScroll, _scrollBoxStyle, GUILayout.Width(pageW - 4f), GUILayout.Height(lootListHeight));

            if (_heldItem != null)
            {
                Color prevBg = GUI.backgroundColor;
                GUI.backgroundColor = new Color(0.68f, 0.90f, 0.72f, 1f);
                if (GUILayout.Button($"Put Back: {_heldItem.Def.DisplayName}", _buttonStyle, GUILayout.Height(26f)))
                {
                    mgr.MoveToStash(_heldItem);
                    _hoveredItem = _heldItem;
                    _heldItem = null;
                }
                GUI.backgroundColor = prevBg;
            }

            for (int i = 0; i < mgr.AllItems.Count; i++)
            {
                var item = mgr.AllItems[i];
                if (item.IsInBag || item == _heldItem) continue;

                var icon = GetItemIcon(item.Def.Id);
                string label = $"{item.Def.DisplayName} ({item.Def.Category}, {item.Def.BaseShape.Length}c)";
                var content = icon != null ? new GUIContent($" {label}", icon) : new GUIContent(label);

                if (GUILayout.Button(content, _buttonStyle, GUILayout.Height(28f)))
                {
                    if (_heldItem != null)
                        mgr.MoveToStash(_heldItem);
                    _heldItem = item;
                    _heldRotation = item.Rotation;
                    _hoveredItem = item;
                }
            }
            if (lootedCount == 0 && _heldItem == null)
                GUILayout.Label("Defeat enemies to loot items!", _smallLabelStyle);

            GUILayout.EndScrollView();

            Rect listBgRect = GUILayoutUtility.GetLastRect();
            if (_heldItem != null && evt.type == EventType.MouseDown && evt.button == 0 && listBgRect.Contains(evt.mousePosition))
            {
                mgr.MoveToStash(_heldItem);
                _hoveredItem = _heldItem;
                _heldItem = null;
                evt.Use();
            }

            GUILayout.Space(8f);
            DrawRuleLine(pageW - 4f);
            GUILayout.Space(4f);
            DrawInspectorSection(mgr);
        }

        void DrawRightPage(GridInventoryManager mgr, Event evt, float pageW)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"Equipped Grid ({mgr.UnlockedCount}/{GridInventoryManager.MaxCols * GridInventoryManager.MaxRows})", _titleStyle);
            GUILayout.FlexibleSpace();
            GUI.enabled = mgr.CanExpandSlot();
            if (GUILayout.Button(mgr.CanExpandSlot() ? "+1 Slot" : "MAX", _buttonStyle, GUILayout.Width(64f), GUILayout.Height(20f)))
                mgr.TryExpandNextSlot(bypassCost: true);
            GUI.enabled = true;
            GUILayout.EndHorizontal();

            DrawRuleLine(pageW - 4f);
            GUILayout.Space(8f);

            float gridW = GridInventoryManager.MaxCols * (cellSize + cellGap) - cellGap;
            float gridH = GridInventoryManager.MaxRows * (cellSize + cellGap) - cellGap;

            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            Rect gridRect = GUILayoutUtility.GetRect(gridW, gridH, GUILayout.ExpandWidth(false));
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            Vector2 mouse = evt.mousePosition;

            int hoverX = -1, hoverY = -1;
            if (gridRect.Contains(mouse))
            {
                hoverX = Mathf.FloorToInt((mouse.x - gridRect.x) / (cellSize + cellGap));
                hoverY = Mathf.FloorToInt((mouse.y - gridRect.y) / (cellSize + cellGap));
            }

            HashSet<Vector2Int> previewCells = null;
            bool previewCanPlace = false;

            if (_heldItem != null && hoverX >= 0 && hoverY >= 0)
            {
                previewCells = new HashSet<Vector2Int>();
                var cells = _heldItem.Def.GetRotatedCells(_heldRotation);
                for (int i = 0; i < cells.Length; i++)
                    previewCells.Add(new Vector2Int(hoverX + cells[i].x, hoverY + cells[i].y));

                previewCanPlace = mgr.CanPlaceItem(_heldItem, hoverX, hoverY, _heldRotation);
            }

            if (hoverX >= 0 && hoverY >= 0)
                _hoveredItem = mgr.GetItemAt(hoverX, hoverY);

            Color borderNorm = new Color(0.54f, 0.42f, 0.30f, 0.38f);
            Color itemEdgeCol = new Color(0.24f, 0.16f, 0.10f, 0.65f);

            for (int y = 0; y < GridInventoryManager.MaxRows; y++)
            {
                for (int x = 0; x < GridInventoryManager.MaxCols; x++)
                {
                    Rect cellRect = new Rect(
                        gridRect.x + x * (cellSize + cellGap),
                        gridRect.y + y * (cellSize + cellGap),
                        cellSize,
                        cellSize);

                    bool unlocked = mgr.IsCellUnlocked(x, y);
                    bool isSynergy = mgr.IsSynergyTile(x, y);
                    var item = mgr.GetItemAt(x, y);

                    Color bg;
                    if (!unlocked) bg = lockedCellColor;
                    else if (item != null) { bg = item.Def.AccentColor * 0.78f; bg.a = 0.97f; }
                    else if (isSynergy) bg = synergyCellColor;
                    else bg = emptyCellColor;

                    DrawSolidRect(cellRect, bg);

                    // For multi-cell items, fill the tiny gap between adjacent cells of the SAME item
                    // and only draw thin borders on the outer silhouette (no slicing lines through items!)
                    if (item != null)
                    {
                        bool sameTop = y > 0 && mgr.GetItemAt(x, y - 1) == item;
                        bool sameBottom = y < GridInventoryManager.MaxRows - 1 && mgr.GetItemAt(x, y + 1) == item;
                        bool sameLeft = x > 0 && mgr.GetItemAt(x - 1, y) == item;
                        bool sameRight = x < GridInventoryManager.MaxCols - 1 && mgr.GetItemAt(x + 1, y) == item;

                        if (sameRight && cellGap > 0f)
                            DrawSolidRect(new Rect(cellRect.xMax, cellRect.y, cellGap, cellRect.height), bg);
                        if (sameBottom && cellGap > 0f)
                            DrawSolidRect(new Rect(cellRect.x, cellRect.yMax, cellRect.width, cellGap), bg);

                        Color edge = (unlocked && isSynergy) ? synergyBorderColor : itemEdgeCol;
                        if (!sameTop) DrawSolidRect(new Rect(cellRect.x, cellRect.y, cellRect.width, 1f), edge);
                        if (!sameBottom) DrawSolidRect(new Rect(cellRect.x, cellRect.yMax - 1f, cellRect.width, 1f), edge);
                        if (!sameLeft) DrawSolidRect(new Rect(cellRect.x, cellRect.y, 1f, cellRect.height), edge);
                        if (!sameRight) DrawSolidRect(new Rect(cellRect.xMax - 1f, cellRect.y, 1f, cellRect.height), edge);
                    }
                    else
                    {
                        DrawRectBorder(cellRect, (unlocked && isSynergy) ? synergyBorderColor : borderNorm, 1f);
                    }

                    if (previewCells != null && previewCells.Contains(new Vector2Int(x, y)))
                        DrawSolidRect(cellRect, previewCanPlace ? new Color(0.2f, 0.78f, 0.35f, 0.42f) : new Color(0.85f, 0.18f, 0.18f, 0.45f));

                    if (!unlocked)
                    {
                        var prev = _cellTextStyle.normal.textColor;
                        _cellTextStyle.normal.textColor = new Color(0.45f, 0.36f, 0.26f, 0.55f);
                        GUI.Label(cellRect, "X", _cellTextStyle);
                        _cellTextStyle.normal.textColor = prev;
                    }
                    else if (item == null && isSynergy)
                    {
                        var prev = _cellTextStyle.normal.textColor;
                        _cellTextStyle.normal.textColor = new Color(0.72f, 0.48f, 0.12f, 0.9f);
                        GUI.Label(cellRect, "✦", _cellTextStyle);
                        _cellTextStyle.normal.textColor = prev;
                    }
                }
            }

            // Pass 2: Draw each equipped item's pixel-art icon cleanly sized inside its actual cells
            for (int i = 0; i < mgr.AllItems.Count; i++)
            {
                var item = mgr.AllItems[i];
                if (!item.IsInBag) continue;

                var cells = item.GetCells();
                int maxX = 0, maxY = 0;
                for (int c = 0; c < cells.Length; c++)
                {
                    if (cells[c].x > maxX) maxX = cells[c].x;
                    if (cells[c].y > maxY) maxY = cells[c].y;
                }

                // Check if the item is L-shaped (bounding box has a hole used by another item)
                bool hasHole = (maxX + 1) * (maxY + 1) > cells.Length;

                Rect anchorCell = new Rect(
                    gridRect.x + item.GridX * (cellSize + cellGap),
                    gridRect.y + item.GridY * (cellSize + cellGap),
                    cellSize,
                    cellSize);

                Rect boxRect = new Rect(
                    anchorCell.x,
                    anchorCell.y,
                    (maxX + 1) * cellSize + maxX * cellGap,
                    (maxY + 1) * cellSize + maxY * cellGap);

                var icon = GetItemIcon(item.Def.Id);
                if (icon != null)
                {
                    Rect iconRect;
                    if (hasHole)
                    {
                        // Draw at the centroid of actual occupied cells and cap to 1 cell size
                        // so L-shaped items never overlap another item tucked in their corner!
                        Vector2 centroid = Vector2.zero;
                        for (int c = 0; c < cells.Length; c++)
                        {
                            centroid.x += gridRect.x + (item.GridX + cells[c].x) * (cellSize + cellGap) + cellSize * 0.5f;
                            centroid.y += gridRect.y + (item.GridY + cells[c].y) * (cellSize + cellGap) + cellSize * 0.5f;
                        }
                        centroid /= cells.Length;
                        float side = cellSize - 6f;
                        iconRect = new Rect(centroid.x - side * 0.5f, centroid.y - side * 0.5f, side, side);
                    }
                    else
                    {
                        float side = Mathf.Min(boxRect.width, boxRect.height) - 8f;
                        iconRect = new Rect(
                            boxRect.center.x - side * 0.5f,
                            boxRect.center.y - side * 0.5f,
                            side,
                            side);
                    }

                    Matrix4x4 prevMatrix = GUI.matrix;
                    if (item.Rotation != 0)
                        GUIUtility.RotateAroundPivot(item.Rotation * 90f, iconRect.center);

                    GUI.DrawTexture(iconRect, icon, ScaleMode.ScaleToFit, true);
                    GUI.matrix = prevMatrix;
                }
                else
                {
                    GUI.Label(anchorCell, ShortName(item.Def.DisplayName), _cellTextStyle);
                }

                if (item.ActiveSynergyLinks > 0 || item.OnSynergyTile)
                {
                    Rect starRect = new Rect(anchorCell.xMax - 13f, anchorCell.y + 1f, 12f, 12f);
                    var prevCol = _cellTextStyle.normal.textColor;
                    _cellTextStyle.normal.textColor = new Color(1f, 0.90f, 0.25f, 1f);
                    GUI.Label(starRect, "★", _cellTextStyle);
                    _cellTextStyle.normal.textColor = prevCol;
                }
            }

            if (evt.type == EventType.MouseDown && gridRect.Contains(mouse) && hoverX >= 0 && hoverY >= 0)
            {
                var clickedItem = mgr.GetItemAt(hoverX, hoverY);

                if (evt.button == 0)
                {
                    if (_heldItem == null && clickedItem != null)
                    {
                        _heldItem = clickedItem;
                        _heldRotation = clickedItem.Rotation;
                        mgr.MoveToStash(clickedItem);
                    }
                    else if (_heldItem != null && mgr.PlaceItem(_heldItem, hoverX, hoverY, _heldRotation))
                    {
                        _heldItem = null;
                    }
                    evt.Use();
                }
                else if (evt.button == 1 && _heldItem == null && clickedItem != null)
                {
                    mgr.MoveToStash(clickedItem);
                    evt.Use();
                }
            }

            GUILayout.Space(10f);
            DrawRuleLine(pageW - 4f);
            GUILayout.Space(6f);
            DrawCompactStats(mgr);

            GUILayout.FlexibleSpace();
            GUILayout.Label($"Pool: {BagItemCatalog.All.Count} basic items", _smallLabelStyle);
        }

        void DrawCompactStats(GridInventoryManager mgr)
        {
            var s = mgr.Stats;
            string line1 = $"DMG +{s.BonusDamage}  •  HP +{s.BonusMaxHp}  •  SPD +{s.BonusMoveSpeed:F1}  •  ASPD +{s.AttackSpeedPercent:F0}%  •  CRIT +{s.CritChancePercent:F0}%";
            GUILayout.Label(line1, _labelStyle);

            var fx = new List<string>();
            if (s.BurnDamage > 0) fx.Add($"Burn {s.BurnDamage}");
            if (s.LifeStealAmount > 0) fx.Add($"Steal +{s.LifeStealAmount}");
            if (s.LightningDamage > 0) fx.Add($"Shock +{s.LightningDamage}");
            if (s.HasHealingPulse) fx.Add($"Heal +{s.HealingPulseValue}/{s.HealingPulseCooldown:F0}s");
            if (s.HasShockwave) fx.Add($"Wave {s.ShockwaveDamage}/{s.ShockwaveCooldown:F0}s");
            fx.Add($"Synergies: {s.ActiveSynergiesCount}");

            GUILayout.Label(string.Join("  •  ", fx), _smallLabelStyle);
        }

        void DrawInspectorSection(GridInventoryManager mgr)
        {
            var target = _heldItem ?? _hoveredItem;
            GUILayout.BeginHorizontal();
            GUILayout.Label("Item Details", _headerStyle);
            GUILayout.FlexibleSpace();
            if (target != null && (target.IsInBag || target == _heldItem))
            {
                if (GUILayout.Button("Unequip", _buttonStyle, GUILayout.Width(68f), GUILayout.Height(18f)))
                {
                    mgr.MoveToStash(target);
                    if (_heldItem == target) _heldItem = null;
                }
            }
            GUILayout.EndHorizontal();

            if (target == null)
            {
                GUILayout.Label("Select or hover an item.", _smallLabelStyle);
                return;
            }

            string syn = target.Def.HasAdjacencySynergy ? $"\nSynergy: {target.Def.SynergyNote}" : "";
            var icon = GetItemIcon(target.Def.Id);
            GUILayout.BeginHorizontal();
            if (icon != null)
            {
                Rect iconBox = GUILayoutUtility.GetRect(36f, 36f, GUILayout.Width(36f), GUILayout.Height(36f));
                DrawSolidRect(iconBox, target.Def.AccentColor * 0.45f);
                DrawRectBorder(iconBox, new Color(0.46f, 0.34f, 0.22f, 0.9f), 1f);
                GUI.DrawTexture(new Rect(iconBox.x + 2f, iconBox.y + 2f, 32f, 32f), icon, ScaleMode.ScaleToFit, true);
                GUILayout.Space(6f);
            }
            GUILayout.Label($"{target.Def.DisplayName} ({target.Def.Category})\n{target.Def.Description}{syn}", _smallLabelStyle);
            GUILayout.EndHorizontal();
        }

        void DrawRuleLine(float width)
        {
            Rect r = GUILayoutUtility.GetRect(width, 2f, GUILayout.ExpandWidth(false));
            DrawSolidRect(new Rect(r.x, r.y + 1f, width, 1f), new Color(0.50f, 0.38f, 0.25f, 0.55f));
        }

        void DrawHeldItemCursor(Vector2 mousePos)
        {
            const float mini = 18f;
            var cells = _heldItem.Def.GetRotatedCells(_heldRotation);
            int maxX = 0, maxY = 0;
            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i].x > maxX) maxX = cells[i].x;
                if (cells[i].y > maxY) maxY = cells[i].y;
                Rect r = new Rect(
                    mousePos.x + cells[i].x * (mini + 2f) + 8f,
                    mousePos.y + cells[i].y * (mini + 2f) + 8f,
                    mini,
                    mini);
                Color c = _heldItem.Def.AccentColor;
                c.a = 0.78f;
                DrawSolidRect(r, c);
                DrawRectBorder(r, new Color(0.24f, 0.16f, 0.08f, 1f), 1.5f);
            }

            var icon = GetItemIcon(_heldItem.Def.Id);
            if (icon != null)
            {
                Rect box = new Rect(
                    mousePos.x + 8f,
                    mousePos.y + 8f,
                    (maxX + 1) * mini + maxX * 2f,
                    (maxY + 1) * mini + maxY * 2f);
                float side = Mathf.Min(box.width, box.height);
                Rect ir = new Rect(box.center.x - side * 0.5f, box.center.y - side * 0.5f, side, side);
                Matrix4x4 prevMatrix = GUI.matrix;
                if (_heldRotation != 0)
                    GUIUtility.RotateAroundPivot(_heldRotation * 90f, ir.center);
                GUI.DrawTexture(ir, icon, ScaleMode.ScaleToFit, true);
                GUI.matrix = prevMatrix;
            }
        }

        static string ShortName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            return name.Length <= 5 ? name : name.Substring(0, 5);
        }

        void DrawSolidRect(Rect r, Color c)
        {
            Color prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, _whiteTex);
            GUI.color = prev;
        }

        void DrawRectBorder(Rect r, Color c, float thickness)
        {
            DrawSolidRect(new Rect(r.x, r.y, r.width, thickness), c);
            DrawSolidRect(new Rect(r.x, r.yMax - thickness, r.width, thickness), c);
            DrawSolidRect(new Rect(r.x, r.y, thickness, r.height), c);
            DrawSolidRect(new Rect(r.xMax - thickness, r.y, thickness, r.height), c);
        }

        #region Procedural Open Book Textures

        static Texture2D CreateOpenBookTexture(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color leatherOuter = new Color(0.28f, 0.17f, 0.11f, 1f);
            Color leatherTrim = new Color(0.46f, 0.31f, 0.19f, 1f);
            Color pageEdgeDark = new Color(0.64f, 0.56f, 0.44f, 1f);
            Color pageEdgeLight = new Color(0.84f, 0.77f, 0.65f, 1f);
            Color parchmentA = new Color(0.92f, 0.87f, 0.77f, 1f);
            Color parchmentB = new Color(0.88f, 0.82f, 0.71f, 1f);
            Color sepiaBorder = new Color(0.56f, 0.44f, 0.30f, 1f);
            Color spineDark = new Color(0.32f, 0.22f, 0.14f, 1f);

            int halfW = w / 2;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int dx = Mathf.Min(x, w - 1 - x);
                    int dy = Mathf.Min(y, h - 1 - y);

                    // Rounded outer leather cover corner
                    if (dx < 8 && dy < 8 && Vector2.Distance(new Vector2(dx, dy), new Vector2(8, 8)) > 8f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    // Outer leather cover border
                    if (dx < 10 || dy < 10)
                    {
                        float b = (dx < 3 || dy < 3) ? 0.75f : 1f;
                        Color col = ((dx == 9 || dy == 9) ? leatherTrim : leatherOuter) * b;
                        col.a = 1f;
                        tex.SetPixel(x, y, col);
                        continue;
                    }

                    // Stacked paper edges along left, right, and bottom
                    if (dx < 22 || y < 18)
                    {
                        int stripe = (dx < 22 ? dx : y) % 3;
                        Color ec = (stripe == 0) ? pageEdgeDark : pageEdgeLight;
                        tex.SetPixel(x, y, ec);
                        continue;
                    }

                    // Parchment paper interior
                    float n = (Mathf.PerlinNoise(x * 0.04f, y * 0.04f) - 0.5f) * 0.045f;
                    Color pc = Color.Lerp(parchmentB, parchmentA, (float)y / h);
                    pc.r = Mathf.Clamp01(pc.r + n);
                    pc.g = Mathf.Clamp01(pc.g + n * 0.9f);
                    pc.b = Mathf.Clamp01(pc.b + n * 0.7f);

                    // Center spine fold shadow
                    int distSpine = Mathf.Abs(x - halfW);
                    if (distSpine < 2)
                    {
                        pc = spineDark;
                    }
                    else if (distSpine < 36)
                    {
                        float t = (distSpine - 2f) / 34f;
                        pc = Color.Lerp(pc * 0.62f, pc, Mathf.SmoothStep(0f, 1f, t));
                    }

                    // Thin sepia double-frame inside each page
                    int px = x < halfW ? x : x - halfW;
                    int py = y;
                    int pLeft = x < halfW ? 30 : 14;
                    int pRight = x < halfW ? halfW - 14 : (w - halfW) - 30;
                    int pBot = 26;
                    int pTop = h - 22;

                    bool outerFrame = (px == pLeft || px == pRight) && py >= pBot && py <= pTop
                                   || (py == pBot || py == pTop) && px >= pLeft && px <= pRight;
                    bool innerFrame = (px == pLeft + 4 || px == pRight - 4) && py >= pBot + 4 && py <= pTop - 4
                                   || (py == pBot + 4 || py == pTop - 4) && px >= pLeft + 4 && px <= pRight - 4;

                    if (outerFrame || innerFrame)
                        pc = Color.Lerp(pc, sepiaBorder, 0.72f);

                    pc.a = 1f;
                    tex.SetPixel(x, y, pc);
                }
            }

            tex.Apply();
            return tex;
        }

        static Texture2D MakeSolidTex(Color col)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            var cols = new[] { col, col, col, col };
            tex.SetPixels(cols);
            tex.Apply();
            return tex;
        }

        static Texture2D MakeBorderedTex(Color fill, Color border)
        {
            const int s = 12;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    bool edge = x == 0 || y == 0 || x == s - 1 || y == s - 1;
                    tex.SetPixel(x, y, edge ? border : fill);
                }
            }
            tex.Apply();
            return tex;
        }

        #endregion
    }
}
