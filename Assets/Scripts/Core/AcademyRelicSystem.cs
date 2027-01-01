using System;
using System.Collections.Generic;
using DungeonDACN.Inventory;
using DungeonDACN.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DungeonDACN.Core
{
    public enum RelicKind
    {
        ManaRegenBoost,    // +20% Mana regen per stack
        CooldownReduction, // -15% Spell cooldown per stack (capped at -60%)
        ExtraManaFlask     // +1 Max Mana Potion (+1 instant refill)
    }

    [Serializable]
    public class RelicSaveData
    {
        public int manaRegenStacks;
        public int cdrStacks;
        public int extraFlaskStacks;
        public int enemyBuffStacks;
    }

    /// <summary>
    /// Passive "Ấn Ký Học Viện" relic draft triggered when defeating a Boss.
    /// Every relic strengthens the player AND scales up enemies/bosses in subsequent rooms.
    /// </summary>
    public class AcademyRelicSystem : MonoBehaviour
    {
        public static AcademyRelicSystem Instance { get; private set; }
        public bool IsDraftOpen { get; private set; }

        public int ManaRegenStacks { get; private set; }
        public int CdrStacks { get; private set; }
        public int ExtraFlaskStacks { get; private set; }
        public int EnemyBuffStacks { get; private set; }

        public float ManaRegenMultiplier => 1f + ManaRegenStacks * 0.20f;
        public float CooldownMultiplier => Mathf.Max(0.40f, 1f - CdrStacks * 0.15f);
        public float EnemyHpMultiplier => 1f + EnemyBuffStacks * 0.15f;
        public float EnemyDamageMultiplier => 1f + EnemyBuffStacks * 0.12f;

        readonly HashSet<Health> _boundBosses = new();
        readonly HashSet<Health> _scaledEnemies = new();

        GUIStyle _titleStyle, _subStyle, _cardTitleStyle, _cardBodyStyle, _warnStyle, _btnStyle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("AcademyRelicSystem");
            go.AddComponent<AcademyRelicSystem>();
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
            _boundBosses.Clear();
            _scaledEnemies.Clear();
            if (IsDraftOpen) CloseDraft();
        }

        void Update()
        {
            // Periodically scale newly spawned enemies and hook Boss deaths
            if (EnemyBuffStacks > 0 || Time.frameCount % 30 == 0)
                ScanEnemies();
        }

        void ScanEnemies()
        {
            var creatures = FindObjectsByType<CreatureEnemy>();
            for (int i = 0; i < creatures.Length; i++)
            {
                var c = creatures[i];
                if (c == null) continue;
                var hp = c.GetComponent<Health>();
                if (hp == null) continue;

                // Apply balanced HP scaling once per spawned enemy / boss encounter tier
                if (_scaledEnemies.Add(hp) && hp.Current == hp.Max)
                {
                    if (c.Boss)
                    {
                        // Boss 1: ~450 HP, Boss 2: ~720 HP, Boss 3+: ~1080 HP * extra relic scaling
                        int bossTierBase = EnemyBuffStacks == 0 ? 450 : (EnemyBuffStacks == 1 ? 720 : Mathf.RoundToInt(1080 * (1f + (EnemyBuffStacks - 2) * 0.25f)));
                        hp.SetMaxHealth(bossTierBase, true);
                    }
                    else if (EnemyBuffStacks > 0)
                    {
                        int buffedHp = Mathf.RoundToInt(hp.Max * EnemyHpMultiplier);
                        hp.SetMaxHealth(buffedHp, true);
                    }
                }

                // Listen for Boss death to open 3-choice Relic Draft
                if (c.Boss && _boundBosses.Add(hp))
                {
                    var bossGo = c.gameObject;
                    hp.Died += () => OnBossDefeated(bossGo);
                }
            }
        }

        void OnBossDefeated(GameObject bossGo)
        {
            CombatFeelFX.Shake(0.35f, 0.35f);
            StartCoroutine(CoWaitBossDeathAndOpenDraft(bossGo));
        }

        System.Collections.IEnumerator CoWaitBossDeathAndOpenDraft(GameObject bossGo)
        {
            // Wait until the Boss finishes its death animation / disappears (max 2.0s safety timeout).
            float waited = 0f;
            while (bossGo != null && bossGo.activeInHierarchy && waited < 2.0f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            // Brief celebratory beat after the Boss fully disappears
            yield return new WaitForSecondsRealtime(0.45f);
            OpenDraft();
        }

        public void OpenDraft()
        {
            if (IsDraftOpen) return;
            IsDraftOpen = true;
            Time.timeScale = 0f;
            AudioManager.Instance?.PlaySfx("01_ui_confirm");
        }

        void CloseDraft()
        {
            IsDraftOpen = false;
            Time.timeScale = PauseMenuUI.BlocksGameplay ? 0f : 1f;
        }

        public void ChooseRelic(RelicKind kind)
        {
            switch (kind)
            {
                case RelicKind.ManaRegenBoost:
                    ManaRegenStacks++;
                    break;
                case RelicKind.CooldownReduction:
                    CdrStacks++;
                    break;
                case RelicKind.ExtraManaFlask:
                    ExtraFlaskStacks++;
                    PlayerSkillSystem.Instance?.AddBonusMaxManaPotion(1);
                    break;
            }

            // Trade-off: enemies and bosses grow stronger in subsequent encounters
            EnemyBuffStacks++;
            AudioManager.Instance?.PlaySfx("01_ui_confirm");
            CloseDraft();
            DungeonDACN.UI.GameplayNotice.Show($"Đã nhận Ấn Ký! Quái/Boss +{Mathf.RoundToInt((EnemyHpMultiplier - 1f) * 100f)}% HP, +{Mathf.RoundToInt((EnemyDamageMultiplier - 1f) * 100f)}% ST");
        }

        public void ResetAll()
        {
            ManaRegenStacks = 0;
            CdrStacks = 0;
            ExtraFlaskStacks = 0;
            EnemyBuffStacks = 0;
            _scaledEnemies.Clear();
            _boundBosses.Clear();
            if (IsDraftOpen) CloseDraft();
        }

        public string CaptureJson()
        {
            return JsonUtility.ToJson(new RelicSaveData
            {
                manaRegenStacks = ManaRegenStacks,
                cdrStacks = CdrStacks,
                extraFlaskStacks = ExtraFlaskStacks,
                enemyBuffStacks = EnemyBuffStacks
            });
        }

        public void RestoreJson(string json)
        {
            ResetAll();
            if (string.IsNullOrEmpty(json)) return;
            try
            {
                var d = JsonUtility.FromJson<RelicSaveData>(json);
                if (d == null) return;
                ManaRegenStacks = Mathf.Max(0, d.manaRegenStacks);
                CdrStacks = Mathf.Max(0, d.cdrStacks);
                ExtraFlaskStacks = Mathf.Max(0, d.extraFlaskStacks);
                EnemyBuffStacks = Mathf.Max(0, d.enemyBuffStacks);
            }
            catch { }
        }

        void EnsureStyles()
        {
            if (_titleStyle != null) return;
            _titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _titleStyle.normal.textColor = new Color(0.96f, 0.84f, 0.46f, 1f);

            _subStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.MiddleCenter };
            _subStyle.normal.textColor = new Color(0.86f, 0.82f, 0.78f, 1f);

            _cardTitleStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _cardTitleStyle.normal.textColor = new Color(0.98f, 0.94f, 0.84f, 1f);

            _cardBodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true, alignment = TextAnchor.MiddleCenter };
            _cardBodyStyle.normal.textColor = new Color(0.84f, 0.88f, 0.94f, 1f);

            _warnStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _warnStyle.normal.textColor = new Color(1f, 0.48f, 0.42f, 1f);

            _btnStyle = new GUIStyle(GUI.skin.button) { fontSize = 16, fontStyle = FontStyle.Bold };
            _btnStyle.normal.textColor = new Color(1f, 0.94f, 0.76f, 1f);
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
            if (!IsDraftOpen) return;

            AstralUI.Window("Market", -370, () =>
            {
                AstralUI.Text(new Rect(140, 26, 880, 46), "ẤN KÝ HỌC VIỆN", 36, AstralUI.Gold, bold: true, title: true);
                AstralUI.Text(new Rect(140, 72, 880, 26), "Chọn 1 bùa lợi thụ động để mang theo", 17, AstralUI.Cream, bold: true);
                AstralUI.Text(new Rect(140, 100, 880, 24),
                    "⚠ Đổi lại: Quái & Boss các màn sau tăng +15% Máu và +12% Sát thương",
                    15, new Color(1f, 0.48f, 0.42f, 1f), bold: true);

                DrawAstralCard(new Rect(64, 152, 316, 420), RelicKind.ManaRegenBoost,
                    "Suối Ma Lực",
                    $"+20% tốc độ hồi Mana tự nhiên\n\nHiện có: x{ManaRegenMultiplier:0.0}",
                    new Color(0.28f, 0.72f, 1f));

                DrawAstralCard(new Rect(422, 152, 316, 420), RelicKind.CooldownReduction,
                    "Đồng Hồ Cổ Tự",
                    $"-15% hồi chiêu tất cả kĩ năng phép\n\nHiện có: -{Mathf.RoundToInt((1f - CooldownMultiplier) * 100f)}%",
                    new Color(0.76f, 0.52f, 1f));

                DrawAstralCard(new Rect(780, 152, 316, 420), RelicKind.ExtraManaFlask,
                    "Bình Tinh Hoa",
                    $"+1 bình Mana tối đa\nvà hồi ngay +1 bình\n\nHiện có: +{ExtraFlaskStacks} bình",
                    new Color(0.32f, 0.92f, 0.65f));
            });
        }

        void DrawAstralCard(Rect r, RelicKind kind, string title, string body, Color accent)
        {
            bool hover = AstralUI.Over(r);
            AstralUI.ArtAt(r, "Tile");
            AstralUI.ArtAt(r, "Rim", Color.Lerp(accent, Color.white, hover ? 0.55f : 0f) * new Color(1f, 1f, 1f, hover ? 1f : 0.75f));

            Vector2 orbCenter = new Vector2(r.center.x, r.y + 116f);
            Color glowCol = accent;
            glowCol.a = hover ? 0.72f : 0.36f;
            AstralUI.ArtAt(AstralUI.Square(orbCenter, hover ? 176f : 156f), "Glow", glowCol);
            AstralUI.ArtAt(AstralUI.Square(orbCenter, 108f), "Socket", accent);
            AstralUI.ArtAt(AstralUI.Square(orbCenter, hover ? 68f : 58f), "Nova", Color.Lerp(accent, Color.white, 0.45f));

            AstralUI.Text(new Rect(r.x + 18, r.y + 196, r.width - 36, 40), title, 23, AstralUI.Gold, bold: true, title: true);
            AstralUI.Fill(new Rect(r.x + 48, r.y + 240, r.width - 96, 2), new Color(accent.r, accent.g, accent.b, 0.65f));
            AstralUI.Text(new Rect(r.x + 24, r.y + 250, r.width - 48, 96), body, 16, AstralUI.Cream, wrap: true);

            if (AstralUI.Action(new Rect(r.x + 44, r.yMax - 64, r.width - 88, 46), "Chọn"))
                ChooseRelic(kind);
        }
    }
}
