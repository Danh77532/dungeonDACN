using DungeonDACN.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace DungeonDACN.UI
{
    /// <summary>
    /// Full-screen Main Menu completely separated from the gameplay screen.
    /// Provides Play, Load, Co-op (P2P), Option, and Exit.
    /// </summary>
    [RequireComponent(typeof(MainMenuManager))]
    public class MainMenuUI : MonoBehaviour
    {
        public static MainMenuUI Instance { get; private set; }

        const string PrefVolume = "Dungeon_MasterVolume";
        const string PrefFullscreen = "Dungeon_Fullscreen";
        const string PrefVSync = "Dungeon_VSync";

        enum MenuPage { Main, Option, Coop }

        public bool IsOpen { get; private set; } = true;

        [Header("Nen & Font (co the de trong de tu nap tu Resources)")]
        [SerializeField] Texture2D backgroundTexture;
        [SerializeField] Font customFont;
        [SerializeField] Color fallbackBackdropColor = new Color(0.04f, 0.05f, 0.08f, 1f);

        [Header("Tieu de & Phu de")]
        [SerializeField] string gameTitle = "SHADOW DUNGEON";
        [SerializeField] int titleFontSize = 66;
        [SerializeField] float titleCharacterSpacing = 12f;
        [SerializeField] Vector2 titlePosition = new Vector2(0f, 88f);
        [SerializeField] Color titleColor = Color.white;

        [Space(4)]
        [SerializeField] string subtitleText = "ECHOES OF THE ABYSS";
        [SerializeField] int subtitleFontSize = 19;
        [SerializeField] float subtitleCharacterSpacing = 5f;
        [SerializeField] Vector2 subtitlePosition = new Vector2(0f, 36f);
        [SerializeField] Color subtitleColor = new Color(0.95f, 0.96f, 0.98f, 0.92f);

        [Header("Danh sach nut Menu")]
        [SerializeField] Vector2 menuListPosition = new Vector2(0f, -135f);
        [SerializeField] float menuItemSpacing = 6f;
        [SerializeField] int buttonFontSize = 24;
        [SerializeField] Color buttonTextColor = new Color(0.92f, 0.94f, 0.97f, 0.92f);
        [SerializeField] Color buttonHoverColor = Color.white;

        Canvas _canvas;
        GameObject _rootPanel;
        Image _rootBackdropImg;
        RawImage _bgRawImage;
        TMP_Text _titleTxt;
        TMP_Text _subtitleTxt;
        RectTransform _mainPageRt;
        VerticalLayoutGroup _mainPageVlg;
        GameObject _mainPage;
        GameObject _optionPage;
        GameObject _coopPage;
        TMP_Text _statusText;
        TMP_Text _loadButtonLabel;

        // Option controls
        Slider _volumeSlider;
        TMP_Text _volumeValueText;
        Toggle _fullscreenToggle;
        Toggle _vsyncToggle;

        // Co-op controls
        TMP_InputField _playerNameInput;
        TMP_InputField _roomNameInput;
        TMP_InputField _joinIpInput;
        TMP_InputField _portInput;
        TMP_Text _coopStatusText;
        Transform _lanListContainer;
        TMP_Text _scanButtonLabel;
        bool _isScanningLan;
        float _nextLanRefresh;

        PlayerInputReader _cachedInput;
        Camera _disabledGameplayCam;
        Camera _menuCamera;
        TMP_FontAsset _serifFontAsset;
        bool _enteredGameOnce;
        MainMenuManager _modes;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("MainMenuUI");
            go.AddComponent<MainMenuUI>();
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

            _modes = GetComponent<MainMenuManager>();
            if (!_modes) _modes = gameObject.AddComponent<MainMenuManager>();
            ApplySavedOptions();
            EnsureEventSystem();
            BuildUI();
            SetAcademyFonts(SceneManager.GetActiveScene());

            SceneManager.sceneLoaded += OnSceneLoaded;

            string scene = SceneManager.GetActiveScene().name;
            if (scene == MainMenuManager.Story || scene == MainMenuManager.Tower ||
                scene == HubProgressionManager.Room || RealmMap.UsesHero(SceneManager.GetActiveScene()))
                HideMenuAndStartGame();
            else ShowMenu();
        }

        // Ca menu va bo quan ly mang deu khoi tao sau khi nap scene.
        void Start()
        {
            if (Instance != this || !P2PNetworkManager.Instance) return;
            P2PNetworkManager.Instance.SessionStateChanged += OnP2PSessionChanged;
            OnP2PSessionChanged();
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
                if (P2PNetworkManager.Instance != null)
                    P2PNetworkManager.Instance.SessionStateChanged -= OnP2PSessionChanged;
                RestoreGameplayWorld();
                Instance = null;
            }
        }

        static void SetAcademyFonts(Scene scene)
        {
            if (scene.name != MainMenuManager.Tower && scene.name != MainMenuManager.Story &&
                scene.name != HubProgressionManager.Room) return;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
                    ApplyMenuFont(label);
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            SetAcademyFonts(scene);
            EnsureEventSystem();
            _cachedInput = null;
            _disabledGameplayCam = null;

            if (IsOpen)
            {
                IsolateMenuFromGameplay(true);
                GameplayClock.Refresh();
            }
        }

        void OnP2PSessionChanged()
        {
            var net = P2PNetworkManager.Instance;
            if (net == null) return;

            if (_coopStatusText != null)
                _coopStatusText.text = net.StatusMessage;

            if (IsOpen && net.IsOnline)
            {
                HideMenuAndStartGame();
            }
        }

        void Update()
        {
            if (!IsOpen) return;

            if (_isScanningLan && Time.realtimeSinceStartup >= _nextLanRefresh)
            {
                _nextLanRefresh = Time.realtimeSinceStartup + 0.6f;
                RefreshLanRoomsUI();
            }


        }

        public void ShowMenu()
        {
            IsOpen = true;
            if (_rootPanel != null) _rootPanel.SetActive(true);
            SwitchPage(MenuPage.Main);
            ShowStatus(string.Empty);
            RefreshLoadButtonState();
            IsolateMenuFromGameplay(true);
            GameplayClock.Refresh();
        }

        public void HideMenuAndStartGame()
        {
            StopLanScan();
            IsOpen = false;
            _enteredGameOnce = true;
            if (_rootPanel != null) _rootPanel.SetActive(false);
            GameplayClock.Refresh();
            RestoreGameplayWorld();
        }

        void IsolateMenuFromGameplay(bool isolate)
        {
            if (_cachedInput == null)
            {
                var player = GameObject.Find("Player");
                if (player != null) _cachedInput = player.GetComponent<PlayerInputReader>();
            }
            if (_cachedInput != null)
                _cachedInput.enabled = !isolate;

            if (isolate)
            {
                var cam = Camera.main;
                if (cam != null && cam.enabled)
                {
                    _disabledGameplayCam = cam;
                    cam.enabled = false;
                }
                EnsureMenuCamera(true);
                AudioListener.pause = true;
            }
            else
            {
                RestoreGameplayWorld();
            }
        }

        void EnsureMenuCamera(bool active)
        {
            if (active && _menuCamera == null)
            {
                var camGo = new GameObject("MainMenuCamera");
                camGo.transform.SetParent(transform, false);
                _menuCamera = camGo.AddComponent<Camera>();
                _menuCamera.clearFlags = CameraClearFlags.SolidColor;
                _menuCamera.backgroundColor = new Color(0.08f, 0.09f, 0.14f, 1f);
                _menuCamera.cullingMask = 0; // Render nothing from gameplay world
                _menuCamera.depth = 100f;
            }
            if (_menuCamera != null)
                _menuCamera.enabled = active;
        }

        void RestoreGameplayWorld()
        {
            EnsureMenuCamera(false);

            if (_cachedInput != null)
                _cachedInput.enabled = true;

            if (_disabledGameplayCam != null)
            {
                _disabledGameplayCam.enabled = true;
                _disabledGameplayCam = null;
            }
            else if (Camera.main != null)
            {
                Camera.main.enabled = true;
            }

            AudioListener.pause = false;
        }

        void RefreshLoadButtonState()
        {
            if (_loadButtonLabel == null) return;
            bool hasSave = CheckpointShrine.HasSavedGame();
            _loadButtonLabel.text = hasSave ? "Load" : "Load (Empty)";
        }

        #region Button Actions

        void OnPlayClicked() => _modes.StartStoryIntro();

        // Dung lai font co dau cua menu neu nhan van dung font mac dinh cua TMP.
        internal static void ApplyMenuFont(TMP_Text label)
        {
            if (!label || !Instance || !Instance._serifFontAsset) return;
            if (!label.font || label.font == TMP_Settings.defaultFontAsset)
                label.font = Instance._serifFontAsset;
        }

        internal void ShowStatus(string message)
        {
            if (_statusText) _statusText.text = message;
        }

        internal void BeginNewGame(bool intro)
        {
            bool shouldReload = _enteredGameOnce;
            if(DungeonRun.Current)
            {
                DungeonRun.ResetCampaign();
                if(shouldReload) DungeonDACN.Inventory.GridInventoryManager.Instance?.Restore(null);
            }
            CheckpointShrine.ClearCheckpoint();
            if (_statusText != null) _statusText.text = string.Empty;

            HideMenuAndStartGame();

            if (intro) MainMenuManager.Load(MainMenuManager.Story);
            else if (shouldReload && GameManager.Instance != null)
                GameManager.Instance.RestartLevelFromNetwork();
        }

        void OnLoadClicked()
        {
            if (!CheckpointShrine.TryLoadSavedGame(out string sceneName, out int buildIndex, out Vector3 savedPos))
            {
                if (_statusText != null)
                    _statusText.text = "No saved checkpoint found!";
                return;
            }

            if (_statusText != null) _statusText.text = string.Empty;
            HideMenuAndStartGame();

            var activeScene = SceneManager.GetActiveScene();
            if(DungeonRun.Current && sceneName==activeScene.name)
            {
                DungeonRun.RestoreProgress();
                GameManager.Instance.RestartLevelFromNetwork();
                return;
            }
            if (!string.IsNullOrEmpty(sceneName) && activeScene.name != sceneName)
            {
                if (Application.CanStreamedLevelBeLoaded(sceneName)) SceneManager.LoadScene(sceneName);
                else ShowMenu();
                return;
            }

            var player = GameObject.Find("Player");
            if (player != null)
            {
                player.transform.position = savedPos;
                if (player.TryGetComponent(out Rigidbody2D rb))
                    rb.linearVelocity = Vector2.zero;
                if (player.TryGetComponent(out Health h))
                    h.Heal(h.Max);
            }
        }

        void OnOptionClicked()
        {
            if (SettingsMenuUI.Instance != null)
                SettingsMenuUI.Instance.Open();
            else
                SwitchPage(MenuPage.Option);
        }

        void OnCoopClicked()
        {
            SwitchPage(MenuPage.Coop);
            var net = P2PNetworkManager.Instance;
            if (net != null && _coopStatusText != null)
                _coopStatusText.text = net.StatusMessage;
        }

        void OnExitClicked()
        {
            if (P2PNetworkManager.Instance != null)
                P2PNetworkManager.Instance.Disconnect();

            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        void OnHostCoopClicked()
        {
            var net = P2PNetworkManager.Instance;
            if (net == null) return;

            int port = ParsePort();
            string pName = _playerNameInput != null ? _playerNameInput.text : "Host";
            string rName = _roomNameInput != null ? _roomNameInput.text : "Dungeon Co-op";

            if (net.HostRoom(rName, pName, port))
            {
                HideMenuAndStartGame();
            }
            else if (_coopStatusText != null)
            {
                _coopStatusText.text = net.StatusMessage;
            }
        }

        void OnJoinCoopClicked()
        {
            var net = P2PNetworkManager.Instance;
            if (net == null) return;

            int port = ParsePort();
            string ip = _joinIpInput != null ? _joinIpInput.text : "127.0.0.1";
            string pName = _playerNameInput != null ? _playerNameInput.text : "Client";

            net.JoinRoom(ip, port, pName);
            if (_coopStatusText != null)
                _coopStatusText.text = net.StatusMessage;
        }

        void OnToggleScanLanClicked()
        {
            var net = P2PNetworkManager.Instance;
            if (net == null) return;

            _isScanningLan = !_isScanningLan;
            if (_isScanningLan)
            {
                net.StartLanDiscovery();
                if (_scanButtonLabel != null) _scanButtonLabel.text = "STOP SCAN";
                RefreshLanRoomsUI();
            }
            else
            {
                StopLanScan();
            }
        }

        void StopLanScan()
        {
            if (!_isScanningLan) return;
            _isScanningLan = false;
            if (P2PNetworkManager.Instance != null)
                P2PNetworkManager.Instance.StopLanDiscovery();
            if (_scanButtonLabel != null) _scanButtonLabel.text = "SCAN LAN";
        }

        int ParsePort()
        {
            if (_portInput != null && int.TryParse(_portInput.text, out int port) && port >= 1024 && port <= 65535)
                return port;
            return P2PTransport.DefaultGamePort;
        }

        #endregion

        #region Options Persistence

        void ApplySavedOptions()
        {
            float vol = PlayerPrefs.GetFloat(PrefVolume, 1f);
            AudioListener.volume = Mathf.Clamp01(vol);

            bool fs = PlayerPrefs.GetInt(PrefFullscreen, Screen.fullScreen ? 1 : 0) == 1;
            Screen.fullScreen = fs;

            int vsync = PlayerPrefs.GetInt(PrefVSync, QualitySettings.vSyncCount);
            QualitySettings.vSyncCount = vsync;
        }

        void OnVolumeChanged(float val)
        {
            AudioListener.volume = Mathf.Clamp01(val);
            PlayerPrefs.SetFloat(PrefVolume, AudioListener.volume);
            PlayerPrefs.Save();
            if (_volumeValueText != null)
                _volumeValueText.text = $"{Mathf.RoundToInt(val * 100f)}%";
        }

        void OnFullscreenChanged(bool isFull)
        {
            Screen.fullScreen = isFull;
            PlayerPrefs.SetInt(PrefFullscreen, isFull ? 1 : 0);
            PlayerPrefs.Save();
        }

        void OnVSyncChanged(bool enabled)
        {
            QualitySettings.vSyncCount = enabled ? 1 : 0;
            PlayerPrefs.SetInt(PrefVSync, QualitySettings.vSyncCount);
            PlayerPrefs.Save();
        }

        #endregion

        #region Procedural UGUI Builder

        void SwitchPage(MenuPage page)
        {
            if (_mainPage != null) _mainPage.SetActive(page == MenuPage.Main);
            if (_optionPage != null) _optionPage.SetActive(page == MenuPage.Option);
            if (_coopPage != null) _coopPage.SetActive(page == MenuPage.Coop);

            if (page != MenuPage.Coop)
                StopLanScan();
        }

        static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            esGo.AddComponent<InputSystemUIInputModule>();
#else
            esGo.AddComponent<StandaloneInputModule>();
#endif
        }

        void OnValidate()
        {
            if (_rootBackdropImg != null) _rootBackdropImg.color = fallbackBackdropColor;
            if (_bgRawImage != null && backgroundTexture != null) _bgRawImage.texture = backgroundTexture;
            if (_titleTxt != null)
            {
                _titleTxt.text = gameTitle;
                _titleTxt.fontSize = titleFontSize;
                _titleTxt.characterSpacing = titleCharacterSpacing;
                _titleTxt.color = titleColor;
                _titleTxt.rectTransform.anchoredPosition = titlePosition;
            }
            if (_subtitleTxt != null)
            {
                _subtitleTxt.text = subtitleText;
                _subtitleTxt.fontSize = subtitleFontSize;
                _subtitleTxt.characterSpacing = subtitleCharacterSpacing;
                _subtitleTxt.color = subtitleColor;
                _subtitleTxt.rectTransform.anchoredPosition = subtitlePosition;
            }
            if (_mainPageRt != null) _mainPageRt.anchoredPosition = menuListPosition;
            if (_mainPageVlg != null) _mainPageVlg.spacing = menuItemSpacing;
        }

        void LoadSerifFont()
        {
            if (_serifFontAsset != null) return;
            var ttf = customFont != null ? customFont : Resources.Load<Font>("UI/MenuSerif");
            if (ttf != null)
            {
                _serifFontAsset = TMP_FontAsset.CreateFontAsset(
                    ttf,
                    72,
                    8,
                    UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,
                    1024,
                    1024);
            }
        }

        void BuildUI()
        {
            LoadSerifFont();

            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 500;
            _canvas.pixelPerfect = false; // Keep TMP SDF anti-aliasing smooth and sharp

            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            gameObject.AddComponent<GraphicRaycaster>();

            // 100% opaque backdrop so Main Menu is completely separated from gameplay
            _rootPanel = CreatePanel(transform, "MainMenuRoot", fallbackBackdropColor);
            _rootBackdropImg = _rootPanel.GetComponent<Image>();
            StretchFull(_rootPanel.GetComponent<RectTransform>());

            // Background image from Inspector or Resources/UI/MainMenuBg
            if (backgroundTexture == null)
                backgroundTexture = Resources.Load<Texture2D>("UI/MainMenuBg");

            if (backgroundTexture != null)
            {
                var bgGo = new GameObject("BackgroundImage", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
                bgGo.transform.SetParent(_rootPanel.transform, false);
                StretchFull(bgGo.GetComponent<RectTransform>());

                _bgRawImage = bgGo.GetComponent<RawImage>();
                _bgRawImage.texture = backgroundTexture;
                _bgRawImage.color = Color.white;
                _bgRawImage.raycastTarget = false;

                var fitter = bgGo.GetComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = (float)backgroundTexture.width / Mathf.Max(1, backgroundTexture.height);
            }

            // Frameless full-area container (no box background or border)
            var card = new GameObject("MenuContainer", typeof(RectTransform));
            card.transform.SetParent(_rootPanel.transform, false);
            var cardRt = card.GetComponent<RectTransform>();
            StretchFull(cardRt);

            // Ethereal Serif Title (Ender Lilies style)
            _titleTxt = CreateText(card.transform, "Title", gameTitle, titleFontSize, FontStyles.Normal, titleColor);
            _titleTxt.characterSpacing = titleCharacterSpacing;
            _titleTxt.alignment = TextAlignmentOptions.Center;
            ApplyTextContrast(_titleTxt, 2.2f);
            var titleRt = _titleTxt.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 0.5f);
            titleRt.anchorMax = new Vector2(0.5f, 0.5f);
            titleRt.anchoredPosition = titlePosition;
            titleRt.sizeDelta = new Vector2(1000f, 90f);

            _subtitleTxt = CreateText(card.transform, "Subtitle", subtitleText, subtitleFontSize, FontStyles.Normal, subtitleColor);
            _subtitleTxt.characterSpacing = subtitleCharacterSpacing;
            _subtitleTxt.alignment = TextAlignmentOptions.Center;
            ApplyTextContrast(_subtitleTxt, 1.5f);
            var subRt = _subtitleTxt.GetComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0.5f, 0.5f);
            subRt.anchorMax = new Vector2(0.5f, 0.5f);
            subRt.anchoredPosition = subtitlePosition;
            subRt.sizeDelta = new Vector2(700f, 32f);

            BuildMainPage(card.transform);
            BuildOptionPage(card.transform);
            BuildCoopPage(card.transform);
        }

        void BuildMainPage(Transform parent)
        {
            _mainPage = new GameObject("MainPage", typeof(RectTransform));
            _mainPage.transform.SetParent(parent, false);
            _mainPageRt = _mainPage.GetComponent<RectTransform>();
            _mainPageRt.anchorMin = new Vector2(0.5f, 0.5f);
            _mainPageRt.anchorMax = new Vector2(0.5f, 0.5f);
            _mainPageRt.anchoredPosition = menuListPosition;
            _mainPageRt.sizeDelta = new Vector2(320f, 260f);

            _mainPageVlg = _mainPage.AddComponent<VerticalLayoutGroup>();
            _mainPageVlg.spacing = menuItemSpacing;
            _mainPageVlg.childAlignment = TextAnchor.UpperCenter;
            _mainPageVlg.childControlWidth = true;
            _mainPageVlg.childControlHeight = false;
            _mainPageVlg.childForceExpandWidth = true;
            _mainPageVlg.childForceExpandHeight = false;

            CreateFramelessMenuButton(_mainPage.transform, "Play", OnPlayClicked);
            if (Application.CanStreamedLevelBeLoaded(HubProgressionManager.Room))
                CreateFramelessMenuButton(_mainPage.transform, "Phòng nghỉ", () =>
                {
                    if (P2PNetworkManager.Instance && P2PNetworkManager.Instance.IsOnline) return;
                    HideMenuAndStartGame();
                    CheckpointShrine.ForgetSpawn();
                    MainMenuManager.Load(HubProgressionManager.Room);
                });
            CreateFramelessMenuButton(_mainPage.transform, "Vượt Tháp", _modes.StartTowerHardMode);
            var loadBtn = CreateFramelessMenuButton(_mainPage.transform, "Load", OnLoadClicked);
            _loadButtonLabel = loadBtn.GetComponentInChildren<TMP_Text>();
            CreateFramelessMenuButton(_mainPage.transform, "Co-op", OnCoopClicked);
            CreateFramelessMenuButton(_mainPage.transform, "Option", OnOptionClicked);
            CreateFramelessMenuButton(_mainPage.transform, "Exit", OnExitClicked);

            _statusText = CreateText(_mainPage.transform, "StatusText", "", 15, FontStyles.Normal, new Color(1f, 0.78f, 0.65f));
            _statusText.alignment = TextAlignmentOptions.Center;
            ApplyTextContrast(_statusText, 1.4f);
            _statusText.GetComponent<RectTransform>().sizeDelta = new Vector2(360f, 28f);
        }

        void BuildOptionPage(Transform parent)
        {
            _optionPage = CreatePanel(parent, "OptionPage", new Color(0.05f, 0.06f, 0.10f, 0.78f));
            var rt = _optionPage.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, -150f);
            rt.sizeDelta = new Vector2(480f, 300f);

            var vlg = _optionPage.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 16f;
            vlg.padding = new RectOffset(20, 20, 18, 18);
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;

            var header = CreateText(_optionPage.transform, "Header", "Options", 26, FontStyles.Normal, Color.white);
            header.alignment = TextAlignmentOptions.Center;
            ApplyTextContrast(header, 1.4f);
            header.GetComponent<RectTransform>().sizeDelta = new Vector2(440f, 34f);

            var volRow = CreateRow(_optionPage.transform, 38f, 440f);
            var volLabel = CreateText(volRow.transform, "VolLabel", "Master Volume", 18, FontStyles.Normal, Color.white);
            volLabel.GetComponent<RectTransform>().sizeDelta = new Vector2(160f, 34f);

            _volumeSlider = CreateSlider(volRow.transform, 0f, 1f, AudioListener.volume, OnVolumeChanged);
            _volumeValueText = CreateText(volRow.transform, "VolVal", $"{Mathf.RoundToInt(AudioListener.volume * 100f)}%", 18, FontStyles.Normal, Color.white);
            _volumeValueText.alignment = TextAlignmentOptions.Right;
            _volumeValueText.GetComponent<RectTransform>().sizeDelta = new Vector2(60f, 34f);

            _fullscreenToggle = CreateToggleRow(_optionPage.transform, "Fullscreen", Screen.fullScreen, OnFullscreenChanged);
            _vsyncToggle = CreateToggleRow(_optionPage.transform, "VSync", QualitySettings.vSyncCount > 0, OnVSyncChanged);

            CreateFramelessMenuButton(_optionPage.transform, "Back", () => SwitchPage(MenuPage.Main));
        }

        void BuildCoopPage(Transform parent)
        {
            _coopPage = CreatePanel(parent, "CoopPage", new Color(0.05f, 0.06f, 0.10f, 0.78f));
            var rt = _coopPage.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, -155f);
            rt.sizeDelta = new Vector2(510f, 360f);

            var vlg = _coopPage.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.padding = new RectOffset(20, 20, 14, 14);
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;

            var header = CreateText(_coopPage.transform, "Header", "Co-op (P2P Online)", 24, FontStyles.Normal, Color.white);
            header.alignment = TextAlignmentOptions.Center;
            ApplyTextContrast(header, 1.4f);
            header.GetComponent<RectTransform>().sizeDelta = new Vector2(460f, 30f);

            _coopStatusText = CreateText(_coopPage.transform, "CoopStatus", "Ready to Host or Join via P2P UDP", 15, FontStyles.Normal, new Color(0.88f, 0.92f, 0.98f));
            _coopStatusText.alignment = TextAlignmentOptions.Center;
            _coopStatusText.GetComponent<RectTransform>().sizeDelta = new Vector2(460f, 22f);

            var row1 = CreateRow(_coopPage.transform, 34f, 460f);
            _playerNameInput = CreateInputField(row1.transform, "Player Name", "Adventurer", 260f);
            _portInput = CreateInputField(row1.transform, "Port", "7777", 110f);

            var row2 = CreateRow(_coopPage.transform, 36f, 460f);
            _roomNameInput = CreateInputField(row2.transform, "Room Name", "Dungeon Co-op", 260f);
            CreateMenuButton(row2.transform, "Host Room", new Color(0.22f, 0.25f, 0.34f, 0.9f), OnHostCoopClicked, 180f, 34f);

            var row3 = CreateRow(_coopPage.transform, 36f, 460f);
            _joinIpInput = CreateInputField(row3.transform, "Host IP", "127.0.0.1", 260f);
            CreateMenuButton(row3.transform, "Join IP", new Color(0.22f, 0.25f, 0.34f, 0.9f), OnJoinCoopClicked, 180f, 34f);

            var row4 = CreateRow(_coopPage.transform, 32f, 460f);
            var lanTitle = CreateText(row4.transform, "LanTitle", "LAN Rooms (UDP 7778):", 15, FontStyles.Normal, Color.white);
            lanTitle.GetComponent<RectTransform>().sizeDelta = new Vector2(280f, 28f);
            var scanBtn = CreateMenuButton(row4.transform, "Scan LAN", new Color(0.22f, 0.25f, 0.34f, 0.9f), OnToggleScanLanClicked, 160f, 30f);
            _scanButtonLabel = scanBtn.GetComponentInChildren<TMP_Text>();

            var lanBox = CreatePanel(_coopPage.transform, "LanListBox", new Color(0.03f, 0.04f, 0.07f, 0.85f));
            lanBox.GetComponent<RectTransform>().sizeDelta = new Vector2(460f, 82f);
            var lanVlg = lanBox.AddComponent<VerticalLayoutGroup>();
            lanVlg.spacing = 4f;
            lanVlg.padding = new RectOffset(6, 6, 6, 6);
            lanVlg.childControlWidth = true;
            lanVlg.childControlHeight = false;
            _lanListContainer = lanBox.transform;

            CreateFramelessMenuButton(_coopPage.transform, "Back", () => SwitchPage(MenuPage.Main));
        }

        void RefreshLanRoomsUI()
        {
            if (_lanListContainer == null || P2PNetworkManager.Instance == null) return;

            for (int i = _lanListContainer.childCount - 1; i >= 0; i--)
                Destroy(_lanListContainer.GetChild(i).gameObject);

            var rooms = P2PNetworkManager.Instance.LanRooms;
            if (rooms.Count == 0)
            {
                var empty = CreateText(_lanListContainer, "Empty", "Scanning LAN...", 14, FontStyles.Italic, new Color(0.65f, 0.7f, 0.78f));
                empty.GetComponent<RectTransform>().sizeDelta = new Vector2(430f, 24f);
                return;
            }

            foreach (var kv in rooms)
            {
                var room = kv.Value;
                var row = CreateRow(_lanListContainer, 28f, 440f);
                var info = CreateText(row.transform, "Info", $"{room.RoomName} ({room.PlayerCount}/{room.MaxPlayers}) - {room.HostIp}:{room.Port}", 14, FontStyles.Normal, Color.white);
                info.GetComponent<RectTransform>().sizeDelta = new Vector2(330f, 26f);

                string targetIp = room.HostIp;
                int targetPort = room.Port;
                CreateMenuButton(row.transform, "JOIN", new Color(0.18f, 0.62f, 0.28f), () =>
                {
                    StopLanScan();
                    string pName = _playerNameInput != null ? _playerNameInput.text : "Client";
                    P2PNetworkManager.Instance.JoinRoom(targetIp, targetPort, pName);
                }, 90f, 26f);
            }
        }

        #endregion

        #region UI Primitives

        static GameObject CreatePanel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            return go;
        }

        static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        TMP_Text CreateText(Transform parent, string name, string content, float fontSize, FontStyles style, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var txt = go.GetComponent<TextMeshProUGUI>();
            if (_serifFontAsset != null)
                txt.font = _serifFontAsset;
            txt.text = content;
            txt.fontSize = Mathf.RoundToInt(fontSize);
            txt.fontStyle = style;
            txt.color = color;
            txt.enableAutoSizing = false;
            txt.extraPadding = true;
            txt.alignment = TextAlignmentOptions.Left;
            return txt;
        }

        static void ApplyTextContrast(TMP_Text txt, float outlineDist = 1.6f)
        {
            var outline = txt.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.02f, 0.03f, 0.05f, 0.88f);
            outline.effectDistance = new Vector2(outlineDist, -outlineDist);

            var shadow = txt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.78f);
            shadow.effectDistance = new Vector2(0f, -2.5f);
        }

        Button CreateFramelessMenuButton(Transform parent, string label, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject($"Btn_{label}", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(260f, 38f);

            // Transparent hit area (no box or border)
            var hitImg = go.GetComponent<Image>();
            hitImg.color = new Color(1f, 1f, 1f, 0f);

            var txt = CreateText(go.transform, "Label", label, buttonFontSize, FontStyles.Normal, Color.white);
            txt.characterSpacing = 2f;
            txt.alignment = TextAlignmentOptions.Center;
            ApplyTextContrast(txt, 1.5f);
            StretchFull(txt.GetComponent<RectTransform>());

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = txt;
            var colors = btn.colors;
            colors.normalColor = buttonTextColor;
            colors.highlightedColor = buttonHoverColor;
            colors.selectedColor = buttonHoverColor;
            colors.pressedColor = new Color(0.72f, 0.78f, 0.86f, 1f);
            colors.fadeDuration = 0.12f;
            btn.colors = colors;
            btn.onClick.AddListener(onClick);

            return btn;
        }

        Button CreateMenuButton(Transform parent, string label, Color bgColor, UnityEngine.Events.UnityAction onClick, float width = 320f, float height = 46f)
        {
            var go = new GameObject($"Btn_{label}", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(width, height);

            var img = go.GetComponent<Image>();
            img.color = bgColor;

            var btn = go.GetComponent<Button>();
            var colors = btn.colors;
            colors.highlightedColor = bgColor * 1.2f;
            colors.pressedColor = bgColor * 0.8f;
            btn.colors = colors;
            btn.onClick.AddListener(onClick);

            var txt = CreateText(go.transform, "Label", label, 18, FontStyles.Bold, Color.white);
            txt.alignment = TextAlignmentOptions.Center;
            StretchFull(txt.GetComponent<RectTransform>());

            return btn;
        }

        static GameObject CreateRow(Transform parent, float height, float width = 440f)
        {
            var row = new GameObject("Row", typeof(RectTransform));
            row.transform.SetParent(parent, false);
            row.GetComponent<RectTransform>().sizeDelta = new Vector2(width, height);

            var hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            return row;
        }

        TMP_InputField CreateInputField(Transform parent, string placeholder, string initialValue, float width)
        {
            var go = new GameObject("InputField", typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
            go.transform.SetParent(parent, false);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(width, 34f);
            go.GetComponent<Image>().color = new Color(0.11f, 0.12f, 0.18f, 1f);

            var textArea = new GameObject("TextArea", typeof(RectTransform), typeof(RectMask2D));
            textArea.transform.SetParent(go.transform, false);
            var areaRt = textArea.GetComponent<RectTransform>();
            StretchFull(areaRt);
            areaRt.offsetMin = new Vector2(8f, 3f);
            areaRt.offsetMax = new Vector2(-8f, -3f);

            var ph = CreateText(textArea.transform, "Placeholder", placeholder, 15, FontStyles.Italic, new Color(0.55f, 0.6f, 0.7f));
            StretchFull(ph.GetComponent<RectTransform>());

            var textComp = CreateText(textArea.transform, "Text", initialValue, 15, FontStyles.Normal, Color.white);
            StretchFull(textComp.GetComponent<RectTransform>());

            var input = go.GetComponent<TMP_InputField>();
            input.textViewport = areaRt;
            input.textComponent = textComp;
            input.placeholder = ph;
            input.text = initialValue;
            return input;
        }

        static Slider CreateSlider(Transform parent, float min, float max, float initial, UnityEngine.Events.UnityAction<float> onChanged)
        {
            var go = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(190f, 20f);

            var bg = CreatePanel(go.transform, "Background", new Color(0.28f, 0.27f, 0.36f));
            StretchFull(bg.GetComponent<RectTransform>());

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(go.transform, false);
            StretchFull(fillArea.GetComponent<RectTransform>());

            var fill = CreatePanel(fillArea.transform, "Fill", new Color(0.75f, 0.85f, 1f));
            StretchFull(fill.GetComponent<RectTransform>());

            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(go.transform, false);
            StretchFull(handleArea.GetComponent<RectTransform>());

            var handle = CreatePanel(handleArea.transform, "Handle", new Color(0.86f, 0.22f, 0.20f));
            handle.GetComponent<RectTransform>().sizeDelta = new Vector2(16f, 24f);

            var slider = go.GetComponent<Slider>();
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handle.GetComponent<RectTransform>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = initial;
            slider.onValueChanged.AddListener(onChanged);
            return slider;
        }

        Toggle CreateToggleRow(Transform parent, string label, bool initial, UnityEngine.Events.UnityAction<bool> onChanged)
        {
            var row = CreateRow(parent, 38f, 440f);
            var txt = CreateText(row.transform, "Label", label, 18, FontStyles.Bold, Color.white);
            txt.GetComponent<RectTransform>().sizeDelta = new Vector2(200f, 34f);

            var go = new GameObject("Toggle", typeof(RectTransform), typeof(Toggle));
            go.transform.SetParent(row.transform, false);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(30f, 30f);

            var bg = CreatePanel(go.transform, "Background", new Color(0.11f, 0.12f, 0.18f));
            StretchFull(bg.GetComponent<RectTransform>());

            var check = CreatePanel(bg.transform, "Checkmark", new Color(0.18f, 0.62f, 0.28f));
            var checkRt = check.GetComponent<RectTransform>();
            StretchFull(checkRt);
            checkRt.offsetMin = new Vector2(5f, 5f);
            checkRt.offsetMax = new Vector2(-5f, -5f);

            var toggle = go.GetComponent<Toggle>();
            toggle.targetGraphic = bg.GetComponent<Image>();
            toggle.graphic = check.GetComponent<Image>();
            toggle.isOn = initial;
            toggle.onValueChanged.AddListener(onChanged);
            return toggle;
        }

        #endregion
    }
}
