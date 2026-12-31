using UnityEngine;
using UnityEngine.SceneManagement;

namespace DungeonDACN.Level
{
    /// <summary>
    /// Modular Rest Room logic decoupled from artwork so a demo RestRoom scene
    /// can be swapped with the final illustrated Rest Room later without rewriting features.
    /// Keep the Logic anchors (Spawn, Heal, Shop, Stash, Exit) and swap only the Art group.
    /// </summary>
    public class RestRoomController : MonoBehaviour
    {
        [Header("Diem moc co the thay the khi ghep map chinh")]
        [SerializeField] Transform spawnPoint;
        [SerializeField] Transform healStationPoint;
        [SerializeField] Transform shopStationPoint;
        [SerializeField] Transform stashStationPoint;
        [SerializeField] Transform exitPortalPoint;

        [Header("Cau hinh tuong tac")]
        [SerializeField] float interactRadius = 1.9f;
        [SerializeField] string nextSceneFallback = "FirstRoom";

        [Header("Cau hinh hoi phuc")]
        [SerializeField] int refillPotionsTo = 3;

        Transform _player;
        Rigidbody2D _playerRb;
        SpriteRenderer _playerSr;
        Health _playerHealth;
        PlayerInventory _playerInventory;
        bool _usingFallbackMovement;
        string _toast;
        float _toastUntil;
        GUIStyle _promptStyle;
        GUIStyle _toastStyle;

        void Start()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            EnsurePlayerAtSpawn();
        }

        void EnsurePlayerAtSpawn()
        {
            var player = GameObject.Find("Player");
            Vector3 pos = spawnPoint != null ? spawnPoint.position : new Vector3(-6f, -2.5f, 0f);

            if (player == null)
            {
                var prefab = Resources.Load<GameObject>("Prefabs/Player");
                if (prefab != null)
                {
                    player = Instantiate(prefab, pos, Quaternion.identity);
                    player.name = "Player";
                    _usingFallbackMovement = false;
                }
                else
                {
                    player = CreateFallbackPlayer(pos);
                    _usingFallbackMovement = true;
                }
            }

            if (player != null)
            {
                player.transform.position = pos;
                _playerRb = player.GetComponent<Rigidbody2D>();
                _playerSr = player.GetComponent<SpriteRenderer>() ?? player.GetComponentInChildren<SpriteRenderer>();
                if (_playerRb != null)
                    _playerRb.linearVelocity = Vector2.zero;
                if (player.TryGetComponent(out PlayerInputReader input))
                    input.enabled = true;

                _player = player.transform;
                _playerHealth = player.GetComponent<Health>();
                _playerInventory = player.GetComponent<PlayerInventory>();
                if (player.GetComponent<PlayerSpriteAnimator>() == null)
                    player.AddComponent<PlayerSpriteAnimator>();
            }

            if (DungeonDACN.Inventory.GridInventoryManager.Instance != null)
                DungeonDACN.Inventory.GridInventoryManager.Instance.RecalculateStats();
        }

        GameObject CreateFallbackPlayer(Vector3 spawnPos)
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
            var inv = go.AddComponent<PlayerInventory>();
            inv.AddCoins(100); // Starting test gold for the 6x2 shop

            // Use the witch idle sprite immediately while PlayerSpriteAnimator attaches
            var sheet = Resources.Load<Texture2D>("Player/witch_run");
            if (sheet != null)
            {
                sheet.filterMode = FilterMode.Point;
                sr.sprite = Sprite.Create(sheet, new Rect(96, sheet.height - 48, 48, 48), new Vector2(0.5f, 0.5f), 22f);
            }
            return go;
        }

        void Update()
        {
            if (_player == null)
            {
                EnsurePlayerAtSpawn();
                return;
            }

            if (DungeonDACN.Inventory.GridInventoryUI.BlocksInput) return;
            if (RestRoomShopUI.Instance?.IsOpen == true) return;
            if (ItemCraftBookUI.Instance?.IsOpen == true) return;
            if (DungeonDACN.UI.SettingsMenuUI.Instance?.IsOpen == true) return;
            if (GameManager.Instance != null && GameManager.Instance.IsPausedOrEnded) return;

            if (_usingFallbackMovement)
                HandleFallbackMovement();

            if (!GameSettings.WasPressedThisFrame(GameSettings.Interact)) return;

            var station = GetNearestStation(out _);
            switch (station)
            {
                case StationType.Heal:
                    UseHealStation();
                    break;
                case StationType.Shop:
                    UseShopStation();
                    break;
                case StationType.Stash:
                    UseStashStation();
                    break;
                case StationType.Exit:
                    UseExitPortal();
                    break;
            }
        }

        void HandleFallbackMovement()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null || _playerRb == null) return;

            float move = 0f;
            var leftKey = GameSettings.GetKey(GameSettings.MoveLeft);
            var rightKey = GameSettings.GetKey(GameSettings.MoveRight);
            if (kb[leftKey].isPressed || kb.leftArrowKey.isPressed) move -= 1f;
            if (kb[rightKey].isPressed || kb.rightArrowKey.isPressed) move += 1f;

            var vel = _playerRb.linearVelocity;
            vel.x = move * 6.5f;

            if (Mathf.Abs(move) > 0.01f && _playerSr != null)
                _playerSr.flipX = move < 0f;

            // Jump when grounded
            var jumpKey = GameSettings.GetKey(GameSettings.Jump);
            if ((kb[jumpKey].wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) && Mathf.Abs(vel.y) < 0.08f)
                vel.y = 11.5f;

            _playerRb.linearVelocity = vel;
        }

        enum StationType { None, Heal, Shop, Stash, Exit }

        StationType GetNearestStation(out Transform target)
        {
            target = null;
            if (_player == null) return StationType.None;

            StationType best = StationType.None;
            Transform bestTarget = null;
            float bestDist = interactRadius;

            void Check(Transform t, StationType type)
            {
                if (t == null) return;
                float d = Vector2.Distance(_player.position, t.position);
                if (d <= bestDist)
                {
                    bestDist = d;
                    best = type;
                    bestTarget = t;
                }
            }

            Check(healStationPoint, StationType.Heal);
            Check(shopStationPoint, StationType.Shop);
            Check(stashStationPoint, StationType.Stash);
            Check(exitPortalPoint, StationType.Exit);
            target = bestTarget;
            return best;
        }

        void UseHealStation()
        {
            if (ItemCraftBookUI.Instance != null)
                ItemCraftBookUI.Instance.Open();
            else
                ShowToast("Không tìm thấy bàn ghép vật phẩm.");
        }

        void UseShopStation()
        {
            if (RestRoomShopUI.Instance != null)
                RestRoomShopUI.Instance.Open(_playerInventory);
            else
                ShowToast(RestHall.UpgradeStaff(_playerInventory));
        }

        void UseStashStation()
        {
            if (DungeonDACN.Inventory.GridInventoryUI.Instance != null)
                DungeonDACN.Inventory.GridInventoryUI.Instance.SetOpen(true);
            else
                ShowToast("Không tìm thấy giao diện túi đồ.");
        }

        void UseExitPortal()
        {
            if (!string.IsNullOrEmpty(nextSceneFallback) && Application.CanStreamedLevelBeLoaded(nextSceneFallback))
                SceneManager.LoadScene(nextSceneFallback);
            else
                ShowToast($"Chưa có scene '{nextSceneFallback}' trong Build Settings.");
        }

        void ShowToast(string msg)
        {
            _toast = msg;
            _toastUntil = Time.unscaledTime + 2.5f;
        }

        void OnGUI()
        {
            if (DungeonDACN.Inventory.GridInventoryUI.BlocksInput) return;
            if (RestRoomShopUI.Instance?.IsOpen == true) return;
            if (ItemCraftBookUI.Instance?.IsOpen == true) return;
            if (DungeonDACN.UI.SettingsMenuUI.Instance?.IsOpen == true) return;
            if (GameManager.Instance != null && GameManager.Instance.IsPausedOrEnded) return;

            var cam = Camera.main;
            if (cam != null)
            {
                var station = GetNearestStation(out Transform target);
                if (station != StationType.None && target != null)
                {
                    string keyName = GameSettings.GetKeyDisplayName(GameSettings.GetKey(GameSettings.Interact));
                    string label = station switch
                    {
                        StationType.Heal => $"[{keyName}] Ghép vật phẩm",
                        StationType.Shop => $"[{keyName}] Mở cửa hàng (Shop)",
                        StationType.Stash => $"[{keyName}] Mở túi đồ / Sắp xếp",
                        StationType.Exit => $"[{keyName}] Tiếp tục hành trình",
                        _ => string.Empty
                    };

                    Vector3 screen = cam.WorldToScreenPoint(target.position + Vector3.up * 1.9f);
                    if (screen.z >= 0f)
                    {
                        _promptStyle ??= new GUIStyle(GUI.skin.label)
                        {
                            alignment = TextAnchor.MiddleCenter,
                            fontStyle = FontStyle.Bold,
                            fontSize = 15
                        };
                        var content = new GUIContent(label);
                        Vector2 sz = _promptStyle.CalcSize(content);
                        float w = Mathf.Max(140f, sz.x + 22f);
                        float h = 30f;
                        Rect r = new Rect(screen.x - w * 0.5f, Screen.height - screen.y - h, w, h);

                        var old = GUI.color;
                        GUI.color = new Color(0.08f, 0.06f, 0.12f, 0.90f);
                        GUI.DrawTexture(r, Texture2D.whiteTexture);
                        GUI.color = new Color(0.96f, 0.84f, 0.44f, 1f);
                        GUI.Label(r, content, _promptStyle);
                        GUI.color = old;
                    }
                }
            }

            if (Time.unscaledTime < _toastUntil && !string.IsNullOrEmpty(_toast))
            {
                _toastStyle ??= new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold,
                    fontSize = 17
                };
                Rect tr = new Rect(Screen.width * 0.5f - 210f, Screen.height * 0.16f, 420f, 38f);
                var old = GUI.color;
                GUI.color = new Color(0.08f, 0.06f, 0.12f, 0.90f);
                GUI.DrawTexture(tr, Texture2D.whiteTexture);
                GUI.color = new Color(0.98f, 0.90f, 0.65f, 1f);
                GUI.Label(tr, _toast, _toastStyle);
                GUI.color = old;
            }
        }
    }
}
