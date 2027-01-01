using DungeonDACN.Inventory;
using UnityEngine;

namespace DungeonDACN.Data
{
    /// <summary>
    /// Synchronizes the CSV-imported ItemDatabase into BagItemCatalog at runtime
    /// so Shop 6x2, Craft Book, Loot Drop, and Grid Inventory all share one
    /// single source of truth imported from Excel/Google Sheets CSV.
    /// Place ItemDatabase.asset in Assets/Resources/Data/ItemDatabase.asset to auto-load in builds.
    /// </summary>
    public static class ItemDatabaseSync
    {
        public static ItemDatabase ActiveDatabase { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void AutoSync()
        {
            var db = Resources.Load<ItemDatabase>("Data/ItemDatabase");
#if UNITY_EDITOR
            if (db == null)
                db = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemDatabase>("Assets/Data/ItemDatabase.asset");
#endif
            if (db == null) return;
            ApplyDatabase(db);
        }

        public static void ApplyDatabase(ItemDatabase db)
        {
            if (db == null || db.items == null) return;
            ActiveDatabase = db;

            for (int i = 0; i < db.items.Count; i++)
            {
                var item = db.items[i];
                if (item == null || string.IsNullOrWhiteSpace(item.id)) continue;

                var existing = BagItemCatalog.Get(item.id);
                if (existing == null)
                {
                    existing = new BagItemDefinition
                    {
                        Id = item.id,
                        DisplayName = string.IsNullOrEmpty(item.itemName) ? item.id : item.itemName,
                        Description = item.description ?? string.Empty,
                        AccentColor = item.GetTierColor(),
                        Category = item.HasTag("Charm") ? BagItemCategory.Charm
                                 : item.HasTag("Relic") ? BagItemCategory.Relic
                                 : BagItemCategory.Weapon
                    };
                    BagItemCatalog.Register(existing);
                }
                else
                {
                    if (!string.IsNullOrEmpty(item.itemName)) existing.DisplayName = item.itemName;
                    if (!string.IsNullOrEmpty(item.description)) existing.Description = item.description;
                    existing.AccentColor = item.GetTierColor();
                }
            }
        }
    }
}
