using UnityEngine;

namespace DungeonDACN.UI
{
    /// <summary>
    /// Fixed gothic Boss health bar anchored at the bottom-center of the screen.
    /// Automatically detects any active CreatureEnemy marked as Boss and highlights Phase 2 below 50% HP.
    /// </summary>
    public class BossHealthBarUI : MonoBehaviour
    {
        public static BossHealthBarUI Instance { get; private set; }

        CreatureEnemy _activeBoss;
        Health _bossHealth;
        float _ghostRatio = 1f;
        float _nextScan;
        GUIStyle _nameStyle, _hpStyle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("BossHealthBarUI");
            go.AddComponent<BossHealthBarUI>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (_activeBoss == null || _bossHealth == null || _bossHealth.Current <= 0)
            {
                _activeBoss = null;
                _bossHealth = null;
                if (Time.unscaledTime >= _nextScan)
                {
                    _nextScan = Time.unscaledTime + 0.4f;
                    FindBoss();
                }
                return;
            }

            float ratio = Mathf.Clamp01((float)_bossHealth.Current / Mathf.Max(1, _bossHealth.Max));
            if (_ghostRatio > ratio)
                _ghostRatio = Mathf.MoveTowards(_ghostRatio, ratio, Time.unscaledDeltaTime * 0.45f);
            else
                _ghostRatio = ratio;
        }

        void FindBoss()
        {
            var list = FindObjectsByType<CreatureEnemy>();
            for (int i = 0; i < list.Length; i++)
            {
                var c = list[i];
                if (c != null && c.Boss)
                {
                    var hp = c.GetComponent<Health>();
                    if (hp != null && hp.Current > 0)
                    {
                        _activeBoss = c;
                        _bossHealth = hp;
                        _ghostRatio = Mathf.Clamp01((float)hp.Current / Mathf.Max(1, hp.Max));
                        return;
                    }
                }
            }
        }

        void EnsureStyles()
        {
            if (_nameStyle != null) return;
            _nameStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _nameStyle.normal.textColor = new Color(0.98f, 0.88f, 0.62f, 1f);

            _hpStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _hpStyle.normal.textColor = Color.white;
        }

        static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        void OnGUI()
        {
            if (_activeBoss == null || _bossHealth == null || _bossHealth.Current <= 0) return;
            if (MainMenuUI.Instance?.IsOpen == true || PauseMenuUI.BlocksGameplay) return;
            if (DungeonDACN.Inventory.GridInventoryUI.BlocksInput) return;
            if (DungeonDACN.Level.RestRoomShopUI.Instance?.IsOpen == true || DungeonDACN.Level.ItemCraftBookUI.Instance?.IsOpen == true) return;
            if (SaveSlotUI.Instance?.IsOpen == true || DungeonDACN.Core.AcademyRelicSystem.Instance?.IsDraftOpen == true) return;

            EnsureStyles();
            GUI.depth = -20;

            var oldMatrix = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            float viewW = Screen.width / Mathf.Max(0.01f, scale);
            float viewH = Screen.height / Mathf.Max(0.01f, scale);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));

            float w = 420f;
            float h = 16f;
            float x = (viewW - w) * 0.5f;
            float y = viewH - 34f;

            bool phase2 = _activeBoss.Enraged;
            string bossName = string.IsNullOrEmpty(_activeBoss.name) ? "BOSS" : _activeBoss.name.Replace("(Clone)", "").Replace("_", " ").Trim();
            if (phase2) bossName += "  [PHASE 2]";

            GUI.Label(new Rect(x, y - 24f, w, 20f), bossName, _nameStyle);

            // Ornate brass frame + dark track
            Fill(new Rect(x - 2, y - 2, w + 4, h + 4), phase2 ? new Color(0.98f, 0.42f, 0.28f, 1f) : new Color(0.76f, 0.58f, 0.28f, 1f));
            Fill(new Rect(x, y, w, h), new Color(0.08f, 0.05f, 0.09f, 0.94f));

            // Trailing ghost bar
            Fill(new Rect(x + 2, y + 2, (w - 4) * _ghostRatio, h - 4), new Color(1f, 0.86f, 0.48f, 0.72f));

            // Active fill
            float ratio = Mathf.Clamp01((float)_bossHealth.Current / Mathf.Max(1, _bossHealth.Max));
            Color fillCol = phase2 ? new Color(0.95f, 0.16f, 0.24f, 1f) : new Color(0.78f, 0.18f, 0.26f, 1f);
            Fill(new Rect(x + 2, y + 2, (w - 4) * ratio, h - 4), fillCol);

            // Phase 2 halfway tick mark
            Fill(new Rect(x + w * 0.5f - 1f, y - 2, 2f, h + 4), new Color(1f, 0.92f, 0.65f, 0.8f));

            GUI.Label(new Rect(x, y - 1f, w, h + 2f), $"{_bossHealth.Current} / {_bossHealth.Max}", _hpStyle);

            GUI.matrix = oldMatrix;
        }
    }
}
