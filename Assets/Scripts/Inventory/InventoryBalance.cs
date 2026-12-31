using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonDACN.Inventory
{
    public enum LootGrade { Grey, Green, Gold, Red }

    [Serializable]
    public sealed class InventoryBalance
    {
        [Serializable]
        public sealed class Row
        {
            public string id, name, description;
            public LootGrade grade;
            public int weight, damage, hp, onHit, proc;
            public float move, attack, crit, knockback, cooldown;

            public void Apply(BagItemDefinition item)
            {
                item.DisplayName = name;
                item.Description = description;
                item.Grade = grade;
                item.AccentColor = ColorFor(grade);
                item.Weight = weight;
                item.BonusDamage = damage;
                item.BonusMaxHp = hp;
                item.BonusMoveSpeed = move;
                item.AttackSpeedPercent = attack;
                item.CritChancePercent = crit;
                item.KnockbackBonus = knockback;
                item.OnHitValue = onHit;
                item.ProcValue = proc;
                item.ProcCooldown = cooldown;
            }
        }

        public Row[] items;
        public int[] rates;
        public static readonly string[] Names = { "Xám", "Xanh lá", "Vàng", "Đỏ" };
        public static Color32 ColorFor(LootGrade grade) => grade switch
        {
            LootGrade.Green => new Color32(67, 202, 105, 255),
            LootGrade.Gold => new Color32(255, 196, 38, 255),
            LootGrade.Red => new Color32(248, 71, 75, 255),
            _ => new Color32(165, 172, 188, 255)
        };

        public static int Depth
        {
            get
            {
                var hub = HubProgressionManager.Instance;
                if (hub) return Mathf.Min(5, hub.CompletedCount + 1);
                return DungeonRun.Current ? Mathf.Clamp(DungeonRun.Floor + 1, 1, 5) : 1;
            }
        }

        public LootGrade GradeAt(int depth, int roll)
        {
            int offset = 4 * (Mathf.Clamp(depth, 1, 5) - 1);
            for (int i = 0; i < 4; i++)
            {
                roll -= rates[offset + i];
                if (roll < 0) return (LootGrade)i;
            }
            return LootGrade.Red;
        }

        // Chon mau truoc, sau do boc theo trong so trong nhom mau do.
        public BagItemDefinition Roll(IReadOnlyList<BagItemDefinition> itemsInGame, int depth)
        {
            var grade = GradeAt(depth, UnityEngine.Random.Range(0, 100));
            int total = 0;
            foreach (var item in itemsInGame)
                if (item.Grade == grade) total += item.Weight;
            int pick = UnityEngine.Random.Range(0, total);
            foreach (var item in itemsInGame)
                if (item.Grade == grade && (pick -= item.Weight) < 0) return item;
            return null;
        }
    }
}
