using DungeonDACN.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace DungeonDACN.UI
{
    /// <summary>
    /// Dark-fantasy Gothic Pause Menu shown when pressing ESC during gameplay:
    /// dark wood-planked panel with wrought-iron border, glowing purple corner runes,
    /// top crest medallion, and textured RESUME / RESET / MAIN MENU buttons.
    /// </summary>
    public class PauseMenuUI : MonoBehaviour
    {
        public static PauseMenuUI Instance { get; private set; }
        public static bool StoryPaused { get; private set; }
        public static bool BlocksGameplay => StoryPaused ||
            GameManager.Instance?.IsPausedOrEnded == true || RealmSession.Instance?.IsPausedOrEnded == true ||
            SettingsMenuUI.Instance?.IsOpen == true || MainMenuUI.Instance?.IsOpen == true;

        [Header("Khung & Nut bam")]
        [SerializeField] Vector2 cardSize = new Vector2(360f, 510f);
        [SerializeField] Vector2 buttonSize = new Vector2(284f, 62f);
        [SerializeField] Color backdropColor = new Color(0.03f, 0.02f, 0.05f, 0.72f);

        [Header("Tieu de")]
        [SerializeField] string titleText = "PAUSED";
        [SerializeField] int titleFontSize = 46;
        [SerializeField] Color titleColor = new Color(0.84f, 0.78f, 0.66f);

        [Header("Chu & Mau nhan nut")]
        [SerializeField] string resumeLabel = "RESUME";
        [SerializeField] string resetLabel = "RESET";
        [SerializeField] string settingsLabel = "SETTINGS";
        [SerializeField] string mainMenuLabel = "MAIN MENU";
        [SerializeField] int buttonFontSize = 24;
        [SerializeField] Color resumeTextColor = new Color(0.86f, 0.85f, 0.78f);
        [SerializeField] Color resetTextColor = new Color(0.88f, 0.90f, 0.92f);
        [SerializeField] Color mainMenuTextColor = new Color(0.86f, 0.81f, 0.72f);

        GameObject _rootPanel;
        RectTransform _cardRt;
        Image _backdropImg;
        TMP_Text _titleTxt;
        TMP_FontAsset _gothicFont;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("PauseMenuUI");
            go.AddComponent<PauseMenuUI>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            StoryPaused = false;
            SceneManager.sceneLoaded += OnSceneLoaded;
            DontDestroyOnLoad(gameObject);

            LoadGothicFont();
            BuildUI();
            SetVisible(false);
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (Instance == this)
                Instance = null;
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            StoryPaused = false;
            SetVisible(false);
        }

        void Update()
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame != true ||
                MainMenuUI.Instance?.IsOpen == true || SettingsMenuUI.Instance?.BlocksEscape == true ||
                DungeonDACN.Inventory.GridInventoryUI.BlocksInput) return;
            if (RealmSession.Instance) RealmSession.Instance.TogglePause();
            else if (GameManager.Instance) GameManager.Instance.TogglePause();
            else if (SceneManager.GetActiveScene().name == MainMenuManager.Story)
            {
                StoryPaused = !StoryPaused;
                GameplayClock.Refresh();
                SetVisible(StoryPaused);
            }
        }

        public void SetVisible(bool visible)
        {
            if (_rootPanel != null)
                _rootPanel.SetActive(visible);
        }

        void LoadGothicFont()
        {
            var ttf = Resources.Load<Font>("UI/MenuSerif");
            if (ttf != null)
            {
                _gothicFont = TMP_FontAsset.CreateFontAsset(
                    ttf,
                    72,
                    8,
                    UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,
                    1024,
                    1024);
            }
        }

        void OnValidate()
        {
            if (_cardRt != null) _cardRt.sizeDelta = cardSize;
            if (_backdropImg != null) _backdropImg.color = backdropColor;
            if (_titleTxt != null)
            {
                _titleTxt.text = titleText;
                _titleTxt.fontSize = titleFontSize;
                _titleTxt.color = titleColor;
            }
        }

        void BuildUI()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 450;
            canvas.pixelPerfect = false;

            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            gameObject.AddComponent<GraphicRaycaster>();

            // Dark translucent dungeon backdrop
            _rootPanel = new GameObject("PauseMenuRoot", typeof(RectTransform), typeof(Image));
            _rootPanel.transform.SetParent(transform, false);
            _backdropImg = _rootPanel.GetComponent<Image>();
            _backdropImg.color = backdropColor;
            StretchFull(_rootPanel.GetComponent<RectTransform>());

            // Main wooden gothic card
            var card = new GameObject("PauseCard", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(_rootPanel.transform, false);
            _cardRt = card.GetComponent<RectTransform>();
            _cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            _cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            _cardRt.sizeDelta = cardSize;

            var cardImg = card.GetComponent<Image>();
            cardImg.sprite = CreateWoodFrameSprite(Mathf.RoundToInt(cardSize.x), Mathf.RoundToInt(cardSize.y));
            cardImg.type = Image.Type.Simple;
            cardImg.color = Color.white;

            // Soft drop shadow behind frame
            var cardShadow = card.AddComponent<Shadow>();
            cardShadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            cardShadow.effectDistance = new Vector2(0f, -8f);

            // Top center crest medallion with purple rune glow
            var crest = new GameObject("TopCrest", typeof(RectTransform), typeof(Image));
            crest.transform.SetParent(card.transform, false);
            var crestRt = crest.GetComponent<RectTransform>();
            crestRt.anchorMin = new Vector2(0.5f, 1f);
            crestRt.anchorMax = new Vector2(0.5f, 1f);
            crestRt.anchoredPosition = new Vector2(0f, 4f);
            crestRt.sizeDelta = new Vector2(54f, 54f);
            var crestImg = crest.GetComponent<Image>();
            crestImg.sprite = CreateRuneMedallionSprite(64, true);
            crestImg.raycastTarget = false;

            // Four purple corner runes
            AddCornerRune(card.transform, new Vector2(0f, 1f), new Vector2(18f, -18f), 34f);
            AddCornerRune(card.transform, new Vector2(1f, 1f), new Vector2(-18f, -18f), 34f);
            AddCornerRune(card.transform, new Vector2(0f, 0f), new Vector2(18f, 18f), 34f);
            AddCornerRune(card.transform, new Vector2(1f, 0f), new Vector2(-18f, 18f), 34f);

            // PAUSED Title (warm bone/parchment serif)
            _titleTxt = CreateText(card.transform, "Title", titleText, titleFontSize, titleColor);
            _titleTxt.characterSpacing = 6f;
            var titleRt = _titleTxt.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 1f);
            titleRt.anchorMax = new Vector2(0.5f, 1f);
            titleRt.anchoredPosition = new Vector2(0f, -72f);
            titleRt.sizeDelta = new Vector2(300f, 60f);
            AddTextShadow(_titleTxt, 2.5f);

            // Four textured buttons stacked
            CreateTexturedButton(
                card.transform,
                resumeLabel,
                new Vector2(0f, 70f),
                CreateMossButtonSprite(Mathf.RoundToInt(buttonSize.x), Mathf.RoundToInt(buttonSize.y)),
                resumeTextColor,
                OnResumeClicked);

            CreateTexturedButton(
                card.transform,
                resetLabel,
                new Vector2(0f, -12f),
                CreateStoneBlueButtonSprite(Mathf.RoundToInt(buttonSize.x), Mathf.RoundToInt(buttonSize.y)),
                resetTextColor,
                OnResetClicked);

            CreateTexturedButton(
                card.transform,
                settingsLabel,
                new Vector2(0f, -94f),
                CreateStoneBlueButtonSprite(Mathf.RoundToInt(buttonSize.x), Mathf.RoundToInt(buttonSize.y)),
                resetTextColor,
                OnSettingsClicked);

            CreateTexturedButton(
                card.transform,
                mainMenuLabel,
                new Vector2(0f, -176f),
                CreateMahoganyButtonSprite(Mathf.RoundToInt(buttonSize.x), Mathf.RoundToInt(buttonSize.y)),
                mainMenuTextColor,
                OnMainMenuClicked);
        }

        void AddCornerRune(Transform parent, Vector2 anchor, Vector2 offset, float size)
        {
            var go = new GameObject("CornerRune", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.anchoredPosition = offset;
            rt.sizeDelta = new Vector2(size, size);

            var img = go.GetComponent<Image>();
            img.sprite = CreateRuneMedallionSprite(40, false);
            img.raycastTarget = false;
        }

        void CreateTexturedButton(
            Transform parent,
            string label,
            Vector2 anchoredPos,
            Sprite bgSprite,
            Color textColor,
            UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject($"Btn_{label}", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = buttonSize;

            var img = go.GetComponent<Image>();
            img.sprite = bgSprite;
            img.color = Color.white;

            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
            shadow.effectDistance = new Vector2(0f, -3f);

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.16f, 1.16f, 1.16f, 1f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.78f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.1f;
            btn.colors = colors;
            btn.onClick.AddListener(onClick);

            var txt = CreateText(go.transform, "Label", label, buttonFontSize, textColor);
            txt.characterSpacing = 2.5f;
            AddTextShadow(txt, 1.8f);
            StretchFull(txt.GetComponent<RectTransform>());
        }

        void OnResumeClicked()
        {
            StoryPaused = false;
            if (RealmSession.Instance) RealmSession.Instance.ResumeGame();
            else if (GameManager.Instance) GameManager.Instance.ResumeGame();
            else GameplayClock.Refresh();
            SetVisible(false);
        }

        void OnResetClicked()
        {
            var net = P2PNetworkManager.Instance;
            if (net && net.IsOnline && net.IsClient && DungeonRun.Current) return;
            OnResumeClicked();
            if (RealmSession.Instance) RealmSession.Instance.RestartGame();
            else if (GameManager.Instance) GameManager.Instance.RestartGame();
            else MainMenuManager.Load(MainMenuManager.Story);
        }

        void OnSettingsClicked()
        {
            if (SettingsMenuUI.Instance == null) return;
            SetVisible(false);
            SettingsMenuUI.Instance.Open(() => SetVisible(true));
        }

        void OnMainMenuClicked()
        {
            SetVisible(false);
            if (P2PNetworkManager.Instance != null && P2PNetworkManager.Instance.Role != P2PRole.Offline)
                P2PNetworkManager.Instance.Disconnect();

            OnResumeClicked();
            MainMenuManager.ReturnToMenu();
        }

        static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        TMP_Text CreateText(Transform parent, string name, string content, int fontSize, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var txt = go.GetComponent<TextMeshProUGUI>();
            if (_gothicFont != null)
                txt.font = _gothicFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyles.Bold;
            txt.color = color;
            txt.enableAutoSizing = false;
            txt.extraPadding = true;
            txt.alignment = TextAlignmentOptions.Center;
            return txt;
        }

        static void AddTextShadow(TMP_Text txt, float dist)
        {
            var outline = txt.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.03f, 0.02f, 0.02f, 0.92f);
            outline.effectDistance = new Vector2(dist, -dist);

            var shadow = txt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            shadow.effectDistance = new Vector2(0f, -dist * 1.4f);
        }

        #region Procedural Gothic Textures

        static Sprite CreateWoodFrameSprite(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color darkWoodA = new Color(0.11f, 0.08f, 0.09f, 1f);
            Color darkWoodB = new Color(0.14f, 0.10f, 0.12f, 1f);
            Color ironOuter = new Color(0.05f, 0.05f, 0.07f, 1f);
            Color ironMid = new Color(0.24f, 0.25f, 0.30f, 1f);
            Color ironHi = new Color(0.36f, 0.38f, 0.45f, 1f);

            const int border = 14;
            for (int y = 0; y < h; y++)
            {
                int plankIdx = y / 68;
                bool isSeam = (y % 68) <= 2;
                float grainWave = Mathf.Sin(y * 0.24f) * 0.015f;

                for (int x = 0; x < w; x++)
                {
                    int dx = Mathf.Min(x, w - 1 - x);
                    int dy = Mathf.Min(y, h - 1 - y);
                    int d = Mathf.Min(dx, dy);

                    // Rounded corner clip
                    if (dx < 8 && dy < 8)
                    {
                        float cd = Vector2.Distance(new Vector2(dx, dy), new Vector2(8, 8));
                        if (cd > 8f)
                        {
                            tex.SetPixel(x, y, Color.clear);
                            continue;
                        }
                    }

                    if (d < border)
                    {
                        Color c;
                        if (d < 3 || d > border - 3) c = ironOuter;
                        else if (d == 4 || d == 5) c = ironHi;
                        else c = ironMid;

                        float noise = (Mathf.PerlinNoise(x * 0.15f, y * 0.15f) - 0.5f) * 0.06f;
                        tex.SetPixel(x, y, OffsetColor(c, noise));
                    }
                    else
                    {
                        Color baseCol = (plankIdx % 2 == 0) ? darkWoodA : darkWoodB;
                        float grain = (Mathf.PerlinNoise(x * 0.03f, y * 0.35f) - 0.5f) * 0.055f + grainWave;
                        Color c = isSeam ? baseCol * 0.45f : OffsetColor(baseCol, grain);

                        // Subtle vignette toward inner border
                        if (d < border + 16)
                            c = Color.Lerp(c * 0.65f, c, (d - border) / 16f);

                        c.a = 1f;
                        tex.SetPixel(x, y, c);
                    }
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }

        static Sprite CreateRuneMedallionSprite(int size, bool isTopCrest)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            float half = size * 0.5f;
            Color rimDark = new Color(0.06f, 0.06f, 0.09f, 1f);
            Color rimMid = new Color(0.28f, 0.30f, 0.37f, 1f);
            Color gemBg = new Color(0.11f, 0.07f, 0.16f, 1f);
            Color runeGlow = isTopCrest ? new Color(0.84f, 0.36f, 0.96f, 1f) : new Color(0.68f, 0.28f, 0.88f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - half) / half;
                    float ny = (y + 0.5f - half) / half;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);

                    if (r > 0.96f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    Color c;
                    if (r > 0.84f) c = rimDark;
                    else if (r > 0.72f) c = rimMid;
                    else
                    {
                        c = gemBg;
                        // Simple glowing gothic rune/star pattern
                        float glow = Mathf.Exp(-r * r * 5.2f) * 0.55f;
                        bool runeLine = Mathf.Abs(nx) < 0.08f && Mathf.Abs(ny) < 0.45f
                                     || Mathf.Abs(ny) < 0.08f && Mathf.Abs(nx) < 0.38f
                                     || (Mathf.Abs(Mathf.Abs(nx) + Mathf.Abs(ny) - 0.36f) < 0.07f);
                        c = Color.Lerp(c, runeGlow, Mathf.Clamp01(glow + (runeLine ? 0.75f : 0f)));
                    }
                    c.a = 1f;
                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        static Sprite CreateMossButtonSprite(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color baseA = new Color(0.20f, 0.25f, 0.16f, 1f);
            Color baseB = new Color(0.27f, 0.32f, 0.20f, 1f);
            Color vineCol = new Color(0.14f, 0.11f, 0.08f, 1f);

            FillButtonBase(tex, w, h, baseA, baseB, new Color(0.42f, 0.46f, 0.32f, 1f), 0.12f);

            // Paint dark twisting vine strokes near left and right edges
            for (int x = 10; x < w - 10; x++)
            {
                if (x > 64 && x < w - 64) continue;
                float t = x * 0.14f;
                int vy1 = Mathf.RoundToInt(h * 0.5f + Mathf.Sin(t) * (h * 0.30f));
                int vy2 = Mathf.RoundToInt(h * 0.5f + Mathf.Cos(t * 0.85f) * (h * 0.26f));
                DrawBrushDot(tex, x, vy1, 2, vineCol);
                DrawBrushDot(tex, x, vy2, 1, new Color(0.32f, 0.24f, 0.15f, 1f));
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }

        static Sprite CreateStoneBlueButtonSprite(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color baseA = new Color(0.20f, 0.29f, 0.35f, 1f);
            Color baseB = new Color(0.31f, 0.42f, 0.49f, 1f);
            FillButtonBase(tex, w, h, baseA, baseB, new Color(0.60f, 0.72f, 0.80f, 1f), 0.10f);

            // Subtle pale stone cracks
            Color crack = new Color(0.66f, 0.76f, 0.84f, 0.75f);
            DrawCrack(tex, 38, h - 8, 52, h / 2, crack);
            DrawCrack(tex, 52, h / 2, 42, 10, crack);
            DrawCrack(tex, w - 58, h - 6, w - 42, h / 2 - 4, crack);
            DrawCrack(tex, w - 95, 8, w - 82, 24, crack);

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }

        static Sprite CreateMahoganyButtonSprite(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color baseA = new Color(0.22f, 0.10f, 0.08f, 1f);
            Color baseB = new Color(0.32f, 0.15f, 0.10f, 1f);
            FillButtonBase(tex, w, h, baseA, baseB, new Color(0.46f, 0.24f, 0.16f, 1f), 0.18f);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }

        static void FillButtonBase(Texture2D tex, int w, int h, Color dark, Color light, Color topHighlight, float grainStrength)
        {
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / (h - 1);
                for (int x = 0; x < w; x++)
                {
                    int dx = Mathf.Min(x, w - 1 - x);
                    int dy = Mathf.Min(y, h - 1 - y);
                    int d = Mathf.Min(dx, dy);

                    if (dx < 5 && dy < 5 && Vector2.Distance(new Vector2(dx, dy), new Vector2(5, 5)) > 5f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    if (d < 3)
                    {
                        tex.SetPixel(x, y, new Color(0.04f, 0.03f, 0.04f, 1f));
                        continue;
                    }

                    Color c = Color.Lerp(dark, light, Mathf.Clamp01(ny * 0.9f + 0.1f));
                    float n = (Mathf.PerlinNoise(x * 0.04f, y * 0.28f) - 0.5f) * grainStrength;
                    c = OffsetColor(c, n);

                    if (y >= h - 6)
                        c = Color.Lerp(c, topHighlight, 0.55f);
                    else if (y <= 6)
                        c *= 0.72f;

                    c.a = 1f;
                    tex.SetPixel(x, y, c);
                }
            }
        }

        static void DrawBrushDot(Texture2D tex, int cx, int cy, int r, Color col)
        {
            for (int dx = -r; dx <= r; dx++)
            {
                for (int dy = -r; dy <= r; dy++)
                {
                    int px = cx + dx;
                    int py = cy + dy;
                    if (px >= 3 && px < tex.width - 3 && py >= 3 && py < tex.height - 3)
                        tex.SetPixel(px, py, col);
                }
            }
        }

        static void DrawCrack(Texture2D tex, int x0, int y0, int x1, int y1, Color col)
        {
            int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
            for (int i = 0; i <= steps; i++)
            {
                float t = steps == 0 ? 0f : (float)i / steps;
                int px = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t));
                int py = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t));
                if (px >= 3 && px < tex.width - 3 && py >= 3 && py < tex.height - 3)
                {
                    Color orig = tex.GetPixel(px, py);
                    tex.SetPixel(px, py, Color.Lerp(orig, col, col.a));
                }
            }
        }

        static Color OffsetColor(Color c, float delta)
        {
            return new Color(
                Mathf.Clamp01(c.r + delta),
                Mathf.Clamp01(c.g + delta),
                Mathf.Clamp01(c.b + delta),
                c.a);
        }

        #endregion
    }
}
