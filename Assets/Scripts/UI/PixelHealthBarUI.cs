using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DungeonDACN.UI
{
    /// <summary>
    /// Ornate dark-fantasy pixel-art HUD health bar anchored top-left.
    /// Displays the Witch portrait inside a bronze medallion on the left,
    /// a crimson pixel HP bar with trailing damage bar, a cyan energy/stamina bar,
    /// and three ruby flask icons underneath.
    /// </summary>
    public class PixelHealthBarUI : MonoBehaviour
    {
        public static PixelHealthBarUI Instance { get; private set; }

        [Header("Vi tri & Ti le (Top-Left)")]
        [SerializeField] Vector2 hudPosition = new Vector2(18f, -14f);
        [SerializeField, Range(0.5f, 2.5f)] float hudScale = 1f;
        [SerializeField] Texture2D portraitTexture;

        [Header("Kich thuoc thanh mau & huy hieu")]
        [SerializeField] Vector2 medallionSize = new Vector2(96f, 108f);
        [SerializeField] Vector2 hpBarSize = new Vector2(246f, 22f);
        [SerializeField] Vector2 hpBarOffset = new Vector2(76f, -22f);
        [SerializeField] Vector2 energyBarSize = new Vector2(210f, 18f);
        [SerializeField] Vector2 energyBarOffset = new Vector2(82f, -50f);
        [SerializeField] bool showRubyFlasks = true;
        readonly Image[] flasks = new Image[PlayerPotions.Capacity];
        PlayerPotions potions;
        TMP_Text flaskLabel;
        int lastRemaining = -1;
        int _lastFlaskMode = -1;
        Sprite _rubyFlaskSprite;
        Sprite _manaFlaskSprite;
        float lastPercent;
        UnityEngine.InputSystem.Key lastKey;

        [Header("Mau sac & Chu HP")]
        [SerializeField] Color hpTextColor = new Color(1f, 0.96f, 0.90f, 0.95f);
        [SerializeField] Color hpTint = Color.white;
        [SerializeField] Color energyTint = Color.white;
        [SerializeField] Color ghostColor = new Color(1f, 0.86f, 0.58f, 0.85f);
        [SerializeField] bool showHpText = true;
        [SerializeField] int hpFontSize = 11;

        GameObject _hudRoot;
        RectTransform _rootRt;
        RectTransform _medallionRt;
        RectTransform _hpBarRt;
        RectTransform _enBarRt;
        Image _hpFill;
        Image _hpGhostFill;
        Image _energyFill;
        RawImage _portraitImage;
        TMP_Text _hpText;
        RealmMinimap minimap;
        Health _playerHealth;
        PlayerMovement _playerMovement;
        float _ghostRatio = 1f;
        float _targetRatio = 1f;
        float _energyRatio = 1f;
        float _manaShakeTimer;
        const float ManaShakeDuration = 0.28f;

        public void ShakeManaBar()
        {
            _manaShakeTimer = ManaShakeDuration;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("PixelHealthBarUI");
            go.AddComponent<PixelHealthBarUI>();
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

            SceneManager.sceneLoaded += OnSceneLoaded;
            BuildHUD();
            BindPlayer();
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
                UnbindPlayer();
                Instance = null;
            }
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            BindPlayer();
        }

        void BindPlayer()
        {
            UnbindPlayer();

            var player = GameObject.Find("Player");
            minimap.Bind(player ? player.transform : null);
            if (player != null)
            {
                _playerHealth = player.GetComponent<Health>();
                _playerMovement = player.GetComponent<PlayerMovement>();
                potions = player.GetComponent<PlayerPotions>();
                lastRemaining = -1;
                if (_playerHealth != null)
                {
                    _playerHealth.Changed += OnHealthChanged;
                    OnHealthChanged(_playerHealth.Current, _playerHealth.Max);
                    _ghostRatio = _targetRatio;
                }
            }

        }

        void UnbindPlayer()
        {
            if (_playerHealth != null)
            {
                _playerHealth.Changed -= OnHealthChanged;
                _playerHealth = null;
            }
            _playerMovement = null;
            potions = null;
        }

        void OnHealthChanged(int current, int max)
        {
            _targetRatio = max > 0 ? Mathf.Clamp01((float)current / max) : 0f;
            if (_hpFill != null)
                _hpFill.fillAmount = _targetRatio;
            if (_hpText != null)
                _hpText.text = $"{current}/{max}";
        }

        void Update()
        {
            bool shouldShow = _playerHealth != null &&
                              (MainMenuUI.Instance == null || !MainMenuUI.Instance.IsOpen);

            if (_hudRoot != null && _hudRoot.activeSelf != shouldShow)
                _hudRoot.SetActive(shouldShow);

            bool showMap = shouldShow && !PauseMenuUI.BlocksGameplay && !DungeonDACN.Inventory.GridInventoryUI.BlocksInput && !RestHall.Active;
            if (minimap.gameObject.activeSelf != showMap) minimap.gameObject.SetActive(showMap);
            if (!shouldShow) return;
            RefreshFlasks();

            // Smooth trailing white/gold damage bar
            if (_ghostRatio > _targetRatio)
                _ghostRatio = Mathf.MoveTowards(_ghostRatio, _targetRatio, Time.unscaledDeltaTime * 0.45f);
            else
                _ghostRatio = _targetRatio;

            if (_hpGhostFill != null)
                _hpGhostFill.fillAmount = _ghostRatio;

            // Top blue bar now displays real Mana (replaces old stamina/energy bar)
            var skillSys = DungeonDACN.Inventory.PlayerSkillSystem.Instance;
            float targetMana = skillSys != null ? Mathf.Clamp01(skillSys.CurrentMana / Mathf.Max(1f, skillSys.MaxMana)) : 1f;
            _energyRatio = Mathf.MoveTowards(_energyRatio, targetMana, Time.unscaledDeltaTime * 3.5f);
            if (_energyFill != null)
                _energyFill.fillAmount = _energyRatio;

            if (_enBarRt != null)
            {
                if (_manaShakeTimer > 0f)
                {
                    _manaShakeTimer = Mathf.Max(0f, _manaShakeTimer - Time.unscaledDeltaTime);
                    float progress = _manaShakeTimer / ManaShakeDuration;
                    float ox = Mathf.Sin(_manaShakeTimer * 68f) * 6f * progress;
                    _enBarRt.anchoredPosition = energyBarOffset + new Vector2(ox, 0f);
                    if (_energyFill != null)
                        _energyFill.color = Color.Lerp(energyTint, new Color(1f, 0.38f, 0.45f, 1f), progress * 0.7f);
                }
                else
                {
                    _enBarRt.anchoredPosition = energyBarOffset;
                    if (_energyFill != null && _energyFill.color != energyTint)
                        _energyFill.color = energyTint;
                }
            }
        }

        void RefreshFlasks()
        {
            if (!flaskLabel || !potions) return;
            var key = GameSettings.GetKey(GameSettings.Potion);
            var skillSys = DungeonDACN.Inventory.PlayerSkillSystem.Instance;
            bool manaMode = skillSys != null && skillSys.UsingManaFlask;
            int remaining = manaMode ? skillSys.ManaPotions : potions.Remaining;
            float value = manaMode ? skillSys.ManaPotionRestore : potions.HealPercent;
            int modeKey = manaMode ? 1 : 0;

            if (remaining == lastRemaining && Mathf.Approximately(value, lastPercent) && key == lastKey && _lastFlaskMode == modeKey) return;
            lastRemaining = remaining;
            lastPercent = value;
            lastKey = key;
            _lastFlaskMode = modeKey;

            _rubyFlaskSprite ??= CreateRubyFlaskSprite();
            _manaFlaskSprite ??= CreateManaFlaskSprite();
            Sprite activeSprite = manaMode ? _manaFlaskSprite : _rubyFlaskSprite;
            Color fullCol = Color.white;
            Color emptyCol = new Color(.34f, .38f, .49f, .42f);
            for (int i = 0; i < flasks.Length; i++)
            {
                flasks[i].sprite = activeSprite;
                flasks[i].color = i < remaining ? fullCol : emptyCol;
            }

            string keyName = GameSettings.GetKeyDisplayName(key);
            flaskLabel.text = manaMode
                ? $"[{keyName}] MP {remaining}/{flasks.Length} +{value:0}  [Tab]"
                : $"[{keyName}] HP {remaining}/{flasks.Length} +{value:0.#}%  [Tab]";
            flaskLabel.color = remaining > 0
                ? (manaMode ? new Color32(140, 214, 255, 255) : new Color32(255, 224, 164, 255))
                : new Color32(190, 176, 180, 255);
        }

        void OnValidate()
        {
            ApplyInspectorSettings();
        }

        public void ApplyInspectorSettings()
        {
            if (_rootRt != null)
            {
                _rootRt.anchoredPosition = hudPosition;
                _rootRt.localScale = Vector3.one * hudScale;
            }
            if (_medallionRt != null) _medallionRt.sizeDelta = medallionSize;
            if (_hpBarRt != null)
            {
                _hpBarRt.anchoredPosition = hpBarOffset;
                _hpBarRt.sizeDelta = hpBarSize;
            }
            if (_enBarRt != null)
            {
                _enBarRt.anchoredPosition = energyBarOffset;
                _enBarRt.sizeDelta = energyBarSize;
            }
            if (_hpFill != null) _hpFill.color = hpTint;
            if (_energyFill != null) _energyFill.color = energyTint;
            if (_hpGhostFill != null) _hpGhostFill.color = ghostColor;
            if (_hpText != null)
            {
                _hpText.gameObject.SetActive(showHpText);
                _hpText.fontSize = hpFontSize;
                _hpText.color = hpTextColor;
            }
            if (_portraitImage != null && portraitTexture != null)
                _portraitImage.texture = portraitTexture;
        }

        void BuildHUD()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            canvas.pixelPerfect = false;

            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            minimap = RealmMinimap.Create(transform);
            _hudRoot = new GameObject("HUDRoot", typeof(RectTransform));
            _hudRoot.transform.SetParent(transform, false);
            _rootRt = _hudRoot.GetComponent<RectTransform>();
            _rootRt.anchorMin = new Vector2(0f, 1f);
            _rootRt.anchorMax = new Vector2(0f, 1f);
            _rootRt.pivot = new Vector2(0f, 1f);
            _rootRt.anchoredPosition = hudPosition;
            _rootRt.localScale = Vector3.one * hudScale;
            _rootRt.sizeDelta = new Vector2(360f, 120f);

            // 1. TOP HP BAR (crimson pixel bar framed in bronze/gold with finial tip)
            var hpBarBg = CreateImage(_hudRoot.transform, "HpBarFrame", CreateBarFrameSprite(128, 12, true), hpBarOffset, hpBarSize);
            _hpBarRt = hpBarBg.GetComponent<RectTransform>();
            _hpBarRt.anchorMin = new Vector2(0f, 1f);
            _hpBarRt.anchorMax = new Vector2(0f, 1f);
            _hpBarRt.pivot = new Vector2(0f, 1f);

            // Trailing ghost fill inside frame
            var ghostGo = CreateFilledBar(hpBarBg.transform, "HpGhost", CreateSolidPixelSprite(ghostColor), 4, 4, 16, 4);
            _hpGhostFill = ghostGo.GetComponent<Image>();

            // Main crimson pixel fill
            var hpGo = CreateFilledBar(hpBarBg.transform, "HpFill", CreateCrimsonHpSprite(100, 6), 4, 4, 16, 4);
            _hpFill = hpGo.GetComponent<Image>();
            _hpFill.color = hpTint;

            // Numeric HP text neatly aligned on top right of HP bar
            var hpTextGo = new GameObject("HpText", typeof(RectTransform), typeof(TextMeshProUGUI));
            hpTextGo.transform.SetParent(hpBarBg.transform, false);
            var txtRt = hpTextGo.GetComponent<RectTransform>();
            txtRt.anchorMin = new Vector2(0f, 0f);
            txtRt.anchorMax = new Vector2(1f, 1f);
            txtRt.offsetMin = new Vector2(8f, 0f);
            txtRt.offsetMax = new Vector2(-20f, 0f);
            _hpText = hpTextGo.GetComponent<TextMeshProUGUI>();
            _hpText.text = "100/100";
            _hpText.fontSize = hpFontSize;
            _hpText.fontStyle = FontStyles.Bold;
            _hpText.color = hpTextColor;
            _hpText.alignment = TextAlignmentOptions.Right;
            hpTextGo.SetActive(showHpText);
            var txtOutline = hpTextGo.AddComponent<Outline>();
            txtOutline.effectColor = new Color(0.05f, 0.02f, 0.02f, 0.95f);
            txtOutline.effectDistance = new Vector2(1f, -1f);

            // 2. SECOND ENERGY/STAMINA BAR (cyan pixel bar with bronze trim)
            var enBarBg = CreateImage(_hudRoot.transform, "EnergyBarFrame", CreateBarFrameSprite(110, 10, false), energyBarOffset, energyBarSize);
            _enBarRt = enBarBg.GetComponent<RectTransform>();
            _enBarRt.anchorMin = new Vector2(0f, 1f);
            _enBarRt.anchorMax = new Vector2(0f, 1f);
            _enBarRt.pivot = new Vector2(0f, 1f);

            var enGo = CreateFilledBar(enBarBg.transform, "EnergyFill", CreateCyanEnergySprite(90, 5), 4, 3, 14, 3);
            _energyFill = enGo.GetComponent<Image>();
            _energyFill.color = energyTint;

            // 3. PIXEL RUBY FLASKS below the bars
            if (showRubyFlasks)
            {
                var flaskSprite = CreateRubyFlaskSprite();
                for (int i = 0; i < flasks.Length; i++)
                {
                    var flask = CreateImage(_hudRoot.transform, $"Flask_{i}", flaskSprite, new Vector2(114f + i * 32f, -74f), new Vector2(22f, 26f));
                    flasks[i] = flask.GetComponent<Image>();
                    var fRt = flask.GetComponent<RectTransform>();
                    fRt.anchorMin = new Vector2(0f, 1f);
                    fRt.anchorMax = new Vector2(0f, 1f);
                    fRt.pivot = new Vector2(0f, 1f);
                }
                var label = new GameObject("PotionCount", typeof(RectTransform), typeof(TextMeshProUGUI));
                label.transform.SetParent(_hudRoot.transform, false);
                flaskLabel = label.GetComponent<TextMeshProUGUI>();
                var rt = flaskLabel.rectTransform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
                rt.anchoredPosition = new Vector2(207, -73);
                rt.sizeDelta = new Vector2(136, 24);
                flaskLabel.alignment = TextAlignmentOptions.MidlineLeft;
                flaskLabel.raycastTarget = false;
                flaskLabel.enableAutoSizing = true;
                flaskLabel.fontSizeMin = 9;
                flaskLabel.fontSizeMax = 14;
                flaskLabel.fontStyle = FontStyles.Bold;
                label.AddComponent<Shadow>().effectColor = Color.black;
            }

            // 4. LEFT ORNATE MEDALLION WITH WITCH PORTRAIT (rendered on top of bar left ends)
            var medallion = CreateImage(_hudRoot.transform, "PortraitMedallion", CreateMedallionFrameSprite(64, 72), new Vector2(0f, -2f), medallionSize);
            _medallionRt = medallion.GetComponent<RectTransform>();
            _medallionRt.anchorMin = new Vector2(0f, 1f);
            _medallionRt.anchorMax = new Vector2(0f, 1f);
            _medallionRt.pivot = new Vector2(0f, 1f);

            // Circular mask + Witch portrait texture inside medallion
            var portraitMaskGo = new GameObject("PortraitMask", typeof(RectTransform), typeof(Image), typeof(Mask));
            portraitMaskGo.transform.SetParent(medallion.transform, false);
            var pmRt = portraitMaskGo.GetComponent<RectTransform>();
            pmRt.anchorMin = new Vector2(0.5f, 0.5f);
            pmRt.anchorMax = new Vector2(0.5f, 0.5f);
            pmRt.anchoredPosition = new Vector2(0f, -2f);
            pmRt.sizeDelta = new Vector2(medallionSize.x * 0.75f, medallionSize.x * 0.75f);

            var maskImg = portraitMaskGo.GetComponent<Image>();
            maskImg.sprite = CreateCircleMaskSprite(48);
            portraitMaskGo.GetComponent<Mask>().showMaskGraphic = false;

            var bgFill = new GameObject("PortraitBg", typeof(RectTransform), typeof(Image));
            bgFill.transform.SetParent(portraitMaskGo.transform, false);
            StretchFull(bgFill.GetComponent<RectTransform>());
            bgFill.GetComponent<Image>().color = new Color(0.16f, 0.09f, 0.14f, 1f);

            if (portraitTexture == null)
                portraitTexture = Resources.Load<Texture2D>("UI/WitchPortrait");

            if (portraitTexture != null)
            {
                portraitTexture.filterMode = FilterMode.Point;
                var pGo = new GameObject("WitchPortrait", typeof(RectTransform), typeof(RawImage));
                pGo.transform.SetParent(portraitMaskGo.transform, false);
                var pRt = pGo.GetComponent<RectTransform>();
                pRt.anchorMin = Vector2.zero;
                pRt.anchorMax = Vector2.one;
                pRt.offsetMin = new Vector2(-2f, -4f);
                pRt.offsetMax = new Vector2(2f, 2f);

                _portraitImage = pGo.GetComponent<RawImage>();
                _portraitImage.texture = portraitTexture;
                _portraitImage.color = Color.white;
            }
        }

        static GameObject CreateImage(Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            return go;
        }

        static GameObject CreateFilledBar(Transform parent, string name, Sprite sprite, float left, float bottom, float right, float top)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);

            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            img.fillAmount = 1f;
            img.raycastTarget = false;
            return go;
        }

        static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        #region Procedural Pixel-Art HUD Sprites

        static Sprite CreateMedallionFrameSprite(int w, int h)
        {
            var tex = NewPixelTex(w, h);
            float cx = (w - 1) * 0.5f;
            float cy = (h - 1) * 0.48f;

            Color darkEdge = new Color(0.08f, 0.05f, 0.05f, 1f);
            Color bronzeDark = new Color(0.42f, 0.25f, 0.14f, 1f);
            Color bronzeMid = new Color(0.68f, 0.48f, 0.24f, 1f);
            Color goldHi = new Color(0.88f, 0.72f, 0.42f, 1f);
            Color innerBg = new Color(0.18f, 0.10f, 0.16f, 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    // Top crown ornament
                    bool topCrown = y > h - 14 && Mathf.Abs(dx) < (12f - (y - (h - 14)) * 0.75f);
                    // Bottom finial ornament
                    bool botCrest = y < 10 && Mathf.Abs(dx) < (10f - (10 - y) * 0.75f);

                    if (dist <= 27f)
                    {
                        if (dist >= 25.5f) tex.SetPixel(x, y, darkEdge);
                        else if (dist >= 23.5f) tex.SetPixel(x, y, dy > 0 ? goldHi : bronzeMid);
                        else if (dist >= 21.5f) tex.SetPixel(x, y, bronzeDark);
                        else tex.SetPixel(x, y, innerBg);
                    }
                    else if (topCrown || botCrest)
                    {
                        float ax = Mathf.Abs(dx);
                        Color c = ax < 2f ? goldHi : (ax < 5f ? bronzeMid : bronzeDark);
                        tex.SetPixel(x, y, c);
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }


        static Sprite CreateCircleMaskSprite(int size)
        {
            var tex = NewPixelTex(size, size);
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float r = Vector2.Distance(new Vector2(x, y), new Vector2(half, half));
                    tex.SetPixel(x, y, r <= half ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        static Sprite CreateBarFrameSprite(int w, int h, bool hasFinialTip)
        {
            var tex = NewPixelTex(w, h);
            Color dark = new Color(0.08f, 0.05f, 0.05f, 1f);
            Color bronze = new Color(0.62f, 0.44f, 0.22f, 1f);
            Color gold = new Color(0.84f, 0.68f, 0.36f, 1f);
            Color bg = new Color(0.14f, 0.08f, 0.12f, 1f);

            int bodyEnd = hasFinialTip ? w - 8 : w - 6;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (x < bodyEnd)
                    {
                        bool outerBorder = y == 0 || y == h - 1 || x == 0;
                        bool goldRim = y == 1 || y == h - 2 || x == bodyEnd - 1;
                        if (outerBorder) tex.SetPixel(x, y, dark);
                        else if (goldRim) tex.SetPixel(x, y, y >= h / 2 ? gold : bronze);
                        else tex.SetPixel(x, y, bg);
                    }
                    else
                    {
                        // Pointed ornate finial tip on the right
                        int dy = Mathf.Abs(y - h / 2);
                        int tx = x - bodyEnd;
                        if (dy <= Mathf.Max(0, (hasFinialTip ? 4 : 3) - tx / 2))
                            tex.SetPixel(x, y, dy == 0 ? gold : bronze);
                        else
                            tex.SetPixel(x, y, Color.clear);
                    }
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }


        static Sprite CreateCrimsonHpSprite(int w, int h)
        {
            var tex = NewPixelTex(w, h);
            for (int y = 0; y < h; y++)
            {
                Color c = y == h - 1 ? new Color(1f, 0.38f, 0.44f, 1f)
                        : y >= h / 2 ? new Color(0.88f, 0.14f, 0.24f, 1f)
                        : new Color(0.62f, 0.08f, 0.16f, 1f);
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, c);
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }


        static Sprite CreateCyanEnergySprite(int w, int h)
        {
            var tex = NewPixelTex(w, h);
            for (int y = 0; y < h; y++)
            {
                Color c = y == h - 1 ? new Color(0.45f, 0.90f, 0.96f, 1f)
                        : y >= h / 2 ? new Color(0.18f, 0.64f, 0.78f, 1f)
                        : new Color(0.14f, 0.42f, 0.62f, 1f);
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, c);
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }


        static Sprite CreateSolidPixelSprite(Color col)
        {
            var tex = NewPixelTex(2, 2);
            tex.SetPixels(new[] { col, col, col, col });
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
        }


        static Sprite CreateManaFlaskSprite()
        {
            // Bright vivid cyan-blue mana potion flask matching the ruby flask silhouette
            string[] art =
            {
                "....GGG....",
                "....DDD....",
                "...GGGGG...",
                "....BBB....",
                "...BHHHB...",
                "..BHHHHHB..",
                ".BBHHHBBBB.",
                ".BBBBBBBBB.",
                ".BBBBBDBBB.",
                ".BBBBDDDBB.",
                "..BBDDDDB..",
                "...DDDDD...",
                "..........."
            };

            int h = art.Length;
            int w = art[0].Length;
            var tex = NewPixelTex(w, h);

            for (int y = 0; y < h; y++)
            {
                string row = art[h - 1 - y];
                for (int x = 0; x < w; x++)
                {
                    Color c = row[x] switch
                    {
                        'G' => new Color(0.88f, 0.74f, 0.42f, 1f),
                        'B' => new Color(0.14f, 0.68f, 1.00f, 1f),
                        'H' => new Color(0.62f, 0.96f, 1.00f, 1f),
                        'D' => new Color(0.08f, 0.34f, 0.68f, 1f),
                        _ => Color.clear
                    };
                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }
        static Sprite CreateRubyFlaskSprite()
        {
            // 11x13 pixel ruby potion flask with gold stopper
            string[] art =
            {
                "....GGG....",
                "....DDD....",
                "...GGGGG...",
                "....RRR....",
                "...RHHHR...",
                "..RHHHHHR..",
                ".RRHHHRRRR.",
                ".RRRRRRRRR.",
                ".RRRRRDRRR.",
                ".RRRRDDDRR.",
                "..RRDDDDR..",
                "...DDDDD...",
                "..........."
            };

            int h = art.Length;
            int w = art[0].Length;
            var tex = NewPixelTex(w, h);

            for (int y = 0; y < h; y++)
            {
                string row = art[h - 1 - y];
                for (int x = 0; x < w; x++)
                {
                    Color c = row[x] switch
                    {
                        'G' => new Color(0.84f, 0.68f, 0.36f, 1f),
                        'R' => new Color(0.76f, 0.14f, 0.20f, 1f),
                        'H' => new Color(0.96f, 0.38f, 0.42f, 1f),
                        'D' => new Color(0.42f, 0.08f, 0.12f, 1f),
                        _ => Color.clear
                    };
                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }


        static Texture2D NewPixelTex(int w, int h)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
        }

        #endregion
    }
}
