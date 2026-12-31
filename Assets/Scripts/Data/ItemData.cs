using System;
using UnityEngine;

namespace DungeonDACN.Data
{
    public enum ItemTier
    {
        White = 0,  // Trang
        Green = 1,  // Xanh luc
        Blue = 2,   // Xanh duong
        Gold = 3    // Vang
    }

    /// <summary>
    /// ScriptableObject representing a single item imported from CSV (Excel / Google Sheets).
    /// Stored as individual assets inside Assets/Data/Items/.
    /// </summary>
    [CreateAssetMenu(menuName = "DungeonDACN/Data/Item Data", fileName = "ItemData")]
    public class ItemData : ScriptableObject
    {
        [Header("Thong tin co ban")]
        public string id;
        public string itemName;
        [TextArea(2, 4)]
        public string description;

        [Header("Phan loai & Drop")]
        public ItemTier tier = ItemTier.White;
        public string[] tags = Array.Empty<string>();
        [Min(0f)]
        public float dropWeight = 1f;

        [Header("Hieu ung & Hinh anh")]
        public string effectCode;
        public string iconName;
        public Sprite icon;

        public Color GetTierColor() => tier switch
        {
            ItemTier.White => new Color(0.94f, 0.94f, 0.94f),
            ItemTier.Green => new Color(0.28f, 0.90f, 0.42f),
            ItemTier.Blue => new Color(0.32f, 0.68f, 1.00f),
            ItemTier.Gold => new Color(1.00f, 0.82f, 0.22f),
            _ => Color.white
        };

        public string GetTierLabel() => tier switch
        {
            ItemTier.White => "Trắng",
            ItemTier.Green => "Xanh lục",
            ItemTier.Blue => "Xanh dương",
            ItemTier.Gold => "Vàng",
            _ => "Trắng"
        };

        public bool HasTag(string tag)
        {
            if (tags == null || string.IsNullOrWhiteSpace(tag)) return false;
            for (int i = 0; i < tags.Length; i++)
            {
                if (string.Equals(tags[i], tag, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }
    }
}
