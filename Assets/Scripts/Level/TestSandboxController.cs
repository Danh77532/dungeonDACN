using System.Collections.Generic;
using DungeonDACN.Inventory;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DungeonDACN.Level
{
    /// <summary>
    /// Simple sandbox room for testing:
    /// 1. Cheat Pillar: +9999 Gold, +9999 Skill Points, Full HP/Mana/Potions
    /// 2. Shop Station: Opens RestRoomShopUI (6x2 buy/sell + refresh + buy SP)
    /// 3. Craft Station: Opens ItemCraftBookUI (pentagram crafting)
    /// 4. Enemy Spawner Pillar: Opens picker to spawn any of the 15 enemies / 7 bosses
    /// </summary>
    public class TestSandboxController : MonoBehaviour
    {
        [Header("Diem moc")]
        [SerializeField] Transform spawnPoint;
        [SerializeField] Transform cheatPillar;
        [SerializeField] Transform shopStation;
        [SerializeField] Transform craftStation;
        [SerializeField] Transform spawnerPillar;
        [SerializeField] Transform enemySpawnPoint;

        [Header("Cau hinh")]
        [SerializeField] float interactRadius = 1.9f;
        [SerializeField] GameObject[] enemyPrefabs;

        Transform _player;
        Health _playerHealth;
        PlayerInventory _playerWallet;
        bool _spawnerOpen;
        Vector2 _spawnerScroll;
        string _toast;
        float _toastUntil;
        readonly List<GameObject> _spawnedEnemies = new();

        GUIStyle _promptStyle, _toastStyle, _titleStyle, _btnStyle;

        void Awake()
        {
            EnsurePlayer();
        }

        void Start()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            if (_player == null) EnsurePlayer();
            if (DungeonDACN.UI.PixelHealthBarUI.Instance == null)
                new GameObject("PixelHealthBarUI").AddComponent<DungeonDACN.UI.PixelHealthBarUI>();
        }

        void EnsurePlayer()
        {
            var player = GameObject.Find("Player");
            Vector3 pos = spawnPoint != null ? spawnPoint.position : new Vector3(-8.5f, -2.0f, 0f);

            if (player == null)
            {
                var prefab = Resources.Load<GameObject>("Prefabs/Player");
                if (prefab != null)
                {
                    player = Instantiate(prefab, pos, Quaternion.identity);
                    player.name = "Player";
                }
                else
                {
                    player = CreateFallbackPlayer(pos);
                }
            }

            if (player != null)
            {
                _player = player.transform;
                _playerHealth = player.GetComponent<Health>();
                _playerWallet = player.GetComponent<PlayerInventory>() ?? player.AddComponent<PlayerInventory>();
                if (player.TryGetComponent(out PlayerInputReader input)) input.enabled = true;
                if (player.TryGetComponent(out PlayerMovement pm)) pm.enabled = true;
                if (player.TryGetComponent(out PlayerDash pd)) pd.enabled = true;
                if (player.TryGetComponent(out MeleeAttack ma)) ma.enabled = true;
                if (player.GetComponent<PlayerSpriteAnimator>() == null)
                    player.AddComponent<PlayerSpriteAnimator>();
            }
        }

        static GameObject CreateFallbackPlayer(Vector3 spawnPos)
        {
            var go = new GameObject("Player");
            go.tag = "Player";
            go.transform.position = spawnPos;
            int pLayer = LayerMask.NameToLayer("Player");
            if (pLayer >= 0) go.layer = pLayer;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 10;

            var col = go.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(0.75f, 1.55f);
            col.offset = Vector2.zero;

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3.5f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            go.AddComponent<Health>();
            go.AddComponent<PlayerInventory>();
            go.AddComponent<PlayerInputReader>();
            go.AddComponent<PlayerMovement>();
            go.AddComponent<PlayerDash>();
            go.AddComponent<MeleeAttack>();

            var sheet = Resources.Load<Texture2D>("Player/witch_run");
            if (sheet != null)
            {
                sheet.filterMode = FilterMode.Point;
                sr.sprite = Sprite.Create(sheet, new Rect(96, sheet.height - 48, 48, 48), new Vector2(0.5f, 0.5f), 22f);
            }
            return go;
        }

        enum Station { None, Cheat, Shop, Craft, Spawner }

        Station GetNearestStation(out Transform target)
        {
            target = null;
            if (_player == null) return Station.None;

            Station best = Station.None;
            Transform bestT = null;
            float bestD = interactRadius;

            void Check(Transform t, Station s)
            {
                if (t == null) return;
                float d = Vector2.Distance(_player.position, t.position);
                if (d <= bestD) { bestD = d; best = s; bestT = t; }
            }

            Check(cheatPillar, Station.Cheat);
            Check(shopStation, Station.Shop);
            Check(craftStation, Station.Craft);
            Check(spawnerPillar, Station.Spawner);
            target = bestT;
            return best;
        }

        void Update()
        {
            if (_spawnerOpen)
            {
                var kb = Keyboard.current;
                if (kb != null && kb.escapeKey.wasPressedThisFrame)
                    _spawnerOpen = false;
                return;
            }

            if (_player == null) { EnsurePlayer(); return; }
            if (GridInventoryUI.BlocksInput) return;
            if (RestRoomShopUI.Instance?.IsOpen == true) return;
            if (ItemCraftBookUI.Instance?.IsOpen == true) return;
            if (DungeonDACN.UI.SettingsMenuUI.Instance?.IsOpen == true) return;
            if (DungeonDACN.UI.PauseMenuUI.BlocksGameplay) return;

            if (!GameSettings.WasPressedThisFrame(GameSettings.Interact)) return;

            switch (GetNearestStation(out _))
            {
                case Station.Cheat:
                    _playerWallet?.AddCoins(9999);
                    PlayerSkillSystem.Instance?.AddSkillPoints(9999);
                    PlayerSkillSystem.Instance?.RefillManaPotions();
                    if (_playerHealth != null) _playerHealth.Heal(_playerHealth.Max);
                    AudioManager.Instance?.PlaySfx("01_ui_confirm");
                    ShowToast("+9999 Vàng  •  +9999 SP  •  Đầy Máu/Mana!");
                    break;
                case Station.Shop:
                    RestRoomShopUI.Instance?.Open(_playerWallet);
                    break;
                case Station.Craft:
                    ItemCraftBookUI.Instance?.Open();
                    break;
                case Station.Spawner:
                    _spawnerOpen = true;
                    break;
            }
        }

        void SpawnEnemy(GameObject prefab)
        {
            if (prefab == null) return;
            Vector3 pos = enemySpawnPoint != null
                ? enemySpawnPoint.position + new Vector3(Random.Range(-1.2f, 1.2f), 0f, 0f)
                : new Vector3(8.5f, -2.0f, 0f);
            var go = Instantiate(prefab, pos, Quaternion.identity);
            go.SetActive(true);
            _spawnedEnemies.Add(go);
            ShowToast($"Đã spawn: {prefab.name}");
        }

        void ClearEnemies()
        {
            for (int i = _spawnedEnemies.Count - 1; i >= 0; i--)
                if (_spawnedEnemies[i] != null) Destroy(_spawnedEnemies[i]);
            _spawnedEnemies.Clear();
            ShowToast("Đã xoá toàn bộ quái test.");
        }

        void ShowToast(string msg)
        {
            _toast = msg;
            _toastUntil = Time.unscaledTime + 2.8f;
        }

        static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        void EnsureStyles()
        {
            if (_promptStyle != null) return;
            _promptStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 15 };
            _toastStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 17 };
            _titleStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold, fontSize = 22 };
            _titleStyle.normal.textColor = new Color(1f, 0.84f, 0.34f);
            _btnStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = 14 };
            _btnStyle.normal.textColor = Color.white;
        }

        void OnGUI()
        {
            EnsureStyles();

            if (_spawnerOpen)
            {
                DrawSpawnerModal();
                return;
            }

            if (GridInventoryUI.BlocksInput || RestRoomShopUI.Instance?.IsOpen == true || ItemCraftBookUI.Instance?.IsOpen == true)
                return;

            var cam = Camera.main;
            if (cam != null)
            {
                var st = GetNearestStation(out Transform t);
                if (st != Station.None && t != null)
                {
                    string key = GameSettings.GetKeyDisplayName(GameSettings.GetKey(GameSettings.Interact));
                    string text = st switch
                    {
                        Station.Cheat => $"[{key}] Nhận +9999 Vàng & +9999 SP",
                        Station.Shop => $"[{key}] Mở Shop (6×2)",
                        Station.Craft => $"[{key}] Mở Bàn Ghép",
                        Station.Spawner => $"[{key}] Mở Bảng Spawn Quái",
                        _ => ""
                    };
                    Vector3 scr = cam.WorldToScreenPoint(t.position + Vector3.up * 2.1f);
                    if (scr.z >= 0f)
                    {
                        var content = new GUIContent(text);
                        Vector2 sz = _promptStyle.CalcSize(content);
                        float w = Mathf.Max(160f, sz.x + 24f);
                        Rect r = new Rect(scr.x - w * 0.5f, Screen.height - scr.y - 30f, w, 30f);
                        Fill(r, new Color(0.07f, 0.05f, 0.11f, 0.92f));
                        var old = GUI.color;
                        GUI.color = new Color(1f, 0.86f, 0.40f);
                        GUI.Label(r, content, _promptStyle);
                        GUI.color = old;
                    }
                }
            }

            if (Time.unscaledTime < _toastUntil && !string.IsNullOrEmpty(_toast))
            {
                Rect tr = new Rect(Screen.width * 0.5f - 230f, Screen.height * 0.14f, 460f, 38f);
                Fill(tr, new Color(0.07f, 0.05f, 0.11f, 0.92f));
                var old = GUI.color;
                GUI.color = new Color(1f, 0.90f, 0.56f);
                GUI.Label(tr, _toast, _toastStyle);
                GUI.color = old;
            }
        }

        void DrawSpawnerModal()
        {
            GUI.depth = -370;
            Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0.02f, 0.02f, 0.05f, 0.82f));

            const float W = 680f, H = 500f;
            float x = (Screen.width - W) * 0.5f, y = (Screen.height - H) * 0.5f;
            Fill(new Rect(x, y, W, H), new Color(0.68f, 0.50f, 0.28f));
            Fill(new Rect(x + 3, y + 3, W - 6, H - 6), new Color(0.11f, 0.08f, 0.14f));

            GUI.Label(new Rect(x + 20, y + 12, 340, 36), "SPAWN QUÁI / BOSS TEST", _titleStyle);

            Rect clearBtn = new Rect(x + W - 210, y + 14, 110, 32);
            Fill(clearBtn, new Color(0.68f, 0.22f, 0.22f));
            GUI.Label(clearBtn, "Xoá quái", _btnStyle);
            if (GUI.Button(clearBtn, GUIContent.none, GUIStyle.none)) ClearEnemies();

            Rect closeBtn = new Rect(x + W - 92, y + 14, 72, 32);
            Fill(closeBtn, new Color(0.32f, 0.20f, 0.26f));
            GUI.Label(closeBtn, "Đóng", _btnStyle);
            if (GUI.Button(closeBtn, GUIContent.none, GUIStyle.none)) _spawnerOpen = false;

            Rect view = new Rect(x + 18, y + 60, W - 36, H - 78);
            int count = enemyPrefabs != null ? enemyPrefabs.Length : 0;
            const int cols = 3;
            float cw = (view.width - 36) / cols;
            float ch = 44f;
            int rows = Mathf.CeilToInt((float)count / cols);

            _spawnerScroll = GUI.BeginScrollView(view, _spawnerScroll, new Rect(0, 0, view.width - 20, Mathf.Max(view.height, rows * (ch + 8))));
            for (int i = 0; i < count; i++)
            {
                var p = enemyPrefabs[i];
                if (p == null) continue;
                int c = i % cols, r = i / cols;
                Rect br = new Rect(c * (cw + 8), r * (ch + 8), cw, ch);
                bool isBoss = p.name.StartsWith("Boss");
                bool over = br.Contains(Event.current.mousePosition);
                Fill(br, isBoss ? new Color(0.88f, 0.34f, 0.24f) : new Color(0.45f, 0.65f, 0.90f));
                Fill(new Rect(br.x + 2, br.y + 2, br.width - 4, br.height - 4),
                    over ? new Color(0.28f, 0.22f, 0.34f) : new Color(0.16f, 0.12f, 0.21f));
                GUI.Label(br, p.name, _btnStyle);
                if (GUI.Button(br, GUIContent.none, GUIStyle.none))
                    SpawnEnemy(p);
            }
            GUI.EndScrollView();
        }
    }
}
