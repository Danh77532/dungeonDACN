using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonDACN.Inventory
{
    public enum BagItemCategory
    {
        Weapon,
        Relic,
        Charm
    }

    public enum OnHitEffectType
    {
        None,
        Burn,
        LifeSteal,
        ChainLightning
    }

    public enum ProcEffectType
    {
        None,
        HealingPulse,
        Shockwave
    }

    /// <summary>
    /// Du lieu goc cua vat pham trong tui do.
    /// Can be registered in code via BagItemCatalog.Register() or created as a BagItemAsset
    /// inside Assets/Resources/InventoryItems/ for future expansion.
    /// </summary>
    [Serializable]
    public sealed class BagItemDefinition
    {
        public string Id;
        public string DisplayName;
        public BagItemCategory Category;
        public LootGrade Grade;
        public int Weight = 1;
        public Color AccentColor = Color.white;
        public Vector2Int[] BaseShape = { new Vector2Int(0, 0) };
        [TextArea] public string Description;

        [Header("Chi so cong them")]
        public int BonusDamage;
        public int BonusMaxHp;
        public float BonusMoveSpeed;
        public float AttackSpeedPercent;
        public float CritChancePercent;
        public float KnockbackBonus;

        [Header("Hieu ung danh trung")]
        public OnHitEffectType OnHitEffect;
        public int OnHitValue;

        [Header("Hieu ung dinh ky")]
        public ProcEffectType ProcEffect;
        public float ProcCooldown;
        public int ProcValue;

        [Header("Cong huong lien ke")]
        public bool HasAdjacencySynergy;
        public BagItemCategory SynergyWithCategory;
        public int SynergyDamageBonus;
        public float SynergyAttackSpeedPercent;
        public float SynergyCritPercent;
        public string SynergyNote;

        public Vector2Int[] GetRotatedCells(int rotationSteps)
        {
            int steps = ((rotationSteps % 4) + 4) % 4;
            var shape = (BaseShape != null && BaseShape.Length > 0) ? BaseShape : new[] { Vector2Int.zero };
            var result = new Vector2Int[shape.Length];

            int minX = int.MaxValue;
            int minY = int.MaxValue;

            for (int i = 0; i < shape.Length; i++)
            {
                Vector2Int p = shape[i];
                for (int s = 0; s < steps; s++)
                    p = new Vector2Int(-p.y, p.x);

                result[i] = p;
                if (p.x < minX) minX = p.x;
                if (p.y < minY) minY = p.y;
            }

            for (int i = 0; i < result.Length; i++)
                result[i] = new Vector2Int(result[i].x - minX, result[i].y - minY);

            return result;
        }
    }

    /// <summary>
    /// Optional ScriptableObject wrapper so new items can be added directly from the Unity Editor:
    /// Create > DungeonDACN > Inventory Item, then place inside Assets/Resources/InventoryItems/.
    /// </summary>
    [CreateAssetMenu(menuName = "DungeonDACN/Inventory Item", fileName = "NewBagItem")]
    public class BagItemAsset : ScriptableObject
    {
        public BagItemDefinition Definition = new BagItemDefinition();
    }

    public sealed class BagItemInstance
    {
        public const int MaxLevel = 5;
        public int Level;
        public int UpgradeCost => 10 + 5 * (int)Def.Grade + 8 * Level;
        public string Name => Def.DisplayName + (Level > 0 ? $" +{Level}" : "");
        public string InstanceId;
        public BagItemDefinition Def;
        public int GridX = -1;
        public int GridY = -1;
        public int Rotation; // 0, 1, 2, 3
        public bool IsInBag;

        // Computed at runtime
        public int ActiveSynergyLinks;
        public bool OnSynergyTile;

        public Vector2Int[] GetCells() => Def.GetRotatedCells(Rotation);
    }

    /// <summary>
    /// Extensible catalog holding the default 30-item pool plus any custom BagItemAssets
    /// loaded from Resources/InventoryItems or registered dynamically via Register().
    /// </summary>
    public static class BagItemCatalog
    {
        static readonly Dictionary<string, BagItemDefinition> _byId = new();
        static readonly List<BagItemDefinition> _all = new();
        static bool _initialized;
        static InventoryBalance _balance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCatalog()
        {
            _initialized = false;
            _balance = null;
            _byId.Clear();
            _all.Clear();
        }

        // Reusable polyomino shapes
        static readonly Vector2Int[] Shape1x1 = { new(0, 0) };
        static readonly Vector2Int[] Shape1x2 = { new(0, 0), new(0, 1) };
        static readonly Vector2Int[] Shape2x1 = { new(0, 0), new(1, 0) };
        static readonly Vector2Int[] Shape1x3 = { new(0, 0), new(0, 1), new(0, 2) };
        static readonly Vector2Int[] ShapeL3 = { new(0, 0), new(0, 1), new(1, 1) };
        static readonly Vector2Int[] ShapeL3Inv = { new(0, 0), new(1, 0), new(0, 1) };
        static readonly Vector2Int[] Shape2x2 = { new(0, 0), new(1, 0), new(0, 1), new(1, 1) };

        static void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            RegisterBuiltInWeapons();
            RegisterBuiltInCharms();
            RegisterBuiltInRelics();
            ApplyBalance();
            LoadExternalAssets();
        }

        static void ApplyBalance()
        {
            var data = Resources.Load<TextAsset>("InventoryBalance");
            if (!data) return;
            _balance = JsonUtility.FromJson<InventoryBalance>(data.text);
            if (_balance?.items == null || _balance.rates?.Length != 20)
            {
                _balance = null;
                return;
            }
            foreach (var row in _balance.items)
                if (_byId.TryGetValue(row.id, out var item)) row.Apply(item);
        }

        static void RegisterBuiltInWeapons()
        {
            // 1-10: Weapons
            Register(new BagItemDefinition
            {
                Id = "knight_blade", DisplayName = "Kiếm Kỵ Sĩ", Category = BagItemCategory.Weapon,
                AccentColor = new Color(0.82f, 0.86f, 0.94f), BaseShape = Shape1x2,
                Description = "Kiếm thép cân bằng, mạnh hơn khi đặt cạnh bùa.",
                BonusDamage = 6, AttackSpeedPercent = 8f, KnockbackBonus = 1.5f,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Charm,
                SynergyDamageBonus = 5, SynergyCritPercent = 10f,
                SynergyNote = "+5 sát thương, +10% chí mạng với mỗi bùa liền kề"
            });
            Register(new BagItemDefinition
            {
                Id = "swift_dagger", DisplayName = "Dao Găm Tốc Hành", Category = BagItemCategory.Weapon,
                AccentColor = new Color(0.45f, 0.88f, 0.96f), BaseShape = Shape2x1,
                Description = "Lưỡi dao nhẹ giúp ra đòn liên tiếp.",
                BonusDamage = 3, AttackSpeedPercent = 20f, CritChancePercent = 12f,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Relic,
                SynergyAttackSpeedPercent = 12f,
                SynergyNote = "+12% tốc đánh với mỗi di vật liền kề"
            });
            Register(new BagItemDefinition
            {
                Id = "iron_cleaver", DisplayName = "Đao Sắt", Category = BagItemCategory.Weapon,
                AccentColor = new Color(0.68f, 0.64f, 0.62f), BaseShape = ShapeL3,
                Description = "Lưỡi đao nặng tạo những cú đánh uy lực.",
                BonusDamage = 10, KnockbackBonus = 3f,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Relic,
                SynergyDamageBonus = 4,
                SynergyNote = "+4 sát thương với mỗi di vật liền kề"
            });
            Register(new BagItemDefinition
            {
                Id = "witch_wand", DisplayName = "Trượng Phù Thủy", Category = BagItemCategory.Weapon,
                AccentColor = new Color(0.85f, 0.42f, 0.92f), BaseShape = Shape1x2,
                Description = "Mỗi lần vung trượng đều phóng ra tia phép.",
                BonusDamage = 4, OnHitEffect = OnHitEffectType.ChainLightning, OnHitValue = 4,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Charm,
                SynergyDamageBonus = 3, SynergyCritPercent = 8f,
                SynergyNote = "+3 sát thương, +8% chí mạng với mỗi bùa liền kề"
            });
            Register(new BagItemDefinition
            {
                Id = "crimson_scythe", DisplayName = "Lưỡi Hái Đỏ", Category = BagItemCategory.Weapon,
                AccentColor = new Color(0.86f, 0.22f, 0.28f), BaseShape = ShapeL3Inv,
                Description = "Hút sinh lực khi đánh trúng kẻ địch.",
                BonusDamage = 7, OnHitEffect = OnHitEffectType.LifeSteal, OnHitValue = 2,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Charm,
                SynergyDamageBonus = 4,
                SynergyNote = "+4 sát thương với mỗi bùa liền kề"
            });
            Register(new BagItemDefinition
            {
                Id = "frost_rapier", DisplayName = "Kiếm Băng", Category = BagItemCategory.Weapon,
                AccentColor = new Color(0.55f, 0.85f, 1f), BaseShape = Shape1x3,
                Description = "Mũi kiếm sắc lạnh tăng khả năng chí mạng.",
                BonusDamage = 5, CritChancePercent = 18f, AttackSpeedPercent = 10f,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Relic,
                SynergyCritPercent = 10f,
                SynergyNote = "+10% chí mạng với mỗi di vật liền kề"
            });
            Register(new BagItemDefinition
            {
                Id = "ember_katana", DisplayName = "Kiếm Lửa", Category = BagItemCategory.Weapon,
                AccentColor = new Color(1f, 0.50f, 0.22f), BaseShape = Shape1x2,
                Description = "Lưỡi thép nóng khiến kẻ địch bốc cháy.",
                BonusDamage = 6, OnHitEffect = OnHitEffectType.Burn, OnHitValue = 3,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Charm,
                SynergyAttackSpeedPercent = 10f,
                SynergyNote = "+10% tốc đánh với mỗi bùa liền kề"
            });
            Register(new BagItemDefinition
            {
                Id = "bone_axe", DisplayName = "Rìu Xương", Category = BagItemCategory.Weapon,
                AccentColor = new Color(0.88f, 0.84f, 0.72f), BaseShape = Shape2x1,
                Description = "Cú bổ mạnh đẩy lùi kẻ địch.",
                BonusDamage = 7, KnockbackBonus = 2.5f,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Weapon,
                SynergyDamageBonus = 3,
                SynergyNote = "+3 sát thương với mỗi vũ khí liền kề"
            });
            Register(new BagItemDefinition
            {
                Id = "shadow_blade", DisplayName = "Kiếm Bóng Đêm", Category = BagItemCategory.Weapon,
                AccentColor = new Color(0.42f, 0.36f, 0.62f), BaseShape = Shape1x2,
                Description = "Đoản kiếm được rèn trong bóng tối hầm ngục.",
                BonusDamage = 5, CritChancePercent = 15f, BonusMoveSpeed = 0.6f,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Charm,
                SynergyCritPercent = 8f,
                SynergyNote = "+8% chí mạng với mỗi bùa liền kề"
            });
            Register(new BagItemDefinition
            {
                Id = "runic_hammer", DisplayName = "Búa Cổ Ngữ", Category = BagItemCategory.Weapon,
                AccentColor = new Color(0.76f, 0.68f, 0.42f), BaseShape = Shape2x2,
                Description = "Búa nặng làm rung chuyển cả nền đá.",
                BonusDamage = 12, KnockbackBonus = 4f, BonusMaxHp = 10,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Relic,
                SynergyDamageBonus = 5,
                SynergyNote = "+5 sát thương với mỗi di vật liền kề"
            });
        }

        static void RegisterBuiltInCharms()
        {
            // 11-20: Charms
            Register(new BagItemDefinition
            {
                Id = "ember_charm", DisplayName = "Bùa Than Hồng", Category = BagItemCategory.Charm,
                AccentColor = new Color(0.98f, 0.45f, 0.22f), BaseShape = Shape1x1,
                Description = "Đòn cận chiến gây sát thương thiêu đốt.",
                BonusDamage = 2, OnHitEffect = OnHitEffectType.Burn, OnHitValue = 4,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Weapon,
                SynergyDamageBonus = 3,
                SynergyNote = "+3 sát thương với mỗi vũ khí liền kề"
            });
            Register(new BagItemDefinition
            {
                Id = "vampire_fang", DisplayName = "Nanh Ma Cà Rồng", Category = BagItemCategory.Charm,
                AccentColor = new Color(0.86f, 0.18f, 0.34f), BaseShape = Shape1x1,
                Description = "Hồi máu khi đánh trúng bằng đòn cận chiến.",
                OnHitEffect = OnHitEffectType.LifeSteal, OnHitValue = 3, CritChancePercent = 6f,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Weapon,
                SynergyDamageBonus = 2,
                SynergyNote = "+2 sát thương với mỗi vũ khí liền kề"
            });
            Register(new BagItemDefinition
            {
                Id = "thunder_sigil", DisplayName = "Ấn Sấm Sét", Category = BagItemCategory.Charm,
                AccentColor = new Color(0.96f, 0.85f, 0.26f), BaseShape = ShapeL3,
                Description = "Tăng tốc và phóng sét lan khi đánh trúng.",
                BonusMoveSpeed = 1.2f, OnHitEffect = OnHitEffectType.ChainLightning, OnHitValue = 6,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Relic,
                SynergyCritPercent = 15f,
                SynergyNote = "+15% chí mạng với mỗi di vật liền kề"
            });
            Register(new BagItemDefinition
            {
                Id = "lucky_clover", DisplayName = "Cỏ Bốn Lá", Category = BagItemCategory.Charm,
                AccentColor = new Color(0.32f, 0.88f, 0.42f), BaseShape = Shape1x1,
                Description = "Bùa may mắn tăng tỉ lệ chí mạng.",
                CritChancePercent = 10f,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Weapon,
                SynergyCritPercent = 6f,
                SynergyNote = "+6% chí mạng với mỗi vũ khí liền kề"
            });
            Register(new BagItemDefinition
            {
                Id = "spark_bead", DisplayName = "Ngọc Tia Chớp", Category = BagItemCategory.Charm,
                AccentColor = new Color(0.98f, 0.92f, 0.40f), BaseShape = Shape1x1,
                Description = "Mỗi đòn đánh kèm thêm một tia điện.",
                OnHitEffect = OnHitEffectType.ChainLightning, OnHitValue = 3, AttackSpeedPercent = 5f
            });
            Register(new BagItemDefinition
            {
                Id = "blood_vial", DisplayName = "Lọ Máu", Category = BagItemCategory.Charm,
                AccentColor = new Color(0.78f, 0.14f, 0.24f), BaseShape = Shape1x2,
                Description = "Tăng sức sống và khả năng hút máu.",
                BonusMaxHp = 15, OnHitEffect = OnHitEffectType.LifeSteal, OnHitValue = 2
            });
            Register(new BagItemDefinition
            {
                Id = "ash_rune", DisplayName = "Ấn Tro Tàn", Category = BagItemCategory.Charm,
                AccentColor = new Color(0.72f, 0.52f, 0.46f), BaseShape = Shape1x1,
                Description = "Cổ ngữ âm ỉ tăng sức mạnh cho đòn lửa.",
                BonusDamage = 3, OnHitEffect = OnHitEffectType.Burn, OnHitValue = 2
            });
            Register(new BagItemDefinition
            {
                Id = "quicksilver_drop", DisplayName = "Giọt Thủy Ngân", Category = BagItemCategory.Charm,
                AccentColor = new Color(0.78f, 0.88f, 0.98f), BaseShape = Shape1x1,
                Description = "Tăng tốc độ di chuyển và tốc độ đánh.",
                BonusMoveSpeed = 0.8f, AttackSpeedPercent = 10f
            });
            Register(new BagItemDefinition
            {
                Id = "obsidian_shard", DisplayName = "Mảnh Hắc Diện", Category = BagItemCategory.Charm,
                AccentColor = new Color(0.28f, 0.26f, 0.36f), BaseShape = Shape2x1,
                Description = "Mảnh đá sắc bén tăng sát thương cơ bản.",
                BonusDamage = 5, CritChancePercent = 5f,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Weapon,
                SynergyDamageBonus = 3,
                SynergyNote = "+3 sát thương với mỗi vũ khí liền kề"
            });
            Register(new BagItemDefinition
            {
                Id = "moon_talisman", DisplayName = "Bùa Trăng", Category = BagItemCategory.Charm,
                AccentColor = new Color(0.72f, 0.82f, 1f), BaseShape = Shape1x1,
                Description = "Bùa bạc tăng tốc và sinh lực.",
                BonusMaxHp = 10, AttackSpeedPercent = 8f, CritChancePercent = 6f
            });
        }

        static void RegisterBuiltInRelics()
        {
            // 21-30: Relics
            Register(new BagItemDefinition
            {
                Id = "aegis_core", DisplayName = "Lõi Hộ Thể", Category = BagItemCategory.Relic,
                AccentColor = new Color(0.28f, 0.82f, 0.56f), BaseShape = Shape2x2,
                Description = "Tăng máu tối đa và hồi máu định kỳ.",
                BonusMaxHp = 35, ProcEffect = ProcEffectType.HealingPulse, ProcCooldown = 8f, ProcValue = 8,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Charm,
                SynergyDamageBonus = 4,
                SynergyNote = "+4 sát thương với mỗi bùa liền kề"
            });
            Register(new BagItemDefinition
            {
                Id = "sunfire_relic", DisplayName = "Thánh Tích Mặt Trời", Category = BagItemCategory.Relic,
                AccentColor = new Color(1f, 0.65f, 0.20f), BaseShape = ShapeL3Inv,
                Description = "Định kỳ phát sóng xung kích xung quanh.",
                BonusDamage = 4, BonusMaxHp = 15, ProcEffect = ProcEffectType.Shockwave, ProcCooldown = 6f, ProcValue = 12,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Weapon,
                SynergyAttackSpeedPercent = 15f,
                SynergyNote = "+15% tốc đánh với mỗi vũ khí liền kề"
            });
            Register(new BagItemDefinition
            {
                Id = "wind_feather", DisplayName = "Lông Vũ Gió", Category = BagItemCategory.Relic,
                AccentColor = new Color(0.62f, 0.94f, 0.78f), BaseShape = Shape1x2,
                Description = "Tăng tốc độ chạy và ra đòn.",
                BonusMoveSpeed = 1.6f, AttackSpeedPercent = 15f,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Charm,
                SynergyAttackSpeedPercent = 10f,
                SynergyNote = "+10% tốc đánh với mỗi bùa liền kề"
            });
            Register(new BagItemDefinition
            {
                Id = "iron_shield", DisplayName = "Khiên Sắt", Category = BagItemCategory.Relic,
                AccentColor = new Color(0.58f, 0.64f, 0.74f), BaseShape = Shape2x2,
                Description = "Khiên chắc chắn tăng mạnh máu tối đa.",
                BonusMaxHp = 45, KnockbackBonus = 1.5f
            });
            Register(new BagItemDefinition
            {
                Id = "ruby_heart", DisplayName = "Trái Tim Hồng Ngọc", Category = BagItemCategory.Relic,
                AccentColor = new Color(0.95f, 0.28f, 0.42f), BaseShape = Shape1x1,
                Description = "Viên ngọc ấm áp tăng sinh lực.",
                BonusMaxHp = 22, ProcEffect = ProcEffectType.HealingPulse, ProcCooldown = 10f, ProcValue = 5
            });
            Register(new BagItemDefinition
            {
                Id = "storm_bell", DisplayName = "Chuông Bão", Category = BagItemCategory.Relic,
                AccentColor = new Color(0.92f, 0.78f, 0.34f), BaseShape = Shape1x2,
                Description = "Tiếng chuông tạo sóng xung kích định kỳ.",
                BonusDamage = 3, ProcEffect = ProcEffectType.Shockwave, ProcCooldown = 7f, ProcValue = 9
            });
            Register(new BagItemDefinition
            {
                Id = "hermes_boot", DisplayName = "Giày Tốc Hành", Category = BagItemCategory.Relic,
                AccentColor = new Color(0.45f, 0.78f, 0.92f), BaseShape = Shape2x1,
                Description = "Giáp chân nhẹ giúp di chuyển nhanh hơn.",
                BonusMoveSpeed = 1.8f
            });
            Register(new BagItemDefinition
            {
                Id = "golem_idol", DisplayName = "Tượng Hộ Vệ", Category = BagItemCategory.Relic,
                AccentColor = new Color(0.64f, 0.58f, 0.48f), BaseShape = ShapeL3,
                Description = "Tượng đá ban sức mạnh và sức bền.",
                BonusMaxHp = 30, BonusDamage = 4, KnockbackBonus = 2f
            });
            Register(new BagItemDefinition
            {
                Id = "phoenix_ash", DisplayName = "Tro Phượng Hoàng", Category = BagItemCategory.Relic,
                AccentColor = new Color(1f, 0.46f, 0.26f), BaseShape = Shape1x1,
                Description = "Tàn lửa hồi máu và thiêu đốt kẻ địch.",
                BonusMaxHp = 12, OnHitEffect = OnHitEffectType.Burn, OnHitValue = 3,
                ProcEffect = ProcEffectType.HealingPulse, ProcCooldown = 11f, ProcValue = 5
            });
            Register(new BagItemDefinition
            {
                Id = "arcane_prism", DisplayName = "Lăng Kính Ma Thuật", Category = BagItemCategory.Relic,
                AccentColor = new Color(0.74f, 0.54f, 0.98f), BaseShape = Shape1x2,
                Description = "Truyền năng lượng cho vũ khí đặt cạnh.",
                CritChancePercent = 8f, AttackSpeedPercent = 8f,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Weapon,
                SynergyDamageBonus = 4, SynergyCritPercent = 8f,
                SynergyNote = "+4 sát thương, +8% chí mạng với mỗi vũ khí liền kề"
            });
        }

        static void LoadExternalAssets()
        {
            var assets = Resources.LoadAll<BagItemAsset>("InventoryItems");
            if (assets == null) return;
            foreach (var asset in assets)
            {
                if (asset != null && asset.Definition != null && !string.IsNullOrWhiteSpace(asset.Definition.Id))
                    Register(asset.Definition);
            }
        }

        /// <summary>
        /// Public registration point so future features/mods can add more items without editing catalog internals.
        /// </summary>
        public static void Register(BagItemDefinition def)
        {
            if (def == null || string.IsNullOrWhiteSpace(def.Id)) return;
            if (_byId.ContainsKey(def.Id))
            {
                int idx = _all.FindIndex(x => x.Id == def.Id);
                if (idx >= 0) _all[idx] = def;
                _byId[def.Id] = def;
            }
            else
            {
                _byId[def.Id] = def;
                _all.Add(def);
            }
        }

        public static IReadOnlyList<BagItemDefinition> All
        {
            get { EnsureInitialized(); return _all; }
        }

        public static BagItemDefinition Get(string id)
        {
            EnsureInitialized();
            return _byId.TryGetValue(id, out var d) ? d : null;
        }

        public static BagItemDefinition GetRandom()
        {
            EnsureInitialized();
            if (_balance != null) return _balance.Roll(_all, InventoryBalance.Depth);
            return _all.Count > 0 ? _all[UnityEngine.Random.Range(0, _all.Count)] : null;
        }
    }
}
