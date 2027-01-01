using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DungeonDACN.Inventory
{
    public enum SpellElement
    {
        Water,
        Lightning,
        Nature,
        Light,
        Frost,
        Fire
    }

    public enum SpellAnimMode
    {
        Projectile,     // Fires from staff tip -> target (Cầu Lửa, Sóng Nước, Mảnh Băng, Trăng Lưỡi Liềm)
        InstantTarget,  // Stationary full-frame VFX anchored at target (Tia Chớp, Tia Quang Minh, Bão Sấm Sét, Thiên Thạch Lửa)
        GroundErupt     // Stationary full-frame VFX anchored on the ground in front of player (Gai Sinh Linh)
    }

    [Serializable]
    public class SpellDefinition
    {
        public string Id;
        public string Name;
        public string Description;
        public SpellElement Element;
        public Color Color;
        public int UnlockCost = 1;
        public int Damage = 16;
        public int ManaCost = 14;
        public float Cooldown = 1.6f;
        public float ProjectileSpeed = 13f;
        public int ProjectileCount = 1;
        public float SpreadAngle = 0f;
        public float ProjectileScale = 1f;
        public int PierceCount = 0;
        public string SfxResourcePath;
        public string VfxResourcePath;
        public SpellAnimMode AnimMode = SpellAnimMode.Projectile;
        public float AnimFps = 12f;
        public float SpinRadPerSec = 0f;
        public float HitRadius = 1.8f;
    }

    /// <summary>
    /// Manages player magic skills (spells):
    /// - Skill Points (purchased with gold at the Owl Shop in Rest Room)
    /// - Unlocking spells in the Inventory's "Kĩ năng" tab
    /// - Equipping up to 3 active spells displayed at the bottom-left HUD (keys 1 / 2 / 3)
    /// - Spawning real elemental magic projectiles during gameplay
    /// </summary>
    public class PlayerSkillSystem : MonoBehaviour
    {
        public static PlayerSkillSystem Instance { get; private set; }

        public const int EquippedSlotsCount = 3;
        public const int SkillPointGoldCost = 25;
        const string SaveKey = "Dungeon_PlayerSkills_Save";

        public readonly List<SpellDefinition> Catalog = new();
        public readonly HashSet<string> UnlockedIds = new();
        public readonly string[] EquippedIds = new string[EquippedSlotsCount];
        public readonly float[] SlotCooldownEnd = new float[EquippedSlotsCount];
        readonly bool[] _wasOnCooldown = new bool[EquippedSlotsCount];
        readonly float[] _readyFlashUntil = new float[EquippedSlotsCount];

        public int SkillPoints { get; private set; } = 1;
        public float MaxMana { get; private set; } = 100f;
        public float CurrentMana { get; private set; } = 100f;
        public float ManaRegenPerSec = 1.5f; // Very slow natural regen so Mana Potions matter

        // Mana flasks toggled with Tab between Health Flasks (Red) and Mana Flasks (Blue)
        public int ManaPotions { get; private set; } = 3;
        public int MaxManaPotions { get; private set; } = 3;
        public float ManaPotionRestore = 55f;
        public bool UsingManaFlask { get; private set; }

        readonly Dictionary<string, Texture2D> _icons = new();
        readonly Dictionary<string, AudioClip> _spellClips = new();
        AudioSource _fallbackAudio;
        GUIStyle _keyStyle, _cdStyle, _tipTitleStyle, _tipBodyStyle;

        public event Action SkillsChanged;

        [Serializable]
        class SkillSaveData
        {
            public int skillPoints;
            public string[] unlocked;
            public string[] equipped;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("PlayerSkillSystem");
            go.AddComponent<PlayerSkillSystem>();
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

            BuildCatalog();
            LoadProgress();
            PreloadSpellAudio();
        }

        void PreloadSpellAudio()
        {
            for (int i = 0; i < Catalog.Count; i++)
            {
                var spell = Catalog[i];
                if (spell == null || string.IsNullOrEmpty(spell.SfxResourcePath)) continue;
                var clip = Resources.Load<AudioClip>(spell.SfxResourcePath);
                if (clip == null) continue;
                if (clip.loadState == AudioDataLoadState.Unloaded)
                    clip.LoadAudioData();
                _spellClips[spell.Id] = TrimLeadingSilence(clip);
            }
        }

        static AudioClip TrimLeadingSilence(AudioClip src, float threshold = 0.018f)
        {
            if (src == null || src.loadState != AudioDataLoadState.Loaded) return src;
            int channels = src.channels;
            int samples = src.samples;
            if (samples <= 0 || channels <= 0) return src;

            var data = new float[samples * channels];
            if (!src.GetData(data, 0)) return src;

            int firstLoudSample = 0;
            int maxTrimSamples = Mathf.Min(samples - 1, Mathf.RoundToInt(src.frequency * 0.45f));
            bool found = false;
            for (int s = 0; s < maxTrimSamples; s++)
            {
                int baseIdx = s * channels;
                for (int c = 0; c < channels; c++)
                {
                    if (Mathf.Abs(data[baseIdx + c]) >= threshold)
                    {
                        firstLoudSample = Mathf.Max(0, s - Mathf.RoundToInt(src.frequency * 0.005f));
                        found = true;
                        break;
                    }
                }
                if (found) break;
            }

            if (firstLoudSample <= Mathf.RoundToInt(src.frequency * 0.01f))
                return src;

            int newSamples = samples - firstLoudSample;
            if (newSamples <= 0) return src;
            var trimmed = new float[newSamples * channels];
            Array.Copy(data, firstLoudSample * channels, trimmed, 0, trimmed.Length);
            var outClip = AudioClip.Create(src.name + "_trimmed", newSamples, channels, src.frequency, false);
            outClip.SetData(trimmed, 0);
            return outClip;
        }

        public string CaptureJson()
        {
            var data = new SkillSaveData
            {
                skillPoints = SkillPoints,
                unlocked = new List<string>(UnlockedIds).ToArray(),
                equipped = (string[])EquippedIds.Clone()
            };
            return JsonUtility.ToJson(data);
        }

        public void RestoreJson(string json)
        {
            UnlockedIds.Clear();
            for (int i = 0; i < EquippedSlotsCount; i++) EquippedIds[i] = null;

            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    var data = JsonUtility.FromJson<SkillSaveData>(json);
                    if (data != null)
                    {
                        SkillPoints = Mathf.Max(0, data.skillPoints);
                        if (data.unlocked != null)
                        {
                            foreach (var id in data.unlocked)
                                if (!string.IsNullOrEmpty(id)) UnlockedIds.Add(id);
                        }
                        if (data.equipped != null)
                        {
                            for (int i = 0; i < Mathf.Min(EquippedSlotsCount, data.equipped.Length); i++)
                                EquippedIds[i] = data.equipped[i];
                        }
                    }
                }
                catch { }
            }

            if (UnlockedIds.Count == 0)
            {
                SkillPoints = Mathf.Max(1, SkillPoints);
                UnlockedIds.Add("fire_bolt");
                EquippedIds[0] = "fire_bolt";
            }
            SaveProgress();
            SkillsChanged?.Invoke();
        }

        public void ResetForNewRun()
        {
            SkillPoints = 1;
            CurrentMana = MaxMana;
            ManaPotions = MaxManaPotions;
            UsingManaFlask = false;
            UnlockedIds.Clear();
            UnlockedIds.Add("fire_bolt");
            for (int i = 0; i < EquippedSlotsCount; i++)
            {
                EquippedIds[i] = i == 0 ? "fire_bolt" : null;
                SlotCooldownEnd[i] = 0f;
            }
            PlayerPrefs.DeleteKey(SaveKey);
            SkillsChanged?.Invoke();
        }

        public void SaveProgress()
        {
            PlayerPrefs.SetString(SaveKey, CaptureJson());
            PlayerPrefs.Save();
        }

        public void LoadProgress()
        {
            UnlockedIds.Clear();
            for (int i = 0; i < EquippedSlotsCount; i++) EquippedIds[i] = null;

            string json = PlayerPrefs.GetString(SaveKey, string.Empty);
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    var data = JsonUtility.FromJson<SkillSaveData>(json);
                    if (data != null)
                    {
                        SkillPoints = Mathf.Max(0, data.skillPoints);
                        if (data.unlocked != null)
                        {
                            foreach (var id in data.unlocked)
                                if (!string.IsNullOrEmpty(id)) UnlockedIds.Add(id);
                        }
                        if (data.equipped != null)
                        {
                            for (int i = 0; i < Mathf.Min(EquippedSlotsCount, data.equipped.Length); i++)
                                EquippedIds[i] = data.equipped[i];
                        }
                    }
                }
                catch { }
            }

            if (UnlockedIds.Count == 0)
            {
                SkillPoints = Mathf.Max(1, SkillPoints);
                UnlockedIds.Add("fire_bolt");
                EquippedIds[0] = "fire_bolt";
            }
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void BuildCatalog()
        {
            Catalog.Clear();
            Catalog.Add(new SpellDefinition
            {
                Id = "fire_bolt", Name = "Cầu Lửa", Element = SpellElement.Fire,
                Color = new Color(1.00f, 0.45f, 0.18f), UnlockCost = 1,
                Damage = 16, ManaCost = 12, Cooldown = 1.2f, ProjectileSpeed = 12f, ProjectileCount = 1,
                AnimMode = SpellAnimMode.InstantTarget, AnimFps = 7f, ProjectileScale = 1.0f, HitRadius = 1.6f,
                SfxResourcePath = "Spells/Audio/01_cau_lua",
                VfxResourcePath = "Spells/VFXFrames/01_cau_lua",
                Description = "Bắn ra một quả cầu lửa gây sát thương thiêu đốt."
            });
            Catalog.Add(new SpellDefinition
            {
                Id = "water_wave", Name = "Sóng Nước", Element = SpellElement.Water,
                Color = new Color(0.24f, 0.68f, 1.00f), UnlockCost = 1,
                Damage = 18, ManaCost = 15, Cooldown = 1.8f, ProjectileSpeed = 10f, ProjectileCount = 1, ProjectileScale = 1.0f, PierceCount = 2,
                AnimMode = SpellAnimMode.InstantTarget, AnimFps = 6.5f, HitRadius = 1.8f,
                SfxResourcePath = "Spells/Audio/02_song_nuoc",
                VfxResourcePath = "Spells/VFXFrames/02_song_nuoc",
                Description = "Phóng làn sóng nước xuyên qua tối đa 2 mục tiêu."
            });
            Catalog.Add(new SpellDefinition
            {
                Id = "spark_arc", Name = "Tia Chớp", Element = SpellElement.Lightning,
                Color = new Color(0.96f, 0.88f, 0.28f), UnlockCost = 1,
                Damage = 15, ManaCost = 14, Cooldown = 1.3f, ProjectileSpeed = 45f, ProjectileCount = 1,
                AnimMode = SpellAnimMode.InstantTarget, AnimFps = 9f, ProjectileScale = 1.0f, HitRadius = 2.0f,
                SfxResourcePath = "Spells/Audio/03_tia_chop",
                VfxResourcePath = "Spells/VFXFrames/03_tia_chop",
                Description = "Tia sét cực nhanh khó né tránh."
            });
            Catalog.Add(new SpellDefinition
            {
                Id = "frost_shards", Name = "Mảnh Băng", Element = SpellElement.Frost,
                Color = new Color(0.58f, 0.90f, 1.00f), UnlockCost = 2,
                Damage = 24, ManaCost = 24, Cooldown = 2.2f, ProjectileSpeed = 15f, ProjectileCount = 1,
                AnimMode = SpellAnimMode.InstantTarget, AnimFps = 7f, SpinRadPerSec = 0f, ProjectileScale = 1.0f, HitRadius = 1.8f,
                SfxResourcePath = "Spells/Audio/04_manh_bang",
                VfxResourcePath = "Spells/VFXFrames/04_manh_bang",
                Description = "Bắn loạt mảnh băng sắc nhọn xuyên thẳng vào mục tiêu."
            });
            Catalog.Add(new SpellDefinition
            {
                Id = "thorn_volley", Name = "Gai Sinh Linh", Element = SpellElement.Nature,
                Color = new Color(0.32f, 0.90f, 0.44f), UnlockCost = 2,
                Damage = 22, ManaCost = 22, Cooldown = 2.4f, ProjectileSpeed = 9f, ProjectileCount = 1,
                AnimMode = SpellAnimMode.GroundErupt, AnimFps = 6.5f, ProjectileScale = 1.0f, HitRadius = 2.2f,
                SfxResourcePath = "Spells/Audio/05_gai_sinh_linh",
                VfxResourcePath = "Spells/VFXFrames/05_gai_sinh_linh",
                Description = "Gai độc thiên nhiên trồi lên từ mặt đất tấn công kẻ địch."
            });
            Catalog.Add(new SpellDefinition
            {
                Id = "sun_beam", Name = "Tia Quang Minh", Element = SpellElement.Light,
                Color = new Color(1.00f, 0.95f, 0.56f), UnlockCost = 2,
                Damage = 30, ManaCost = 28, Cooldown = 2.8f, ProjectileSpeed = 7f, ProjectileCount = 1, ProjectileScale = 1.0f, PierceCount = 3,
                AnimMode = SpellAnimMode.InstantTarget, AnimFps = 6.5f, HitRadius = 2.4f,
                SfxResourcePath = "Spells/Audio/06_tia_quang_minh",
                VfxResourcePath = "Spells/VFXFrames/06_tia_quang_minh",
                Description = "Phóng tia sáng thần thánh xuyên thấu nhiều kẻ địch."
            });
            Catalog.Add(new SpellDefinition
            {
                Id = "storm_barrage", Name = "Bão Sấm Sét", Element = SpellElement.Lightning,
                Color = new Color(0.76f, 0.50f, 1.00f), UnlockCost = 3,
                Damage = 36, ManaCost = 36, Cooldown = 3.5f, ProjectileSpeed = 13f, ProjectileCount = 1,
                AnimMode = SpellAnimMode.InstantTarget, AnimFps = 7f, ProjectileScale = 1.0f, HitRadius = 2.8f,
                SfxResourcePath = "Spells/Audio/07_bao_sam_set",
                VfxResourcePath = "Spells/VFXFrames/07_bao_sam_set",
                Description = "Triệu hồi bão sấm sét giáng xuống mục tiêu."
            });
            Catalog.Add(new SpellDefinition
            {
                Id = "lunar_crescent", Name = "Trăng Lưỡi Liềm", Element = SpellElement.Frost,
                Color = new Color(0.72f, 0.84f, 1.00f), UnlockCost = 3,
                Damage = 42, ManaCost = 40, Cooldown = 3.8f, ProjectileSpeed = 16f, ProjectileCount = 1, ProjectileScale = 1.0f, PierceCount = 5,
                AnimMode = SpellAnimMode.InstantTarget, AnimFps = 6.5f, SpinRadPerSec = 0f, HitRadius = 2.0f,
                SfxResourcePath = "Spells/Audio/08_trang_luoi_liem",
                VfxResourcePath = "Spells/VFXFrames/08_trang_luoi_liem",
                Description = "Chém làn sóng ánh trăng khổng lồ xuyên tất cả."
            });
            Catalog.Add(new SpellDefinition
            {
                Id = "meteor_core", Name = "Thiên Thạch Lửa", Element = SpellElement.Fire,
                Color = new Color(1.00f, 0.30f, 0.16f), UnlockCost = 4,
                Damage = 54, ManaCost = 48, Cooldown = 4.5f, ProjectileSpeed = 12f, ProjectileCount = 1, ProjectileScale = 1.0f, PierceCount = 1,
                AnimMode = SpellAnimMode.InstantTarget, AnimFps = 6f, HitRadius = 3.0f,
                SfxResourcePath = "Spells/Audio/09_thien_thach_lua",
                VfxResourcePath = "Spells/VFXFrames/09_thien_thach_lua",
                Description = "Triệu hồi thiên thạch lửa rơi từ trên trời hủy diệt mục tiêu."
            });
        }

        public SpellDefinition GetById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < Catalog.Count; i++)
                if (Catalog[i].Id == id) return Catalog[i];
            return null;
        }

        public bool IsUnlocked(string id) => !string.IsNullOrEmpty(id) && UnlockedIds.Contains(id);

        public void AddSkillPoints(int amount)
        {
            if (amount <= 0) return;
            SkillPoints += amount;
            SaveProgress();
            SkillsChanged?.Invoke();
        }

        public bool TryUnlockSkill(string id, out string message)
        {
            var spell = GetById(id);
            if (spell == null) { message = "Không tìm thấy kĩ năng."; return false; }
            if (UnlockedIds.Contains(id)) { message = "Đã học kĩ năng này rồi."; return false; }
            if (SkillPoints < spell.UnlockCost) { message = $"Cần {spell.UnlockCost} điểm kĩ năng."; return false; }

            SkillPoints -= spell.UnlockCost;
            UnlockedIds.Add(id);
            SaveProgress();
            SkillsChanged?.Invoke();
            AudioManager.Instance?.PlaySfx("01_ui_confirm");
            message = $"Đã học {spell.Name}!";
            return true;
        }

        public bool EquipSkill(int slotIndex, string id)
        {
            if (slotIndex < 0 || slotIndex >= EquippedSlotsCount) return false;
            if (!IsUnlocked(id)) return false;

            // Swap if already equipped in another slot
            for (int i = 0; i < EquippedSlotsCount; i++)
            {
                if (i != slotIndex && EquippedIds[i] == id)
                {
                    EquippedIds[i] = EquippedIds[slotIndex];
                    break;
                }
            }
            EquippedIds[slotIndex] = id;
            SaveProgress();
            SkillsChanged?.Invoke();
            AudioManager.Instance?.PlaySfx("01_ui_confirm");
            return true;
        }

        public void UnequipSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= EquippedSlotsCount) return;
            EquippedIds[slotIndex] = null;
            SaveProgress();
            SkillsChanged?.Invoke();
        }

        public Texture2D GetIcon(SpellDefinition spell)
        {
            if (spell == null) return null;
            if (_icons.TryGetValue(spell.Id, out var cached) && cached != null)
                return cached;

            const int s = 28;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var clear = new Color32(0, 0, 0, 0);
            var col = spell.Color;
            var dark = new Color(col.r * 0.28f, col.g * 0.28f, col.b * 0.28f, 1f);
            var bright = Color.Lerp(col, Color.white, 0.65f);

            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                    tex.SetPixel(x, y, clear);

            int cx = s / 2, cy = s / 2;
            for (int y = 2; y < s - 2; y++)
            {
                for (int x = 2; x < s - 2; x++)
                {
                    int dx = x - cx, dy = y - cy;
                    int adx = Mathf.Abs(dx), ady = Mathf.Abs(dy);
                    bool draw = false;
                    bool hi = false;
                    bool edge = false;

                    switch (spell.Element)
                    {
                        case SpellElement.Fire:
                            int r2 = dx * dx + dy * dy;
                            draw = r2 <= 88 || (dy > 0 && adx + dy <= 11);
                            hi = r2 <= 20;
                            edge = r2 > 68;
                            break;
                        case SpellElement.Water:
                            draw = dx * dx + dy * dy <= 90 && !(dx > 2 && dy > 2 && dx * dx + dy * dy < 36);
                            hi = dx < -1 && dy > 1 && dx * dx + dy * dy < 40;
                            edge = dx * dx + dy * dy > 70;
                            break;
                        case SpellElement.Lightning:
                            draw = (Mathf.Abs(dx + dy * 0.55f) <= 3 && ady <= 10) || (Mathf.Abs(dy) <= 1 && adx <= 5);
                            hi = Mathf.Abs(dx + dy * 0.55f) <= 1;
                            edge = Mathf.Abs(dx + dy * 0.55f) >= 2.5f;
                            break;
                        case SpellElement.Frost:
                            draw = (adx <= 1 && ady <= 10) || (ady <= 1 && adx <= 10) || (Mathf.Abs(adx - ady) <= 1 && adx <= 7);
                            hi = adx + ady <= 3;
                            edge = adx + ady >= 9;
                            break;
                        case SpellElement.Nature:
                            draw = (adx + ady <= 9) || (adx <= 1 && dy < 0 && ady <= 11);
                            hi = adx <= 2 && ady <= 3;
                            edge = adx + ady >= 8;
                            break;
                        case SpellElement.Light:
                            draw = (adx <= 1 && ady <= 11) || (ady <= 1 && adx <= 11) || (adx + ady <= 6);
                            hi = adx + ady <= 3;
                            edge = adx == 1 || ady == 1;
                            break;
                    }

                    if (draw)
                        tex.SetPixel(x, y, hi ? bright : edge ? dark : col);
                }
            }
            tex.Apply();
            _icons[spell.Id] = tex;
            return tex;
        }

        void Update()
        {
            // Regenerate mana smoothly (boosted by "Ấn Ký Học Viện" relics)
            if (CurrentMana < MaxMana)
            {
                float regenMult = DungeonDACN.Core.AcademyRelicSystem.Instance != null
                    ? DungeonDACN.Core.AcademyRelicSystem.Instance.ManaRegenMultiplier
                    : 1f;
                CurrentMana = Mathf.Min(MaxMana, CurrentMana + ManaRegenPerSec * regenMult * Time.deltaTime);
            }

            // Detect cooldown completion to trigger ready flash
            for (int i = 0; i < EquippedSlotsCount; i++)
            {
                bool onCd = Time.time < SlotCooldownEnd[i];
                if (_wasOnCooldown[i] && !onCd)
                    _readyFlashUntil[i] = Time.unscaledTime + 0.45f;
                _wasOnCooldown[i] = onCd;
            }

            if (GridInventoryUI.BlocksInput) return;
            if (DungeonDACN.UI.MainMenuUI.Instance?.IsOpen == true) return;
            if (DungeonDACN.UI.PauseMenuUI.BlocksGameplay) return;
            if (DungeonDACN.Level.RestRoomShopUI.Instance?.IsOpen == true) return;
            if (DungeonDACN.Level.ItemCraftBookUI.Instance?.IsOpen == true) return;

            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.tabKey.wasPressedThisFrame)
            {
                UsingManaFlask = !UsingManaFlask;
                AudioManager.Instance?.PlaySfx("01_ui_confirm");
                DungeonDACN.UI.GameplayNotice.Show(UsingManaFlask ? "Đã chuyển sang Bình Mana (Xanh)" : "Đã chuyển sang Bình Máu (Đỏ)");
            }

            if (UsingManaFlask && GameSettings.WasPressedThisFrame(GameSettings.Potion))
                TryUseManaPotion();

            if (kb.digit1Key.wasPressedThisFrame) CastSlot(0);
            if (kb.digit2Key.wasPressedThisFrame) CastSlot(1);
            if (kb.digit3Key.wasPressedThisFrame) CastSlot(2);
        }

        public bool TryUseManaPotion()
        {
            if (ManaPotions <= 0 || CurrentMana >= MaxMana) return false;
            ManaPotions--;
            float before = CurrentMana;
            CurrentMana = Mathf.Min(MaxMana, CurrentMana + ManaPotionRestore);
            int gained = Mathf.RoundToInt(CurrentMana - before);
            var player = GameObject.Find("Player");
            if (player != null && gained > 0)
                DungeonDACN.UI.CombatFeelFX.SpawnNumber(player.transform.position + Vector3.up * 0.6f, gained, DungeonDACN.UI.DamageNumberKind.Mana);
            AudioManager.Instance?.PlaySfx("01_ui_confirm");
            DungeonDACN.UI.GameplayNotice.Show($"Hồi +{Mathf.RoundToInt(ManaPotionRestore)} Mana ({ManaPotions}/{MaxManaPotions})");
            return true;
        }

        public void AddBonusMaxManaPotion(int bonus = 1)
        {
            MaxManaPotions += Mathf.Max(0, bonus);
            ManaPotions = Mathf.Min(MaxManaPotions, ManaPotions + Mathf.Max(0, bonus));
        }

        public void RestoreRuntimeVitals(float mana, float maxMana, int manaPotions, int maxManaPotions)
        {
            MaxMana = Mathf.Max(10f, maxMana);
            CurrentMana = Mathf.Clamp(mana, 0f, MaxMana);
            MaxManaPotions = Mathf.Max(3, maxManaPotions);
            ManaPotions = Mathf.Clamp(manaPotions, 0, MaxManaPotions);
        }

        public void RefillManaPotions()
        {
            ManaPotions = MaxManaPotions;
            CurrentMana = MaxMana;
        }

        public bool CastSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= EquippedSlotsCount) return false;
            var spell = GetById(EquippedIds[slotIndex]);
            if (spell == null) return false;
            if (Time.time < SlotCooldownEnd[slotIndex]) return false;
            if (CurrentMana < spell.ManaCost)
            {
                DungeonDACN.UI.PixelHealthBarUI.Instance?.ShakeManaBar();
                return false;
            }

            var player = GameObject.Find("Player");
            if (player == null) return false;

            CurrentMana -= spell.ManaCost;
            float cdMult = DungeonDACN.Core.AcademyRelicSystem.Instance != null
                ? DungeonDACN.Core.AcademyRelicSystem.Instance.CooldownMultiplier
                : 1f;
            SlotCooldownEnd[slotIndex] = Time.time + spell.Cooldown * cdMult;
            PlaySpellSfx(spell);

            float dirX = 1f;
            if (player.TryGetComponent(out SpriteRenderer sr) && sr.flipX) dirX = -1f;
            else if (player.transform.localScale.x < 0f) dirX = -1f;

            Vector3 playerPos = player.transform.position;
            Vector3 staffPos = playerPos + new Vector3(dirX * 0.65f, 0.35f, 0f);
            Vector3 targetPos = FindTargetPosition(player, dirX);
            if (spell.AnimMode == SpellAnimMode.GroundErupt)
                targetPos.y = playerPos.y - 0.55f;

            SpellVfxFactory.Cast(this, spell, staffPos, targetPos, dirX, player);
            return true;
        }

        static Vector3 FindTargetPosition(GameObject player, float dirX)
        {
            Vector3 origin = player.transform.position;
            Vector3 best = origin + new Vector3(dirX * 6.0f, 0.1f, 0f);
            float bestDist = 11.5f;

            var hits = Physics2D.OverlapCircleAll(origin + new Vector3(dirX * 5.2f, 0.3f, 0f), 6.2f);
            foreach (var h in hits)
            {
                if (h == null || h.isTrigger) continue;
                if (h.gameObject == player || h.transform.IsChildOf(player.transform)) continue;
                if (h.CompareTag("Player")) continue;
                var dmg = h.GetComponentInParent<IDamageable>();
                if (dmg == null) continue;

                Vector3 c = h.bounds.center;
                float dx = (c.x - origin.x) * dirX;
                if (dx < 0.2f) continue; // Only enemies in front of the player
                float d = Vector2.Distance(origin, c);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = c;
                }
            }
            return best;
        }

        void PlaySpellSfx(SpellDefinition spell)
        {
            if (spell == null || string.IsNullOrEmpty(spell.SfxResourcePath))
            {
                AudioManager.Instance?.PlaySfx("04_sword_swing");
                return;
            }

            if (!_spellClips.TryGetValue(spell.Id, out var clip) || clip == null)
            {
                clip = Resources.Load<AudioClip>(spell.SfxResourcePath);
                if (clip != null) _spellClips[spell.Id] = clip;
            }

            if (clip == null)
            {
                AudioManager.Instance?.PlaySfx("04_sword_swing");
                return;
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySfxClip(clip, 0.9f);
            }
            else
            {
                if (_fallbackAudio == null)
                {
                    _fallbackAudio = gameObject.AddComponent<AudioSource>();
                    _fallbackAudio.playOnAwake = false;
                }
                _fallbackAudio.volume = Mathf.Clamp01(PlayerPrefs.GetFloat("Audio.Sfx", 1f)) * 0.9f;
                _fallbackAudio.PlayOneShot(clip);
            }
        }

        static readonly Dictionary<string, Sprite> _spellSprites = new();
        static readonly Dictionary<string, Sprite[]> _spellVfxFrames = new();
        static Sprite _ringSprite;
        static Material _fxMat;

        // Exact anchor_x, anchor_y per frame from vfx_sprite_metadata.json (cropped_frames, top-left pixel origin)
        static readonly Dictionary<string, Vector2[]> _vfxAnchors = new()
        {
            ["fire_bolt"]      = new[] { new Vector2(608, 96),  new Vector2(569, 92),  new Vector2(511, 86),  new Vector2(491, 92),  new Vector2(490, 97) },
            ["water_wave"]     = new[] { new Vector2(558, 82),  new Vector2(587, 106), new Vector2(608, 123), new Vector2(531, 93),  new Vector2(335, 79) },
            ["spark_arc"]      = new[] { new Vector2(736, 352), new Vector2(566, 87),  new Vector2(566, 87),  new Vector2(564, 85),  new Vector2(563, 84) },
            ["frost_shards"]   = new[] { new Vector2(560, 74),  new Vector2(569, 84),  new Vector2(575, 85),  new Vector2(563, 81),  new Vector2(508, 81) },
            ["thorn_volley"]   = new[] { new Vector2(560, -7),  new Vector2(530, -2),  new Vector2(296, 27),  new Vector2(47, 31),   new Vector2(26, 31) },
            ["sun_beam"]       = new[] { new Vector2(597, 75),  new Vector2(611, 90),  new Vector2(615, 352), new Vector2(621, 352), new Vector2(627, 352) },
            ["storm_barrage"]  = new[] { new Vector2(297, 352), new Vector2(445, 352), new Vector2(509, 352), new Vector2(491, 352), new Vector2(379, 352) },
            ["lunar_crescent"] = new[] { new Vector2(560, 69),  new Vector2(582, 103), new Vector2(595, 104), new Vector2(602, 113), new Vector2(499, 92) },
            ["meteor_core"]    = new[] { new Vector2(772, 402), new Vector2(772, 402), new Vector2(511, 402), new Vector2(536, 402), new Vector2(504, 402) },
        };

        // Which frame triggers the skill damage hit (0-based)
        static readonly Dictionary<string, int> _vfxHitFrame = new()
        {
            ["fire_bolt"]      = 3,
            ["water_wave"]     = 3,
            ["spark_arc"]      = 1,
            ["frost_shards"]   = 3,
            ["thorn_volley"]   = 2,
            ["sun_beam"]       = 2,
            ["storm_barrage"]  = 2,
            ["lunar_crescent"] = 3,
            ["meteor_core"]    = 3,
        };

        static Sprite[] GetVfxFrames(SpellDefinition spell)
        {
            if (spell == null || string.IsNullOrEmpty(spell.VfxResourcePath)) return null;
            if (_spellVfxFrames.TryGetValue(spell.Id, out var cached)) return cached;

            var textures = new List<Texture2D>(5);
            for (int i = 1; i <= 5; i++)
            {
                var tex = Resources.Load<Texture2D>($"{spell.VfxResourcePath}/frame_0{i}");
                textures.Add(tex);
            }

            bool any = false;
            foreach (var t in textures) if (t != null) { any = true; break; }
            if (!any)
            {
                _spellVfxFrames[spell.Id] = null;
                return null;
            }

            _vfxAnchors.TryGetValue(spell.Id, out var anchors);

            // Use a uniform PPU derived from the original 960x540 demo canvas so the wizard-to-target distance
            // (~6 units in world space) matches every frame identically with zero jumping!
            const float ppu = 90f;

            var list = new List<Sprite>(5);
            for (int i = 0; i < textures.Count; i++)
            {
                var tex = textures[i];
                if (tex == null) { list.Add(null); continue; }

                Vector2 pivot = new Vector2(0.5f, 0.5f);
                if (anchors != null && i < anchors.Length)
                {
                    float ax = anchors[i].x;
                    float ay = anchors[i].y;
                    pivot = new Vector2(ax / tex.width, 1f - ay / tex.height);
                }

                var sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, ppu);
                list.Add(sp);
            }

            var arr = list.ToArray();
            _spellVfxFrames[spell.Id] = arr;
            return arr;
        }

        static Material GetFxMaterial()
        {
            if (_fxMat != null) return _fxMat;
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
            if (shader != null) _fxMat = new Material(shader);
            return _fxMat;
        }

        static Sprite GetRingSprite()
        {
            if (_ringSprite != null) return _ringSprite;
            const int s = 32;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = (x - 15.5f) / 15.5f;
                    float dy = (y - 15.5f) / 15.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.78f) * 6.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            _ringSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 32f);
            return _ringSprite;
        }

        static Sprite GetProjectileSprite(SpellDefinition spell)
        {
            if (_spellSprites.TryGetValue(spell.Id, out var cached) && cached != null)
                return cached;

            const int w = 28, h = 20;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var clear = new Color32(0, 0, 0, 0);
            var col = spell.Color;
            var core = Color.Lerp(col, Color.white, 0.72f);
            var edge = new Color(col.r * 0.45f, col.g * 0.45f, col.b * 0.45f, 0.9f);

            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, clear);

            for (int y = 0; y < h; y++)
            {
                float ny = (y - 9.5f) / 9.5f;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x - 13.5f) / 13.5f;
                    float draw = 0f;
                    bool isCore = false;

                    switch (spell.Id)
                    {
                        case "fire_bolt":
                        case "meteor_core":
                            // Blazing comet/fireball pointing +X
                            float r = Mathf.Sqrt((nx - 0.25f) * (nx - 0.25f) * 1.4f + ny * ny * 1.7f);
                            float tail = (nx < 0.25f && Mathf.Abs(ny) < (0.75f + nx * 0.65f)) ? 0.85f : 0f;
                            if (r < 0.72f) { draw = 1f; isCore = r < 0.36f; }
                            else if (tail > 0f && ((x + y) % 2 == 0 || nx > -0.35f)) { draw = tail; isCore = Mathf.Abs(ny) < 0.22f && nx > -0.2f; }
                            break;

                        case "water_wave":
                        case "lunar_crescent":
                            // Sweeping forward crescent blade
                            float d1 = Mathf.Sqrt((nx + 0.1f) * (nx + 0.1f) + ny * ny * 0.95f);
                            float d2 = Mathf.Sqrt((nx + 0.55f) * (nx + 0.55f) + ny * ny * 1.1f);
                            if (d1 < 0.92f && d2 > 0.78f && nx > -0.35f)
                            {
                                draw = 1f;
                                isCore = d1 > 0.62f && d1 < 0.82f;
                            }
                            break;

                        case "spark_arc":
                        case "storm_barrage":
                            // Jagged lightning spear
                            float zig = Mathf.Sin(nx * 10f) * 0.28f;
                            if (Mathf.Abs(ny - zig) < 0.24f) { draw = 1f; isCore = Mathf.Abs(ny - zig) < 0.10f; }
                            break;

                        case "frost_shards":
                            // Sharp diamond icicle spear
                            if (Mathf.Abs(ny) < (1f - Mathf.Abs(nx)) * 0.68f && nx > -0.7f)
                            {
                                draw = 1f;
                                isCore = Mathf.Abs(ny) < 0.16f;
                            }
                            break;

                        case "thorn_volley":
                            // Barbed leaf dart
                            float body = Mathf.Abs(ny) < (0.85f - Mathf.Abs(nx)) * 0.55f ? 1f : 0f;
                            float barb = (nx < 0.1f && nx > -0.5f && Mathf.Abs(ny) > 0.35f && Mathf.Abs(ny) < 0.62f) ? 0.9f : 0f;
                            if (body > 0f || barb > 0f) { draw = 1f; isCore = Mathf.Abs(ny) < 0.12f; }
                            break;

                        case "sun_beam":
                        default:
                            // Radiant lance beam
                            if (Mathf.Abs(ny) < 0.38f && nx > -0.95f && nx < 0.95f)
                            {
                                draw = 1f;
                                isCore = Mathf.Abs(ny) < 0.16f;
                            }
                            break;
                    }

                    if (draw > 0f)
                        tex.SetPixel(x, y, isCore ? core : (draw < 0.95f ? edge : col));
                }
            }
            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 20f);
            _spellSprites[spell.Id] = sp;
            return sp;
        }

        public static void SpawnImpactBurst(Vector3 pos, Color col, float scale = 1f)
        {
            var go = new GameObject("SpellImpactFX");
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetRingSprite();
            sr.color = col;
            sr.sortingOrder = 18;
            sr.sharedMaterial = GetFxMaterial();
            go.AddComponent<SpellBurstFX>().Init(col, scale);
        }

        static void SpawnSkillVfx(SpellDefinition spell, Vector3 targetPos, float dirX, GameObject source)
        {
            var vfxFrames = GetVfxFrames(spell);
            if (vfxFrames != null && vfxFrames.Length > 0)
            {
                var go = new GameObject($"SpellVFX_{spell.Id}");
                go.transform.position = targetPos;
                go.transform.localScale = Vector3.one * spell.ProjectileScale;

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = vfxFrames[0];
                sr.flipX = dirX < 0f;
                sr.color = Color.white;
                sr.sortingOrder = 16;
                sr.sharedMaterial = GetFxMaterial();

                int hitFrame = _vfxHitFrame.TryGetValue(spell.Id, out var hf) ? hf : 2;
                var fx = go.AddComponent<SpellVfxSequence>();
                fx.Init(vfxFrames, spell.AnimFps, hitFrame, targetPos, dirX, spell.HitRadius, spell.Damage, source);
                return;
            }

            // Fallback only if transparent VFX frames fail to load
            var dir = new Vector2(dirX, 0f);
            Vector3 spawnPos = source.transform.position + new Vector3(dirX * 0.7f, 0.15f, 0f);
            SpawnProjectile(spell, spawnPos, dir, source);
        }

        static void SpawnProjectile(SpellDefinition spell, Vector3 pos, Vector2 dir, GameObject source)
        {
            var go = new GameObject($"Spell_{spell.Id}");
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * (0.95f * spell.ProjectileScale);
            go.transform.right = dir;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetProjectileSprite(spell);
            sr.color = Color.white;
            sr.sortingOrder = 16;
            sr.sharedMaterial = GetFxMaterial();

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.42f;

            var proj = go.AddComponent<SpellProjectile>();
            proj.Init(dir * spell.ProjectileSpeed, spell.Damage, spell.PierceCount, source, spell.Color, spell.ProjectileScale);
        }

        void EnsureStyles()
        {
            if (_keyStyle != null) return;
            _keyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.UpperLeft
            };
            _keyStyle.normal.textColor = new Color(1f, 0.92f, 0.65f, 1f);

            _cdStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            _cdStyle.normal.textColor = Color.white;

            _tipTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            _tipTitleStyle.normal.textColor = new Color(1f, 0.90f, 0.56f, 1f);

            _tipBodyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = true
            };
            _tipBodyStyle.normal.textColor = new Color(0.92f, 0.92f, 0.95f, 1f);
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
            if (SceneFader.IsTransitioning) return;
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == DungeonDACN.UI.MainMenuUI.MenuSceneName) return;
            if (GridInventoryUI.BlocksInput) return;
            if (DungeonDACN.UI.MainMenuUI.Instance?.IsOpen == true) return;
            if (DungeonDACN.UI.PauseMenuUI.BlocksGameplay) return;
            if (DungeonDACN.Level.RestRoomShopUI.Instance?.IsOpen == true) return;
            if (DungeonDACN.Level.ItemCraftBookUI.Instance?.IsOpen == true) return;

            EnsureStyles();

            var oldMatrix = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            float viewH = Screen.height / Mathf.Max(0.01f, scale);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));

            const float size = 56f;
            const float gap = 8f;
            float startX = 22f;
            float startY = viewH - size - 22f;

            SpellDefinition hovered = null;
            Rect hoveredRect = default;

            for (int i = 0; i < EquippedSlotsCount; i++)
            {
                Rect r = new Rect(startX + i * (size + gap), startY, size, size);
                var spell = GetById(EquippedIds[i]);
                bool flashReady = Time.unscaledTime < _readyFlashUntil[i];
                Color frameCol = flashReady ? Color.white : (spell != null ? spell.Color : new Color(0.45f, 0.38f, 0.34f, 0.9f));

                Fill(r, frameCol);
                Rect inner = new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4);
                Fill(inner, new Color(0.08f, 0.06f, 0.11f, 0.88f));

                if (spell != null)
                {
                    var icon = GetIcon(spell);
                    if (icon != null)
                        GUI.DrawTexture(new Rect(r.x + 8, r.y + 8, r.width - 16, r.height - 16), icon, ScaleMode.ScaleToFit);

                    if (CurrentMana < spell.ManaCost)
                        Fill(inner, new Color(0.08f, 0.12f, 0.32f, 0.55f));

                    float rem = SlotCooldownEnd[i] - Time.time;
                    if (rem > 0f)
                    {
                        float ratio = Mathf.Clamp01(rem / Mathf.Max(0.1f, spell.Cooldown));
                        Fill(new Rect(inner.x, inner.y + inner.height * (1f - ratio), inner.width, inner.height * ratio),
                            new Color(0f, 0f, 0f, 0.68f));
                        GUI.Label(inner, rem.ToString("0.0"), _cdStyle);
                    }

                    if (flashReady)
                    {
                        float a = Mathf.Clamp01((_readyFlashUntil[i] - Time.unscaledTime) / 0.45f) * 0.55f;
                        Fill(inner, new Color(1f, 0.96f, 0.72f, a));
                    }

                    if (r.Contains(Event.current.mousePosition))
                    {
                        hovered = spell;
                        hoveredRect = r;
                    }
                }

                GUI.Label(new Rect(r.x + 5, r.y + 2, 20, 20), $"{i + 1}", _keyStyle);
            }

            if (hovered != null)
            {
                Rect tip = new Rect(hoveredRect.x, hoveredRect.y - 56f, 220f, 50f);
                Fill(tip, hovered.Color);
                Fill(new Rect(tip.x + 1, tip.y + 1, tip.width - 2, tip.height - 2), new Color(0.07f, 0.05f, 0.10f, 0.94f));
                GUI.Label(new Rect(tip.x + 8, tip.y + 4, tip.width - 16, 20), hovered.Name, _tipTitleStyle);
                GUI.Label(new Rect(tip.x + 8, tip.y + 24, tip.width - 16, 22), $"ST: {hovered.Damage} • MP: {hovered.ManaCost} • CD: {hovered.Cooldown:0.#}s", _tipBodyStyle);
            }

            GUI.matrix = oldMatrix;
        }
    }

    /// <summary>
    /// Plays a skill's own 5-frame transparent VFX animation anchored at the target position,
    /// applying magic damage (IsMagic = true) on its exact impact frame and destroying itself after frame 5.
    /// </summary>
    public class SpellVfxSequence : MonoBehaviour
    {
        SpriteRenderer _srA;
        SpriteRenderer _srB;
        Sprite[] _frames;
        float _fps = 7f;
        int _hitFrame = 2;
        Vector3 _targetPos;
        float _dirX = 1f;
        float _hitRadius = 2f;
        int _damage;
        GameObject _source;

        float _elapsed;
        float _fadeOutDuration = 0.22f;
        bool _hitTriggered;
        readonly HashSet<GameObject> _hitTargets = new();

        public void Init(Sprite[] frames, float fps, int hitFrame, Vector3 targetPos, float dirX, float hitRadius, int damage, GameObject source)
        {
            _srA = GetComponent<SpriteRenderer>();
            _frames = frames;
            _fps = Mathf.Max(1f, fps);
            _hitFrame = Mathf.Clamp(hitFrame, 0, Mathf.Max(0, frames.Length - 1));
            _targetPos = targetPos;
            _dirX = dirX >= 0f ? 1f : -1f;
            _hitRadius = Mathf.Max(0.5f, hitRadius);
            _damage = damage;
            _source = source;

            // Secondary layer for smooth crossfade blending between consecutive frames
            var nextGo = new GameObject("BlendNext");
            nextGo.transform.SetParent(transform, false);
            _srB = nextGo.AddComponent<SpriteRenderer>();
            _srB.flipX = _srA != null && _srA.flipX;
            _srB.sortingOrder = _srA != null ? _srA.sortingOrder + 1 : 17;
            if (_srA != null) _srB.sharedMaterial = _srA.sharedMaterial;
            _srB.color = new Color(1f, 1f, 1f, 0f);

            UpdateVisuals(0f);
        }

        void Update()
        {
            if (_frames == null || _frames.Length == 0)
            {
                Destroy(gameObject);
                return;
            }

            _elapsed += Time.deltaTime;
            float animDuration = _frames.Length / _fps;

            if (_elapsed >= animDuration + _fadeOutDuration)
            {
                if (!_hitTriggered) ApplyHit();
                Destroy(gameObject);
                return;
            }

            UpdateVisuals(animDuration);
        }

        void UpdateVisuals(float animDuration)
        {
            float framePos = _elapsed * _fps;
            int idxA = Mathf.Clamp(Mathf.FloorToInt(framePos), 0, _frames.Length - 1);
            int idxB = Mathf.Clamp(idxA + 1, 0, _frames.Length - 1);
            float frac = Mathf.Clamp01(framePos - idxA);
            float smooth = frac * frac * (3f - 2f * frac); // SmoothStep crossfade

            float masterAlpha = 1f;
            if (_elapsed > animDuration)
                masterAlpha = 1f - Mathf.Clamp01((_elapsed - animDuration) / _fadeOutDuration);

            if (_srA != null)
            {
                _srA.sprite = _frames[idxA];
                _srA.color = new Color(1f, 1f, 1f, masterAlpha * (idxA == idxB ? 1f : (1f - smooth * 0.65f)));
            }
            if (_srB != null)
            {
                if (idxB != idxA && _frames[idxB] != null && _elapsed <= animDuration)
                {
                    _srB.sprite = _frames[idxB];
                    _srB.color = new Color(1f, 1f, 1f, masterAlpha * smooth);
                }
                else
                {
                    _srB.color = new Color(1f, 1f, 1f, 0f);
                }
            }

            if (!_hitTriggered && idxA >= _hitFrame)
                ApplyHit();
        }

        void ApplyHit()
        {
            _hitTriggered = true;
            var cols = Physics2D.OverlapCircleAll(_targetPos, _hitRadius);
            foreach (var c in cols)
            {
                if (c == null || c.isTrigger) continue;
                if (_source != null && (c.gameObject == _source || c.transform.IsChildOf(_source.transform))) continue;
                if (c.CompareTag("Player")) continue;

                var dmg = c.GetComponentInParent<IDamageable>();
                if (dmg == null) continue;

                var root = c.transform.root.gameObject;
                if (!_hitTargets.Add(root)) continue;

                dmg.TakeDamage(new DamageInfo
                {
                    Amount = _damage,
                    Knockback = new Vector2(_dirX * 3.5f, 1.5f),
                    Source = _source,
                    IsMagic = true
                });
            }
        }
    }

    public class SpellBurstFX : MonoBehaviour
    {
        SpriteRenderer _sr;
        Color _color;
        float _elapsed;
        float _duration = 0.26f;
        float _maxScale = 1.6f;

        public void Init(Color color, float scale)
        {
            _sr = GetComponent<SpriteRenderer>();
            _color = color;
            _maxScale = 1.6f * scale;
            transform.localScale = Vector3.one * 0.25f * scale;
        }

        void Update()
        {
            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / _duration);
            float ease = 1f - (1f - t) * (1f - t);
            transform.localScale = Vector3.one * Mathf.Lerp(0.25f, _maxScale, ease);
            if (_sr != null)
                _sr.color = new Color(_color.r, _color.g, _color.b, (1f - t) * 0.92f);
            if (t >= 1f)
                Destroy(gameObject);
        }
    }

    /// <summary>
    /// Runtime projectile fired by PlayerSkillSystem.
    /// </summary>
    public class SpellProjectile : MonoBehaviour
    {
        Vector2 _velocity;
        int _damage;
        int _pierceLeft;
        GameObject _source;
        Color _color = Color.white;
        float _scale = 1f;
        float _dieTime;
        SpriteRenderer _sr;
        Sprite[] _frames;
        float _fps = 10f;
        float _animTime;
        readonly HashSet<GameObject> _hitTargets = new();

        public void Init(Vector2 velocity, int damage, int pierceCount, GameObject source, Color color, float scale, Sprite[] frames = null, float fps = 10f)
        {
            _velocity = velocity;
            _damage = damage;
            _pierceLeft = pierceCount;
            _source = source;
            _color = color;
            _scale = scale;
            _frames = frames;
            _fps = Mathf.Max(1f, fps);
            _sr = GetComponent<SpriteRenderer>();
            _dieTime = Time.time + 2.2f;
        }

        void Update()
        {
            transform.position += (Vector3)(_velocity * Time.deltaTime);
            if (_sr != null && _frames != null && _frames.Length > 1)
            {
                _animTime += Time.deltaTime * _fps;
                int idx = Mathf.FloorToInt(_animTime) % _frames.Length;
                if (_frames[idx] != null) _sr.sprite = _frames[idx];
            }
            if (Time.time >= _dieTime)
                Destroy(gameObject);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (other == null || other.isTrigger) return;
            if (_source != null && (other.gameObject == _source || other.transform.IsChildOf(_source.transform))) return;
            if (other.CompareTag("Player")) return;

            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer >= 0 && other.gameObject.layer == groundLayer)
            {
                PlayerSkillSystem.SpawnImpactBurst(transform.position, _color, 0.85f * _scale);
                Destroy(gameObject);
                return;
            }

            var dmg = other.GetComponentInParent<IDamageable>();
            if (dmg != null)
            {
                var targetRoot = other.transform.root.gameObject;
                if (_hitTargets.Add(targetRoot))
                {
                    PlayerSkillSystem.SpawnImpactBurst(other.bounds.center, _color, 1.25f * _scale);
                    float dir = Mathf.Sign(_velocity.x);
                    if (dir == 0f) dir = 1f;
                    dmg.TakeDamage(new DamageInfo
                    {
                        Amount = _damage,
                        Knockback = new Vector2(dir * 3.5f, 1.5f),
                        Source = _source,
                        IsMagic = true
                    });

                    if (_pierceLeft > 0) _pierceLeft--;
                    else Destroy(gameObject);
                }
            }
        }
    }
}
