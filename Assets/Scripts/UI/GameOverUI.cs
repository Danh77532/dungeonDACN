using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace DungeonDACN.UI
{
    /// <summary>
    /// Redesigned dark-fantasy Game Over overlay.
    /// Shows a smooth fade-in banner with a return button and automatically
    /// transitions back to the FirstRoom scene.
    /// </summary>
    public class GameOverUI : MonoBehaviour
    {
        public static GameOverUI Instance { get; private set; }
        public bool IsVisible { get; private set; }

        [Header("Cau hinh chuyen scene")]
        [SerializeField] string firstRoomScene = "FirstRoom";
        [SerializeField] float autoReturnDelay = 3.5f;

        float _shownTime;
        bool _returning;
        Texture2D _collapseTex;
        GUIStyle _titleStyle;
        GUIStyle _subStyle;
        GUIStyle _btnStyle;
        GUIStyle _countStyle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("GameOverUI");
            go.AddComponent<GameOverUI>();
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

        public void Show()
        {
            if (IsVisible) return;
            IsVisible = true;
            _returning = false;
            _shownTime = Time.unscaledTime;
        }

        public void Hide()
        {
            IsVisible = false;
            _returning = false;
        }

        public void ReturnToFirstRoom()
        {
            SaveSlotUI.ClearRunSaveOnDeath();
            if (_returning) return;
            _returning = true;
            IsVisible = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;

            if (Application.CanStreamedLevelBeLoaded(firstRoomScene))
            {
                SceneFader.LoadScene(firstRoomScene);
            }
            else
            {
                Debug.LogWarning($"[GameOverUI] Scene '{firstRoomScene}' chưa có trong Build Settings.");
                _returning = false;
            }
        }

        void Update()
        {
            if (!IsVisible || _returning) return;

            float elapsed = Time.unscaledTime - _shownTime;
            if (elapsed >= autoReturnDelay)
            {
                ReturnToFirstRoom();
                return;
            }

            var kb = Keyboard.current;
            if (kb != null && elapsed > 0.35f && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
                ReturnToFirstRoom();
        }

        void EnsureStyles()
        {
            if (_titleStyle != null) return;

            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 54,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            _titleStyle.normal.textColor = new Color(0.92f, 0.24f, 0.22f, 1f);

            _subStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 20,
                fontStyle = FontStyle.Italic,
                alignment = TextAnchor.MiddleCenter
            };
            _subStyle.normal.textColor = new Color(0.92f, 0.86f, 0.78f, 0.92f);

            _countStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                alignment = TextAnchor.MiddleCenter
            };
            _countStyle.normal.textColor = new Color(0.75f, 0.70f, 0.68f, 0.85f);

            _btnStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            _btnStyle.normal.textColor = new Color(0.98f, 0.92f, 0.82f, 1f);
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
            if (!IsVisible) return;
            EnsureStyles();

            float elapsed = Time.unscaledTime - _shownTime;
            float fade = Mathf.Clamp01(elapsed / 0.45f);
            float remaining = Mathf.Max(0f, autoReturnDelay - elapsed);

            GUI.depth = -400;

            // Dark crimson-black backdrop
            Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.05f, 0.01f, 0.02f, 0.82f * fade));

            // Center gothic banner
            float bannerW = Mathf.Min(Screen.width * 0.85f, 640f);
            float bannerH = 380f;
            float bx = (Screen.width - bannerW) * 0.5f;
            float by = (Screen.height - bannerH) * 0.5f;

            var oldColor = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, fade);

            Fill(new Rect(bx, by, bannerW, bannerH), new Color(0.08f, 0.04f, 0.06f, 0.94f));
            Fill(new Rect(bx, by, bannerW, 3f), new Color(0.78f, 0.20f, 0.18f, fade));
            Fill(new Rect(bx, by + bannerH - 3f, bannerW, 3f), new Color(0.78f, 0.20f, 0.18f, fade));

            GUI.Label(new Rect(bx, by + 20f, bannerW, 64f), "GAME OVER", _titleStyle);
            GUI.Label(new Rect(bx, by + 82f, bannerW, 34f), "Bạn đã thất bại trong kì thi", _subStyle);

            // Animated collapsing witch sprite
            DrawCollapseAnimation(bx + bannerW * 0.5f, by + 224f, elapsed, fade);

            // Return button
            float btnW = 240f;
            float btnH = 44f;
            Rect btnRect = new Rect(bx + (bannerW - btnW) * 0.5f, by + 276f, btnW, btnH);
            bool hover = btnRect.Contains(Event.current.mousePosition);
            Fill(btnRect, new Color(0.78f, 0.22f, 0.20f, fade));
            Fill(new Rect(btnRect.x + 2f, btnRect.y + 2f, btnRect.width - 4f, btnRect.height - 4f),
                hover ? new Color(0.45f, 0.12f, 0.12f, fade) : new Color(0.24f, 0.07f, 0.08f, fade));
            GUI.Label(btnRect, "TRỞ VỀ PHÒNG ĐẦU", _btnStyle);
            if (GUI.Button(btnRect, GUIContent.none, GUIStyle.none))
                ReturnToFirstRoom();

            GUI.Label(new Rect(bx, by + 332f, bannerW, 28f),
                $"Tự động quay về sau {Mathf.CeilToInt(remaining)}s  (Enter / Space)", _countStyle);

            GUI.color = oldColor;
        }

        void DrawCollapseAnimation(float centerX, float floorY, float elapsed, float fade)
        {
            if (_collapseTex == null)
            {
                _collapseTex = Resources.Load<Texture2D>("UI/game_over_witch_sheet");
                if (_collapseTex != null)
                    _collapseTex.filterMode = FilterMode.Point;
            }
            if (_collapseTex == null) return;

            // Ground shadow line
            Fill(new Rect(centerX - 66f, floorY - 3f, 132f, 4f), new Color(0.02f, 0.01f, 0.02f, 0.65f * fade));

            // Sheet: 432x192, cell 48x48, 9 columns x 4 rows.
            // Row index 1 from top (hang 2) = UV y = 0.50f (since UV origin is bottom-left).
            const int cols = 9;
            const int rows = 4;
            const float fps = 8f;
            int frame = Mathf.Clamp(Mathf.FloorToInt(elapsed * fps), 0, cols - 1);

            float uvW = 1f / cols;
            float uvH = 1f / rows;
            float uvX = frame * uvW;
            float uvY = 2f * uvH; // 2nd row from top in Unity bottom-up UV space (row 3=top, row 2=2nd)

            const float size = 112f;
            Rect spriteRect = new Rect(centerX - size * 0.5f, floorY - size + 6f, size, size);
            Rect texCoords = new Rect(uvX, uvY, uvW, uvH);

            var oldTint = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, fade);
            GUI.DrawTextureWithTexCoords(spriteRect, _collapseTex, texCoords, true);
            GUI.color = oldTint;
        }
    }
}
