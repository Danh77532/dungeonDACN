using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DungeonDACN.UI
{
    /// <summary>
    /// Shared Settings overlay used by both MainMenuUI and PauseMenuUI
    /// for adjusting audio volumes and rebinding keyboard controls.
    /// </summary>
    public class SettingsMenuUI : MonoBehaviour
    {
        public static SettingsMenuUI Instance { get; private set; }
        public bool IsOpen { get; private set; }
        int closedFrame = -1;
        public bool BlocksEscape => IsOpen || closedFrame == Time.frameCount;

        Action _onClosed;
        string _rebindingAction;
        GUIStyle _titleStyle, _labelStyle, _buttonStyle, _valueStyle;

        const float PanelW = 620f;
        const float PanelH = 540f;

        static readonly Color Backdrop = new Color(0.02f, 0.015f, 0.04f, 0.85f);
        static readonly Color PanelBg = new Color(0.11f, 0.08f, 0.12f, 0.98f);
        static readonly Color BorderCol = new Color(0.62f, 0.45f, 0.28f, 1f);
        static readonly Color TextCol = new Color(0.95f, 0.90f, 0.80f, 1f);
        static readonly Color AccentCol = new Color(0.92f, 0.72f, 0.34f, 1f);
        static readonly Color BtnBg = new Color(0.20f, 0.15f, 0.22f, 1f);
        static readonly Color BtnActive = new Color(0.45f, 0.25f, 0.16f, 1f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("SettingsMenuUI");
            go.AddComponent<SettingsMenuUI>();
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
            GameSettings.EnsureInitialized();
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void Open(Action onClosed = null)
        {
            _onClosed = onClosed;
            _rebindingAction = null;
            IsOpen = true;
            GameSettings.EnsureInitialized();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            closedFrame = Time.frameCount;
            _rebindingAction = null;
            var cb = _onClosed;
            _onClosed = null;
            cb?.Invoke();
        }

        void Update()
        {
            if (!IsOpen) return;
            var kb = Keyboard.current;
            if (kb == null) return;

            if (!string.IsNullOrEmpty(_rebindingAction))
            {
                if (kb.escapeKey.wasPressedThisFrame)
                {
                    _rebindingAction = null;
                    return;
                }

                foreach (var keyControl in kb.allKeys)
                {
                    if (keyControl != null && keyControl.wasPressedThisFrame)
                    {
                        var key = keyControl.keyCode;
                        if (key != Key.None)
                        {
                            GameSettings.SetKey(_rebindingAction, key);
                            _rebindingAction = null;
                            return;
                        }
                    }
                }
                return;
            }

            if (kb.escapeKey.wasPressedThisFrame)
                Close();
        }

        void EnsureStyles()
        {
            if (_titleStyle != null) return;
            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 26,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            _titleStyle.normal.textColor = AccentCol;

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 17,
                alignment = TextAnchor.MiddleLeft
            };
            _labelStyle.normal.textColor = TextCol;

            _valueStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleRight
            };
            _valueStyle.normal.textColor = AccentCol;

            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            _buttonStyle.normal.textColor = TextCol;
            _buttonStyle.hover.textColor = Color.white;
        }

        static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        static bool CustomButton(Rect r, string label, Color bg, GUIStyle style)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            Fill(r, BorderCol);
            Fill(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2), hover ? Color.Lerp(bg, Color.white, 0.14f) : bg);
            GUI.Label(r, label, style);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        void OnGUI()
        {
            if (!IsOpen) return;
            EnsureStyles();

            GUI.depth = -300;
            var oldMatrix = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            float viewW = Screen.width / Mathf.Max(0.01f, scale);
            float viewH = Screen.height / Mathf.Max(0.01f, scale);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));

            Fill(new Rect(0, 0, viewW, viewH), Backdrop);

            float x = (viewW - PanelW) * 0.5f;
            float y = (viewH - PanelH) * 0.5f;
            Rect panel = new Rect(x, y, PanelW, PanelH);
            Fill(panel, BorderCol);
            Fill(new Rect(x + 3, y + 3, PanelW - 6, PanelH - 6), PanelBg);

            GUI.Label(new Rect(x, y + 14, PanelW, 40), "CÀI ĐẶT", _titleStyle);

            float rowX = x + 36f;
            float rowW = PanelW - 72f;
            float curY = y + 68f;

            // Volume sliders
            GUI.Label(new Rect(rowX, curY, 210, 28), "Âm lượng tổng", _labelStyle);
            float master = GameSettings.MasterVolume;
            float newMaster = GUI.HorizontalSlider(new Rect(rowX + 215, curY + 8, rowW - 285, 20), master, 0f, 1f);
            if (Mathf.Abs(newMaster - master) > 0.001f)
                GameSettings.MasterVolume = newMaster;
            GUI.Label(new Rect(rowX + rowW - 62, curY, 62, 28), $"{Mathf.RoundToInt(newMaster * 100f)}%", _valueStyle);
            curY += 38f;

            GUI.Label(new Rect(rowX, curY, 210, 28), "Âm lượng nhạc nền", _labelStyle);
            float music = GameSettings.MusicVolume;
            float newMusic = GUI.HorizontalSlider(new Rect(rowX + 215, curY + 8, rowW - 285, 20), music, 0f, 1f);
            if (Mathf.Abs(newMusic - music) > 0.001f)
                GameSettings.MusicVolume = newMusic;
            GUI.Label(new Rect(rowX + rowW - 62, curY, 62, 28), $"{Mathf.RoundToInt(newMusic * 100f)}%", _valueStyle);
            curY += 44f;

            // Divider
            Fill(new Rect(rowX, curY, rowW, 1), new Color(BorderCol.r, BorderCol.g, BorderCol.b, 0.5f));
            curY += 12f;

            GUI.Label(new Rect(rowX, curY, rowW, 28), "Phím điều khiển (bấm để đổi phím, Esc để hủy)", _labelStyle);
            curY += 34f;

            for (int i = 0; i < GameSettings.ActionIds.Length; i++)
            {
                string id = GameSettings.ActionIds[i];
                bool waiting = _rebindingAction == id;

                GUI.Label(new Rect(rowX, curY, 280, 30), GameSettings.GetActionLabel(id), _labelStyle);
                string btnText = waiting ? "Nhấn phím bất kỳ..." : GameSettings.GetKeyDisplayName(GameSettings.GetKey(id));
                Rect btnRect = new Rect(rowX + rowW - 210, curY, 210, 30);
                if (CustomButton(btnRect, btnText, waiting ? BtnActive : BtnBg, _buttonStyle))
                    _rebindingAction = waiting ? null : id;

                curY += 34f;
            }

            // Footer buttons
            float footY = y + PanelH - 58f;
            if (CustomButton(new Rect(rowX, footY, 180, 40), "Mặc định", BtnBg, _buttonStyle))
            {
                _rebindingAction = null;
                GameSettings.ResetDefaults();
            }

            if (CustomButton(new Rect(rowX + rowW - 180, footY, 180, 40), "Đóng", BtnActive, _buttonStyle))
                Close();

            GUI.matrix = oldMatrix;
        }
    }
}
