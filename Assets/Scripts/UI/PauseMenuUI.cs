using DungeonDACN.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace DungeonDACN.UI
{
    // Bang tam dung cua hoc vien.
    public class PauseMenuUI : MonoBehaviour
    {
        public static PauseMenuUI Instance { get; private set; }
        public static bool StoryPaused { get; private set; }
        public static bool BlocksGameplay => StoryPaused ||
            GameManager.Instance?.IsPausedOrEnded == true || RealmSession.Instance?.IsPausedOrEnded == true ||
            SettingsMenuUI.Instance?.IsOpen == true || MainMenuUI.Instance?.IsOpen == true;

        [Header("Khung & Nut bam")]
        [SerializeField] Vector2 cardSize = new Vector2(432f, 572f);
        [SerializeField] Vector2 buttonSize = new Vector2(328f, 58f);
        [SerializeField] Color backdropColor = new Color(0.025f, 0.016f, 0.07f, 0.76f);

        [Header("Tieu de")]
        [SerializeField] string titleText = "TẠM DỪNG";
        [SerializeField] int titleFontSize = 33;
        [SerializeField] Color titleColor = AstralUI.Gold;

        [Header("Chu & Mau nhan nut")]
        [SerializeField] string resumeLabel = "Tiếp tục";
        [SerializeField] string resetLabel = "Chơi lại";
        [SerializeField] string settingsLabel = "Cài đặt";
        [SerializeField] string mainMenuLabel = "Về màn hình chính";
        [SerializeField] int buttonFontSize = 21;
        [SerializeField] Color resumeTextColor = AstralUI.Cream;
        [SerializeField] Color resetTextColor = AstralUI.Cream;
        [SerializeField] Color mainMenuTextColor = AstralUI.Cream;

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
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            gameObject.AddComponent<GraphicRaycaster>();

            // Dark translucent dungeon backdrop
            _rootPanel = new GameObject("PauseMenuRoot", typeof(RectTransform), typeof(Image));
            _rootPanel.transform.SetParent(transform, false);
            _backdropImg = _rootPanel.GetComponent<Image>();
            _backdropImg.color = backdropColor;
            StretchFull(_rootPanel.GetComponent<RectTransform>());

            var card = new GameObject("PauseCard", typeof(RectTransform), typeof(RawImage));
            card.transform.SetParent(_rootPanel.transform, false);
            _cardRt = card.GetComponent<RectTransform>();
            _cardRt.sizeDelta = cardSize;
            card.GetComponent<RawImage>().texture = AstralUI.Graphic("Pause");
            var shadow = card.AddComponent<Shadow>();
            shadow.effectColor = new Color(0,0,0,.6f);
            shadow.effectDistance = new Vector2(0,-6);

            _titleTxt = CreateText(_cardRt, "Title", titleText, titleFontSize, titleColor);
            _titleTxt.characterSpacing = 4f;
            _titleTxt.rectTransform.sizeDelta = new Vector2(cardSize.x - 60, 62);
            _titleTxt.rectTransform.anchoredPosition = new Vector2(0, 97);
            CreateButton("Continue", resumeLabel, 8, resumeTextColor, OnResumeClicked);
            CreateButton("Retry", resetLabel, -62, resetTextColor, OnResetClicked);
            CreateButton("Options", settingsLabel, -132, resetTextColor, OnSettingsClicked);
            CreateButton("Exit", mainMenuLabel, -202, mainMenuTextColor, OnMainMenuClicked);
        }

        void CreateButton(string art, string label, float y, Color ink, UnityEngine.Events.UnityAction click)
        {
            var go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(RawImage), typeof(Button));
            go.transform.SetParent(_cardRt, false);
            var image = go.GetComponent<RawImage>();
            image.texture = AstralUI.Graphic(art);
            image.rectTransform.sizeDelta = buttonSize;
            image.rectTransform.anchoredPosition = new Vector2(0, y);

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = image;
            var colors = btn.colors;
            colors.normalColor = new Color(.86f,.84f,.94f);
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(.68f,.61f,.76f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = .09f;
            btn.colors = colors;
            btn.onClick.AddListener(click);

            var txt = CreateText(go.transform, "Label", label, buttonFontSize, ink);
            txt.rectTransform.sizeDelta = new Vector2(buttonSize.x - 112, buttonSize.y - 6);
            txt.rectTransform.anchoredPosition = new Vector2(13, 1);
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
            txt.raycastTarget = false;
            txt.enableAutoSizing = true;
            txt.fontSizeMax = fontSize;
            txt.fontSizeMin = fontSize * .72f;
            txt.extraPadding = true;
            txt.alignment = TextAlignmentOptions.Center;
            return txt;
        }

    }
}
