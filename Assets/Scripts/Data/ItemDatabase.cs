using System.Collections.Generic;
using UnityEngine;

namespace DungeonDACN.Data
{
    /// <summary>
    /// Central ScriptableObject database holding the list of all imported ItemData assets.
    /// Runtime systems (Shop, Loot Drop, Fusion/Craft) reference this asset directly
    /// instead of calling Resources.Load repeatedly.
    /// </summary>
    [CreateAssetMenu(menuName = "DungeonDACN/Data/Item Database", fileName = "ItemDatabase")]
    public class ItemDatabase : ScriptableObject
    {
        public List<ItemData> items = new();

        readonly Dictionary<string, ItemData> _lookup = new();
        bool _lookupBuilt;

        void EnsureLookup()
        {
            if (_lookupBuilt) return;
            _lookupBuilt = true;
            _lookup.Clear();
            foreach (var item in items)
            {
                if (item != null && !string.IsNullOrWhiteSpace(item.id))
                    _lookup[item.id] = item;
            }
        }

        public void InvalidateCache() => _lookupBuilt = false;

        public ItemData GetById(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            EnsureLookup();
            return _lookup.TryGetValue(id, out var data) ? data : null;
        }

        public List<ItemData> GetByTier(ItemTier tier)
        {
            var result = new List<ItemData>();
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null && items[i].tier == tier)
                    result.Add(items[i]);
            }
            return result;
        }

        public List<ItemData> GetByTag(string tag)
        {
            var result = new List<ItemData>();
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null && items[i].HasTag(tag))
                    result.Add(items[i]);
            }
            return result;
        }

        public ItemData RollWeightedRandom(List<ItemData> pool = null)
        {
            var list = pool ?? items;
            if (list == null || list.Count == 0) return null;

            float totalWeight = 0f;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null && list[i].dropWeight > 0f)
                    totalWeight += list[i].dropWeight;
            }

            if (totalWeight <= 0f)
                return list[Random.Range(0, list.Count)];

            float roll = Random.Range(0f, totalWeight);
            float acc = 0f;
            for (int i = 0; i < list.Count; i++)
            {
                var item = list[i];
                if (item == null || item.dropWeight <= 0f) continue;
                acc += item.dropWeight;
                if (roll <= acc) return item;
            }
            return list[list.Count - 1];
        }

        public ItemData RollByTier(ItemTier tier)
        {
            var pool = GetByTier(tier);
            return RollWeightedRandom(pool);
        }
    }
}
