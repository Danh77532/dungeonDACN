using System;
using DungeonDACN.Inventory;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DungeonDACN.UI
{
    [Serializable]
    public class SaveSlotData
    {
        public bool hasData;
        public string sceneName;
        public string timestamp;
        public int skillPoints;
        public int gold;
        public int keys;
        public int hp;
        public int maxHp;
        public float mana;
        public float maxMana;
        public int manaPotions;
        public int maxManaPotions;
        public int floor;
        public string inventoryJson;
        public string skillsJson;
        public string relicsJson;
    }

    /// <summary>
    /// Shared 3-slot Save/Load manager and dark-fantasy IMGUI picker used by both
    /// Main Menu (Load) and Pause Menu (Save).
    /// </summary>
    public class SaveSlotUI : MonoBehaviour
    {
        public const int SlotCount = 3;
        const string SlotKeyPrefix = "Dungeon_SaveSlot_";
        const string AutoSaveKey = "Dungeon_AutoSave";

        public static SaveSlotUI Instance { get; private set; }
        public bool IsOpen { get; private set; }

        SaveSlotData _stageEntrySnapshot;
        bool _suppressQuitSave;

        bool _isSaveMode;
        Action _onClosed;
        Action<SaveSlotData> _onLoaded;
        string _feedback;
        float _feedbackUntil;

        GUIStyle _titleStyle, _slotTitleStyle, _slotMetaStyle, _btnStyle, _feedbackStyle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("SaveSlotUI");
            go.AddComponent<SaveSlotUI>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
                Instance = null;
            }
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            if (scene.name == MainMenuUI.MenuSceneName) return;
            _suppressQuitSave = false;
            CaptureStageEntrySnapshot(scene.name);
        }

        void OnApplicationQuit()
        {
            // When quitting mid-game, save the exact state captured when the player FIRST entered the current stage.
            if (_suppressQuitSave || _stageEntrySnapshot == null || !_stageEntrySnapshot.hasData) return;
            _stageEntrySnapshot.timestamp = DateTime.Now.ToString("dd/MM/yyyy  HH:mm");
            PlayerPrefs.SetString(AutoSaveKey, JsonUtility.ToJson(_stageEntrySnapshot));
            if (!string.IsNullOrEmpty(_stageEntrySnapshot.inventoryJson))
                PlayerPrefs.SetString("Dungeon_GridInventory_Save", _stageEntrySnapshot.inventoryJson);
            if (!string.IsNullOrEmpty(_stageEntrySnapshot.skillsJson))
                PlayerPrefs.SetString("Dungeon_PlayerSkills_Save", _stageEntrySnapshot.skillsJson);
            PlayerPrefs.Save();
        }

        public static void CaptureStageEntrySnapshot(string sceneName)
        {
            if (Instance == null || string.IsNullOrEmpty(sceneName) || sceneName == MainMenuUI.MenuSceneName) return;
            var snap = BuildSnapshot(sceneName);
            Instance._stageEntrySnapshot = snap;
            PlayerPrefs.SetString(AutoSaveKey, JsonUtility.ToJson(snap));
            PlayerPrefs.Save();
        }

        static SaveSlotData BuildSnapshot(string sceneName)
        {
            var inv = GridInventoryManager.Instance;
            var skills = PlayerSkillSystem.Instance;
            var relics = DungeonDACN.Core.AcademyRelicSystem.Instance;
            var player = GameObject.Find("Player");
            var wallet = player != null ? player.GetComponent<PlayerInventory>() : null;
            var hp = player != null ? player.GetComponent<Health>() : null;

            return new SaveSlotData
            {
                hasData = true,
                sceneName = sceneName,
                timestamp = DateTime.Now.ToString("dd/MM/yyyy  HH:mm"),
                skillPoints = skills != null ? skills.SkillPoints : 0,
                gold = wallet != null ? wallet.Coins : 0,
                keys = wallet != null ? wallet.Keys : 0,
                hp = hp != null ? hp.Current : 100,
                maxHp = hp != null ? hp.Max : 100,
                mana = skills != null ? skills.CurrentMana : 100f,
                maxMana = skills != null ? skills.MaxMana : 100f,
                manaPotions = skills != null ? skills.ManaPotions : 3,
                maxManaPotions = skills != null ? skills.MaxManaPotions : 3,
                floor = DungeonRun.Floor,
                inventoryJson = inv != null ? inv.Capture() : string.Empty,
                skillsJson = skills != null ? skills.CaptureJson() : string.Empty,
                relicsJson = relics != null ? relics.CaptureJson() : string.Empty
            };
        }

        public static SaveSlotData ReadAutoSave()
        {
            string json = PlayerPrefs.GetString(AutoSaveKey, string.Empty);
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                var data = JsonUtility.FromJson<SaveSlotData>(json);
                return data != null && data.hasData ? data : null;
            }
            catch { return null; }
        }

        /// <summary>
        /// Called on death when resetting to FirstRoom: deletes the active run/auto-save file
        /// while keeping manual save slots that the player explicitly saved.
        /// </summary>
        /// <summary>
        /// Resets current run progress for a brand-new Play session while keeping all manual save slots intact.
        /// </summary>
        public static void ResetRunForNewGame()
        {
            ClearRunSaveOnDeath();
            HubProgressionManager.RoomsSinceLastBoss = 0;
            HubProgressionManager.PendingBossRoom = false;
            DungeonDACN.Core.AcademyRelicSystem.Instance?.ResetAll();
            if (GridInventoryManager.Instance != null)
                GridInventoryManager.Instance.Restore(string.Empty);
            if (PlayerSkillSystem.Instance != null)
                PlayerSkillSystem.Instance.ResetForNewRun();
        }

        public static void ClearRunSaveOnDeath()
        {
            if (Instance != null)
            {
                Instance._stageEntrySnapshot = null;
                Instance._suppressQuitSave = true;
            }
            PlayerPrefs.DeleteKey(AutoSaveKey);
            PlayerPrefs.DeleteKey("Dungeon_GridInventory_Save");
            PlayerPrefs.DeleteKey("Dungeon_PlayerSkills_Save");
            PlayerPrefs.Save();
        }

        static string Key(int index) => SlotKeyPrefix + index;

        public static SaveSlotData ReadSlot(int index)
        {
            if (index < 0 || index >= SlotCount) return null;
            string json = PlayerPrefs.GetString(Key(index), string.Empty);
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                var data = JsonUtility.FromJson<SaveSlotData>(json);
                return data != null && data.hasData ? data : null;
            }
            catch { return null; }
        }

        public static bool HasAnySlot()
        {
            if (ReadAutoSave() != null) return true;
            for (int i = 0; i < SlotCount; i++)
                if (ReadSlot(i) != null) return true;
            return false;
        }

        public static SaveSlotData SaveToSlot(int index)
        {
            if (index < 0 || index >= SlotCount) return null;
            var data = BuildSnapshot(SceneManager.GetActiveScene().name);

            PlayerPrefs.SetString(Key(index), JsonUtility.ToJson(data));
            if (GridInventoryManager.Instance != null) GridInventoryManager.Instance.SaveToPrefs();
            if (PlayerSkillSystem.Instance != null) PlayerSkillSystem.Instance.SaveProgress();
            PlayerPrefs.Save();
            AudioManager.Instance?.PlaySfx("01_ui_confirm");
            return data;
        }

        public static bool LoadData(SaveSlotData loaded)
        {
            if (loaded == null) return false;

            if (!string.IsNullOrEmpty(loaded.inventoryJson) && GridInventoryManager.Instance != null)
                GridInventoryManager.Instance.Restore(loaded.inventoryJson);
            if (!string.IsNullOrEmpty(loaded.skillsJson) && PlayerSkillSystem.Instance != null)
                PlayerSkillSystem.Instance.RestoreJson(loaded.skillsJson);
            if (PlayerSkillSystem.Instance != null && loaded.maxMana > 0f)
                PlayerSkillSystem.Instance.RestoreRuntimeVitals(loaded.mana, loaded.maxMana, loaded.manaPotions, loaded.maxManaPotions);
            if (!string.IsNullOrEmpty(loaded.relicsJson) && DungeonDACN.Core.AcademyRelicSystem.Instance != null)
                DungeonDACN.Core.AcademyRelicSystem.Instance.RestoreJson(loaded.relicsJson);

            AudioManager.Instance?.PlaySfx("01_ui_confirm");

            string targetScene = string.IsNullOrEmpty(loaded.sceneName) || loaded.sceneName == MainMenuUI.MenuSceneName
                ? MainMenuManager.FirstRoom
                : loaded.sceneName;

            var snap = loaded;
            SceneFader.LoadScene(targetScene, 0.35f, () =>
            {
                var p = GameObject.Find("Player");
                if (p != null)
                {
                    if (p.TryGetComponent(out PlayerInventory wallet))
                        wallet.RestoreWallet(snap.keys, snap.gold);
                    if (p.TryGetComponent(out Health hp) && snap.maxHp > 0)
                        hp.RestoreVitals(Mathf.Max(1, snap.hp), snap.maxHp);
                }
            });
            return true;
        }

        public static bool LoadFromSlot(int index, out SaveSlotData loaded)
        {
            loaded = ReadSlot(index);
            return LoadData(loaded);
        }

        public static void OpenSave(Action onClosed = null)
        {
            EnsureInstance();
            Instance._isSaveMode = true;
            Instance._onClosed = onClosed;
            Instance._onLoaded = null;
            Instance._feedback = string.Empty;
            Instance.IsOpen = true;
        }

        public static void OpenLoad(Action<SaveSlotData> onLoaded = null, Action onClosed = null)
        {
            EnsureInstance();
            Instance._isSaveMode = false;
            Instance._onLoaded = onLoaded;
            Instance._onClosed = onClosed;
            Instance._feedback = string.Empty;
            Instance.IsOpen = true;
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            var cb = _onClosed;
            _onClosed = null;
            cb?.Invoke();
        }

        static void EnsureInstance()
        {
            if (Instance != null) return;
            var go = new GameObject("SaveSlotUI");
            go.AddComponent<SaveSlotUI>();
        }

        void EnsureStyles()
        {
            if (_titleStyle != null) return;
            _titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _titleStyle.normal.textColor = new Color(0.95f, 0.84f, 0.56f, 1f);

            _slotTitleStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            _slotTitleStyle.normal.textColor = new Color(0.96f, 0.92f, 0.82f, 1f);

            _slotMetaStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.MiddleLeft };
            _slotMetaStyle.normal.textColor = new Color(0.76f, 0.72f, 0.68f, 1f);

            _btnStyle = new GUIStyle(GUI.skin.button) { fontSize = 15, fontStyle = FontStyle.Bold };
            _btnStyle.normal.textColor = new Color(0.98f, 0.92f, 0.76f, 1f);

            _feedbackStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _feedbackStyle.normal.textColor = new Color(0.45f, 0.95f, 0.58f, 1f);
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
            if (!IsOpen) return;
            GUI.depth = -200;
            EnsureStyles();

            // Dim backdrop
            Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0.02f, 0.01f, 0.04f, 0.78f));

            var autoData = !_isSaveMode ? ReadAutoSave() : null;
            float w = Mathf.Min(560f, Screen.width - 40f);
            float h = autoData != null ? 496f : 410f;
            float x = (Screen.width - w) * 0.5f;
            float y = (Screen.height - h) * 0.5f;

            // Shadow + ornate brass gothic frame
            Fill(new Rect(x + 8, y + 8, w, h), new Color(0f, 0f, 0f, 0.55f));
            Fill(new Rect(x, y, w, h), new Color(0.68f, 0.54f, 0.28f, 1f));
            Fill(new Rect(x + 3, y + 3, w - 6, h - 6), new Color(0.09f, 0.07f, 0.12f, 0.98f));
            Fill(new Rect(x + 7, y + 7, w - 14, h - 14), new Color(0.28f, 0.21f, 0.14f, 0.95f));
            Fill(new Rect(x + 9, y + 9, w - 18, h - 18), new Color(0.08f, 0.06f, 0.10f, 0.98f));

            // Header
            GUI.Label(new Rect(x + 20, y + 18, w - 40, 38), _isSaveMode ? "CHỌN Ô LƯU (SAVE)" : "CHỌN Ô TẢI (LOAD)", _titleStyle);
            Fill(new Rect(x + 28, y + 60, w - 56, 2), new Color(0.68f, 0.54f, 0.28f, 0.65f));

            float slotY = y + 78f;
            float slotH = 74f;
            float gap = 12f;

            // Auto-save row (stage entry checkpoint) when loading
            if (autoData != null)
            {
                Rect ar = new Rect(x + 26, slotY, w - 52, slotH);
                bool aHover = ar.Contains(Event.current.mousePosition);
                Fill(ar, aHover ? new Color(0.45f, 0.92f, 0.65f, 1f) : new Color(0.28f, 0.65f, 0.46f, 1f));
                Fill(new Rect(ar.x + 2, ar.y + 2, ar.width - 4, ar.height - 4), aHover ? new Color(0.14f, 0.22f, 0.18f, 0.98f) : new Color(0.10f, 0.15f, 0.13f, 0.96f));
                GUI.Label(new Rect(ar.x + 18, ar.y + 10, ar.width - 140, 26), "Tự động (Đầu màn)", _slotTitleStyle);
                GUI.Label(new Rect(ar.x + 18, ar.y + 38, ar.width - 140, 24), autoData.timestamp, _slotMetaStyle);
                if (GUI.Button(new Rect(ar.xMax - 112, ar.y + 18, 96, 38), "Tải", _btnStyle))
                {
                    if (LoadData(autoData))
                    {
                        IsOpen = false;
                        _onLoaded?.Invoke(autoData);
                    }
                }
                slotY += slotH + gap;
            }

            for (int i = 0; i < SlotCount; i++)
            {
                Rect sr = new Rect(x + 26, slotY + i * (slotH + gap), w - 52, slotH);
                var data = ReadSlot(i);
                bool canClick = _isSaveMode || data != null;
                bool hovered = canClick && sr.Contains(Event.current.mousePosition);

                Color border = data != null
                    ? (hovered ? new Color(0.95f, 0.78f, 0.36f, 1f) : new Color(0.58f, 0.46f, 0.24f, 1f))
                    : (hovered ? new Color(0.75f, 0.64f, 0.40f, 1f) : new Color(0.32f, 0.28f, 0.34f, 0.9f));

                Color bg = hovered
                    ? new Color(0.18f, 0.14f, 0.22f, 0.98f)
                    : (canClick ? new Color(0.13f, 0.10f, 0.16f, 0.96f) : new Color(0.08f, 0.07f, 0.10f, 0.85f));

                Fill(sr, border);
                Fill(new Rect(sr.x + 2, sr.y + 2, sr.width - 4, sr.height - 4), bg);

                GUI.Label(new Rect(sr.x + 18, sr.y + 10, sr.width - 140, 26), $"Ô Lưu {i + 1}", _slotTitleStyle);
                string meta = data != null ? data.timestamp : "Trống";
                GUI.Label(new Rect(sr.x + 18, sr.y + 38, sr.width - 140, 24), meta, _slotMetaStyle);

                Rect actRect = new Rect(sr.xMax - 112, sr.y + 18, 96, 38);
                GUI.enabled = canClick;
                if (GUI.Button(actRect, _isSaveMode ? (data != null ? "Ghi đè" : "Lưu") : "Tải", _btnStyle))
                {
                    if (_isSaveMode)
                    {
                        SaveToSlot(i);
                        _feedback = $"Đã lưu vào Ô {i + 1}!";
                        _feedbackUntil = Time.unscaledTime + 1.6f;
                    }
                    else
                    {
                        if (LoadFromSlot(i, out var loaded))
                        {
                            IsOpen = false;
                            _onLoaded?.Invoke(loaded);
                        }
                    }
                }
                GUI.enabled = true;
            }

            if (!string.IsNullOrEmpty(_feedback) && Time.unscaledTime < _feedbackUntil)
                GUI.Label(new Rect(x + 20, y + h - 84, w - 40, 26), _feedback, _feedbackStyle);

            // Close button
            if (GUI.Button(new Rect(x + (w - 140f) * 0.5f, y + h - 50f, 140f, 34f), "Đóng", _btnStyle))
                Close();
        }
    }
}
