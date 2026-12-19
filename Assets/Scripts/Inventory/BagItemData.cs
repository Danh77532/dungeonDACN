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
    /// Basic (tier-free) item definition for the 2D Grid Inventory.
    /// Can be registered in code via BagItemCatalog.Register() or created as a BagItemAsset
    /// inside Assets/Resources/InventoryItems/ for future expansion.
    /// </summary>
    [Serializable]
    public sealed class BagItemDefinition
    {
        public string Id;
        public string DisplayName;
        public BagItemCategory Category;
        public Color AccentColor = Color.white;
        public Vector2Int[] BaseShape = { new Vector2Int(0, 0) };
        [TextArea] public string Description;

        [Header("Passive Stats")]
        public int BonusDamage;
        public int BonusMaxHp;
        public float BonusMoveSpeed;
        public float AttackSpeedPercent;
        public float CritChancePercent;
        public float KnockbackBonus;

        [Header("On-Hit Effect")]
        public OnHitEffectType OnHitEffect;
        public int OnHitValue;

        [Header("Periodic Proc Effect")]
        public ProcEffectType ProcEffect;
        public float ProcCooldown;
        public int ProcValue;

        [Header("Adjacency Synergy")]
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
            LoadExternalAssets();
        }

        static void RegisterBuiltInWeapons()
        {
            // 1-10: Weapons
            Register(new BagItemDefinition
            {
                Id = "knight_blade", DisplayName = "Knight's Blade", Category = BagItemCategory.Weapon,
                AccentColor = new Color(0.82f, 0.86f, 0.94f), BaseShape = Shape1x2,
                Description = "Balanced steel blade. Gains power next to Charms.",
                BonusDamage = 6, AttackSpeedPercent = 8f, KnockbackBonus = 1.5f,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Charm,
                SynergyDamageBonus = 5, SynergyCritPercent = 10f,
                SynergyNote = "+5 DMG & +10% Crit per adjacent Charm"
            });
            Register(new BagItemDefinition
            {
                Id = "swift_dagger", DisplayName = "Swift Dagger", Category = BagItemCategory.Weapon,
                AccentColor = new Color(0.45f, 0.88f, 0.96f), BaseShape = Shape2x1,
                Description = "Light twin-cell dagger with rapid strikes.",
                BonusDamage = 3, AttackSpeedPercent = 20f, CritChancePercent = 12f,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Relic,
                SynergyAttackSpeedPercent = 12f,
                SynergyNote = "+12% Attack Speed per adjacent Relic"
            });
            Register(new BagItemDefinition
            {
                Id = "iron_cleaver", DisplayName = "Iron Cleaver", Category = BagItemCategory.Weapon,
                AccentColor = new Color(0.68f, 0.64f, 0.62f), BaseShape = ShapeL3,
                Description = "Heavy cleaver built for crushing blows.",
                BonusDamage = 10, KnockbackBonus = 3f,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Relic,
                SynergyDamageBonus = 4,
                SynergyNote = "+4 DMG per adjacent Relic"
            });
            Register(new BagItemDefinition
            {
                Id = "witch_wand", DisplayName = "Witch's Wand", Category = BagItemCategory.Weapon,
                AccentColor = new Color(0.85f, 0.42f, 0.92f), BaseShape = Shape1x2,
                Description = "Channels arcane sparks on every swing.",
                BonusDamage = 4, OnHitEffect = OnHitEffectType.ChainLightning, OnHitValue = 4,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Charm,
                SynergyDamageBonus = 3, SynergyCritPercent = 8f,
                SynergyNote = "+3 DMG & +8% Crit per adjacent Charm"
            });
            Register(new BagItemDefinition
            {
                Id = "crimson_scythe", DisplayName = "Crimson Scythe", Category = BagItemCategory.Weapon,
                AccentColor = new Color(0.86f, 0.22f, 0.28f), BaseShape = ShapeL3Inv,
                Description = "Siphons life from foes struck by the blade.",
                BonusDamage = 7, OnHitEffect = OnHitEffectType.LifeSteal, OnHitValue = 2,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Charm,
                SynergyDamageBonus = 4,
                SynergyNote = "+4 DMG per adjacent Charm"
            });
            Register(new BagItemDefinition
            {
                Id = "frost_rapier", DisplayName = "Frost Rapier", Category = BagItemCategory.Weapon,
                AccentColor = new Color(0.55f, 0.85f, 1f), BaseShape = Shape1x3,
                Description = "Sleek dueling blade with pinpoint criticals.",
                BonusDamage = 5, CritChancePercent = 18f, AttackSpeedPercent = 10f,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Relic,
                SynergyCritPercent = 10f,
                SynergyNote = "+10% Crit per adjacent Relic"
            });
            Register(new BagItemDefinition
            {
                Id = "ember_katana", DisplayName = "Ember Katana", Category = BagItemCategory.Weapon,
                AccentColor = new Color(1f, 0.50f, 0.22f), BaseShape = Shape1x2,
                Description = "Scorching steel that ignites enemies on hit.",
                BonusDamage = 6, OnHitEffect = OnHitEffectType.Burn, OnHitValue = 3,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Charm,
                SynergyAttackSpeedPercent = 10f,
                SynergyNote = "+10% Attack Speed per adjacent Charm"
            });
            Register(new BagItemDefinition
            {
                Id = "bone_axe", DisplayName = "Bone Hatchet", Category = BagItemCategory.Weapon,
                AccentColor = new Color(0.88f, 0.84f, 0.72f), BaseShape = Shape2x1,
                Description = "Carved hatchet with heavy stagger.",
                BonusDamage = 7, KnockbackBonus = 2.5f,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Weapon,
                SynergyDamageBonus = 3,
                SynergyNote = "+3 DMG per adjacent Weapon"
            });
            Register(new BagItemDefinition
            {
                Id = "shadow_blade", DisplayName = "Shadow Blade", Category = BagItemCategory.Weapon,
                AccentColor = new Color(0.42f, 0.36f, 0.62f), BaseShape = Shape1x2,
                Description = "Silent dagger forged in dungeon gloom.",
                BonusDamage = 5, CritChancePercent = 15f, BonusMoveSpeed = 0.6f,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Charm,
                SynergyCritPercent = 8f,
                SynergyNote = "+8% Crit per adjacent Charm"
            });
            Register(new BagItemDefinition
            {
                Id = "runic_hammer", DisplayName = "Runic Hammer", Category = BagItemCategory.Weapon,
                AccentColor = new Color(0.76f, 0.68f, 0.42f), BaseShape = Shape2x2,
                Description = "Massive hammer that shakes the cavern floor.",
                BonusDamage = 12, KnockbackBonus = 4f, BonusMaxHp = 10,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Relic,
                SynergyDamageBonus = 5,
                SynergyNote = "+5 DMG per adjacent Relic"
            });
        }

        static void RegisterBuiltInCharms()
        {
            // 11-20: Charms
            Register(new BagItemDefinition
            {
                Id = "ember_charm", DisplayName = "Ember Charm", Category = BagItemCategory.Charm,
                AccentColor = new Color(0.98f, 0.45f, 0.22f), BaseShape = Shape1x1,
                Description = "Ignites melee strikes with Burn damage over time.",
                BonusDamage = 2, OnHitEffect = OnHitEffectType.Burn, OnHitValue = 4,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Weapon,
                SynergyDamageBonus = 3,
                SynergyNote = "+3 DMG when touching a Weapon"
            });
            Register(new BagItemDefinition
            {
                Id = "vampire_fang", DisplayName = "Vampire Fang", Category = BagItemCategory.Charm,
                AccentColor = new Color(0.86f, 0.18f, 0.34f), BaseShape = Shape1x1,
                Description = "Restores HP on every melee hit.",
                OnHitEffect = OnHitEffectType.LifeSteal, OnHitValue = 3, CritChancePercent = 6f,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Weapon,
                SynergyDamageBonus = 2,
                SynergyNote = "+2 DMG when touching a Weapon"
            });
            Register(new BagItemDefinition
            {
                Id = "thunder_sigil", DisplayName = "Thunder Sigil", Category = BagItemCategory.Charm,
                AccentColor = new Color(0.96f, 0.85f, 0.26f), BaseShape = ShapeL3,
                Description = "Strikes with Chain Lightning on hit & boosts speed.",
                BonusMoveSpeed = 1.2f, OnHitEffect = OnHitEffectType.ChainLightning, OnHitValue = 6,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Relic,
                SynergyCritPercent = 15f,
                SynergyNote = "+15% Crit when touching a Relic"
            });
            Register(new BagItemDefinition
            {
                Id = "lucky_clover", DisplayName = "Lucky Clover", Category = BagItemCategory.Charm,
                AccentColor = new Color(0.32f, 0.88f, 0.42f), BaseShape = Shape1x1,
                Description = "Tiny charm that sharpens critical fortune.",
                CritChancePercent = 10f,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Weapon,
                SynergyCritPercent = 6f,
                SynergyNote = "+6% Crit when touching a Weapon"
            });
            Register(new BagItemDefinition
            {
                Id = "spark_bead", DisplayName = "Spark Bead", Category = BagItemCategory.Charm,
                AccentColor = new Color(0.98f, 0.92f, 0.40f), BaseShape = Shape1x1,
                Description = "Adds a crisp jolt of lightning to every hit.",
                OnHitEffect = OnHitEffectType.ChainLightning, OnHitValue = 3, AttackSpeedPercent = 5f
            });
            Register(new BagItemDefinition
            {
                Id = "blood_vial", DisplayName = "Blood Vial", Category = BagItemCategory.Charm,
                AccentColor = new Color(0.78f, 0.14f, 0.24f), BaseShape = Shape1x2,
                Description = "Enhances vitality and minor lifesteal.",
                BonusMaxHp = 15, OnHitEffect = OnHitEffectType.LifeSteal, OnHitValue = 2
            });
            Register(new BagItemDefinition
            {
                Id = "ash_rune", DisplayName = "Ash Rune", Category = BagItemCategory.Charm,
                AccentColor = new Color(0.72f, 0.52f, 0.46f), BaseShape = Shape1x1,
                Description = "Smoldering rune that empowers fire attacks.",
                BonusDamage = 3, OnHitEffect = OnHitEffectType.Burn, OnHitValue = 2
            });
            Register(new BagItemDefinition
            {
                Id = "quicksilver_drop", DisplayName = "Quicksilver", Category = BagItemCategory.Charm,
                AccentColor = new Color(0.78f, 0.88f, 0.98f), BaseShape = Shape1x1,
                Description = "Accelerates both footsteps and weapon swings.",
                BonusMoveSpeed = 0.8f, AttackSpeedPercent = 10f
            });
            Register(new BagItemDefinition
            {
                Id = "obsidian_shard", DisplayName = "Obsidian Shard", Category = BagItemCategory.Charm,
                AccentColor = new Color(0.28f, 0.26f, 0.36f), BaseShape = Shape2x1,
                Description = "Razor glass chip that increases raw damage.",
                BonusDamage = 5, CritChancePercent = 5f,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Weapon,
                SynergyDamageBonus = 3,
                SynergyNote = "+3 DMG when touching a Weapon"
            });
            Register(new BagItemDefinition
            {
                Id = "moon_talisman", DisplayName = "Moon Talisman", Category = BagItemCategory.Charm,
                AccentColor = new Color(0.72f, 0.82f, 1f), BaseShape = Shape1x1,
                Description = "Calm silver charm offering speed and vitality.",
                BonusMaxHp = 10, AttackSpeedPercent = 8f, CritChancePercent = 6f
            });
        }

        static void RegisterBuiltInRelics()
        {
            // 21-30: Relics
            Register(new BagItemDefinition
            {
                Id = "aegis_core", DisplayName = "Aegis Core", Category = BagItemCategory.Relic,
                AccentColor = new Color(0.28f, 0.82f, 0.56f), BaseShape = Shape2x2,
                Description = "Ancient relic that fortifies HP & pulses healing.",
                BonusMaxHp = 35, ProcEffect = ProcEffectType.HealingPulse, ProcCooldown = 8f, ProcValue = 8,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Charm,
                SynergyDamageBonus = 4,
                SynergyNote = "+4 DMG per adjacent Charm"
            });
            Register(new BagItemDefinition
            {
                Id = "sunfire_relic", DisplayName = "Sunfire Relic", Category = BagItemCategory.Relic,
                AccentColor = new Color(1f, 0.65f, 0.20f), BaseShape = ShapeL3Inv,
                Description = "Periodically unleashes a Shockwave around you.",
                BonusDamage = 4, BonusMaxHp = 15, ProcEffect = ProcEffectType.Shockwave, ProcCooldown = 6f, ProcValue = 12,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Weapon,
                SynergyAttackSpeedPercent = 15f,
                SynergyNote = "+15% Attack Speed when touching a Weapon"
            });
            Register(new BagItemDefinition
            {
                Id = "wind_feather", DisplayName = "Wind Feather", Category = BagItemCategory.Relic,
                AccentColor = new Color(0.62f, 0.94f, 0.78f), BaseShape = Shape1x2,
                Description = "Increases movement & attack agility.",
                BonusMoveSpeed = 1.6f, AttackSpeedPercent = 15f,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Charm,
                SynergyAttackSpeedPercent = 10f,
                SynergyNote = "+10% Attack Speed per adjacent Charm"
            });
            Register(new BagItemDefinition
            {
                Id = "iron_shield", DisplayName = "Iron Buckler", Category = BagItemCategory.Relic,
                AccentColor = new Color(0.58f, 0.64f, 0.74f), BaseShape = Shape2x2,
                Description = "Sturdy buckler that heavily boosts max HP.",
                BonusMaxHp = 45, KnockbackBonus = 1.5f
            });
            Register(new BagItemDefinition
            {
                Id = "ruby_heart", DisplayName = "Ruby Heart", Category = BagItemCategory.Relic,
                AccentColor = new Color(0.95f, 0.28f, 0.42f), BaseShape = Shape1x1,
                Description = "Warm gem pulsing with steady vitality.",
                BonusMaxHp = 22, ProcEffect = ProcEffectType.HealingPulse, ProcCooldown = 10f, ProcValue = 5
            });
            Register(new BagItemDefinition
            {
                Id = "storm_bell", DisplayName = "Storm Bell", Category = BagItemCategory.Relic,
                AccentColor = new Color(0.92f, 0.78f, 0.34f), BaseShape = Shape1x2,
                Description = "Rings out a periodic shockwave to stagger foes.",
                BonusDamage = 3, ProcEffect = ProcEffectType.Shockwave, ProcCooldown = 7f, ProcValue = 9
            });
            Register(new BagItemDefinition
            {
                Id = "hermes_boot", DisplayName = "Swift Boot", Category = BagItemCategory.Relic,
                AccentColor = new Color(0.45f, 0.78f, 0.92f), BaseShape = Shape2x1,
                Description = "Lightweight greave granting brisk movement.",
                BonusMoveSpeed = 1.8f
            });
            Register(new BagItemDefinition
            {
                Id = "golem_idol", DisplayName = "Golem Idol", Category = BagItemCategory.Relic,
                AccentColor = new Color(0.64f, 0.58f, 0.48f), BaseShape = ShapeL3,
                Description = "Stone effigy granting strength and fortitude.",
                BonusMaxHp = 30, BonusDamage = 4, KnockbackBonus = 2f
            });
            Register(new BagItemDefinition
            {
                Id = "phoenix_ash", DisplayName = "Phoenix Ash", Category = BagItemCategory.Relic,
                AccentColor = new Color(1f, 0.46f, 0.26f), BaseShape = Shape1x1,
                Description = "Glowing embers that heal and sear attackers.",
                BonusMaxHp = 12, OnHitEffect = OnHitEffectType.Burn, OnHitValue = 3,
                ProcEffect = ProcEffectType.HealingPulse, ProcCooldown = 11f, ProcValue = 5
            });
            Register(new BagItemDefinition
            {
                Id = "arcane_prism", DisplayName = "Arcane Prism", Category = BagItemCategory.Relic,
                AccentColor = new Color(0.74f, 0.54f, 0.98f), BaseShape = Shape1x2,
                Description = "Refracts arcane power into nearby Weapons.",
                CritChancePercent = 8f, AttackSpeedPercent = 8f,
                HasAdjacencySynergy = true, SynergyWithCategory = BagItemCategory.Weapon,
                SynergyDamageBonus = 4, SynergyCritPercent = 8f,
                SynergyNote = "+4 DMG & +8% Crit when touching a Weapon"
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
            return _all.Count > 0 ? _all[UnityEngine.Random.Range(0, _all.Count)] : null;
        }
    }
}
