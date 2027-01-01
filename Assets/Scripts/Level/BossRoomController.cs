using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DungeonDACN.Level
{
    /// <summary>
    /// Controls the dedicated BossRoom scene:
    /// - Spawns Player from Resources/Prefabs/Player
    /// - Picks and spawns 1 random Boss from bossPrefabs (avoiding immediate repeat when possible)
    /// - Unlocks the golden exit portal to RestRoom once the Boss is defeated
    /// </summary>
    public class BossRoomController : MonoBehaviour
    {
        [Header("Spawn points")]
        [SerializeField] Transform playerSpawn;
        [SerializeField] Transform bossSpawn;
        [SerializeField] GameObject exitPortalObject;
        [SerializeField] string returnScene = "RestRoom";

        [Header("Random Boss pool (assign all 7 boss prefabs via BossRoomBuilder)")]
        [SerializeField] List<GameObject> bossPrefabs = new();

        static int _lastBossIndex = -1;

        Transform _player;
        GameObject _bossInstance;
        Health _bossHealth;
        bool _bossDefeated;
        GUIStyle _promptStyle;

        void Awake()
        {
            EnsurePlayerAtSpawn();
        }

        void Start()
        {
            if (exitPortalObject != null)
                exitPortalObject.SetActive(false);

            SpawnRandomBoss();
        }

        void EnsurePlayerAtSpawn()
        {
            Vector3 pos = playerSpawn != null ? playerSpawn.position : new Vector3(-7.0f, -2.5f, 0f);
            var player = GameObject.Find("Player");
            if (player == null)
            {
                var prefab = Resources.Load<GameObject>("Prefabs/Player");
                if (prefab != null)
                {
                    player = Instantiate(prefab, pos, Quaternion.identity);
                    player.name = "Player";
                }
            }
            if (player != null)
            {
                player.transform.position = pos;
                if (player.TryGetComponent(out Rigidbody2D rb))
                    rb.linearVelocity = Vector2.zero;
                _player = player.transform;
            }
        }

        void SpawnRandomBoss()
        {
            var pool = new List<GameObject>();
            foreach (var p in bossPrefabs)
                if (p != null) pool.Add(p);

            if (pool.Count == 0)
            {
                Debug.LogWarning("[BossRoomController] Danh sách bossPrefabs trống!");
                UnlockExitPortal();
                return;
            }

            int idx = Random.Range(0, pool.Count);
            if (pool.Count > 1 && idx == _lastBossIndex)
                idx = (idx + Random.Range(1, pool.Count)) % pool.Count;
            _lastBossIndex = idx;

            Vector3 spawnPos = bossSpawn != null ? bossSpawn.position : new Vector3(4.5f, -2.0f, 0f);
            _bossInstance = Instantiate(pool[idx], spawnPos, Quaternion.identity);
            _bossInstance.name = pool[idx].name;
            _bossHealth = _bossInstance.GetComponent<Health>();

            if (_bossHealth != null)
                _bossHealth.Died += OnBossDefeated;
            else
                UnlockExitPortal();

            DungeonDACN.UI.GameplayNotice.Show($"BOSS XUẤT HIỆN: {_bossInstance.name.Replace("_", " ")}");
        }

        void OnBossDefeated()
        {
            if (_bossDefeated) return;
            _bossDefeated = true;
            UnlockExitPortal();
            DungeonDACN.UI.GameplayNotice.Show("Đã hạ gục Boss! Cổng rời phòng đã mở.");
        }

        void UnlockExitPortal()
        {
            if (exitPortalObject != null)
                exitPortalObject.SetActive(true);
        }

        void Update()
        {
            if (!_bossDefeated || _player == null || exitPortalObject == null) return;
            if (DungeonDACN.Inventory.GridInventoryUI.BlocksInput) return;
            if (DungeonDACN.UI.PauseMenuUI.BlocksGameplay) return;

            float dist = Vector2.Distance(_player.position, exitPortalObject.transform.position);
            if (dist <= 2.6f && GameSettings.WasPressedThisFrame(GameSettings.Interact))
            {
                AudioManager.Instance?.PlaySfx("01_ui_confirm");
                string target = Application.CanStreamedLevelBeLoaded(returnScene) ? returnScene : "FirstRoom";
                SceneFader.LoadScene(target);
            }
        }

        void OnGUI()
        {
            if (!_bossDefeated || _player == null || exitPortalObject == null) return;
            if (DungeonDACN.Inventory.GridInventoryUI.BlocksInput) return;
            if (DungeonDACN.UI.PauseMenuUI.BlocksGameplay) return;
            if (DungeonDACN.UI.SaveSlotUI.Instance?.IsOpen == true) return;
            if (DungeonDACN.Core.AcademyRelicSystem.Instance?.IsDraftOpen == true) return;

            float dist = Vector2.Distance(_player.position, exitPortalObject.transform.position);
            if (dist > 2.6f) return;

            if (_promptStyle == null)
            {
                _promptStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 18,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _promptStyle.normal.textColor = new Color(1f, 0.90f, 0.56f, 1f);
            }

            Vector3 sp = Camera.main != null ? Camera.main.WorldToScreenPoint(exitPortalObject.transform.position + Vector3.up * 2.2f) : Vector3.zero;
            if (sp.z < 0f) return;
            Rect r = new Rect(sp.x - 130f, Screen.height - sp.y - 20f, 260f, 34f);
            var old = GUI.color;
            GUI.color = new Color(0.06f, 0.04f, 0.10f, 0.85f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
            GUI.Label(r, "[E] Về Phòng Nghỉ", _promptStyle);
        }

        public void SetReferences(Transform pSpawn, Transform bSpawn, GameObject exitPortal, List<GameObject> bosses)
        {
            playerSpawn = pSpawn;
            bossSpawn = bSpawn;
            exitPortalObject = exitPortal;
            bossPrefabs = bosses;
        }
    }
}
