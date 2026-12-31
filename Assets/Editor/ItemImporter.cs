using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using DungeonDACN.Data;
using DungeonDACN.Inventory;
using UnityEditor;
using UnityEngine;

namespace DungeonDACN.EditorTools
{
    /// <summary>
    /// CSV -> ScriptableObject importer for Excel / Google Sheets balancing workflow.
    /// Columns: id,itemName,description,tier,tags,dropWeight,effectCode,iconName
    /// Menu: Tools > Import Items from CSV
    /// </summary>
    public static class ItemImporter
    {
        const string ItemsFolder = "Assets/Data/Items";
        const string DatabasePath = "Assets/Data/ItemDatabase.asset";
        const string SampleCsvPath = "Assets/Data/items_export.csv";

        [MenuItem("Tools/Import Items from CSV")]
        public static void ImportFromCsv()
        {
            string csvPath = EditorUtility.OpenFilePanel("Chọn file CSV vật phẩm (UTF-8)", Application.dataPath, "csv");
            if (string.IsNullOrEmpty(csvPath)) return;

            EnsureFolders();

            string[] lines = File.ReadAllLines(csvPath, Encoding.UTF8);
            if (lines.Length < 2)
            {
                EditorUtility.DisplayDialog("Lỗi CSV", "File CSV rỗng hoặc thiếu dòng tiêu đề.", "OK");
                return;
            }

            var db = LoadOrCreateDatabase();
            db.items.Clear();

            int created = 0;
            int updated = 0;
            int skipped = 0;

            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line)) continue;

                var cols = ParseCsvLine(line);
                if (cols.Count < 4)
                {
                    skipped++;
                    Debug.LogWarning($"[ItemImporter] Bỏ qua dòng {i + 1}: thiếu cột.");
                    continue;
                }

                string id = GetCol(cols, 0).Trim();
                if (string.IsNullOrEmpty(id))
                {
                    skipped++;
                    continue;
                }

                string assetPath = $"{ItemsFolder}/{id}.asset";
                var item = AssetDatabase.LoadAssetAtPath<ItemData>(assetPath);
                bool isNew = item == null;
                if (isNew)
                {
                    item = ScriptableObject.CreateInstance<ItemData>();
                    AssetDatabase.CreateAsset(item, assetPath);
                    created++;
                }
                else
                {
                    updated++;
                }

                item.id = id;
                item.itemName = GetCol(cols, 1).Trim();
                item.description = GetCol(cols, 2).Trim();
                item.tier = ParseTier(GetCol(cols, 3));

                string rawTags = GetCol(cols, 4).Trim();
                item.tags = string.IsNullOrEmpty(rawTags)
                    ? Array.Empty<string>()
                    : rawTags.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
                for (int t = 0; t < item.tags.Length; t++)
                    item.tags[t] = item.tags[t].Trim();

                string weightStr = GetCol(cols, 5).Trim();
                item.dropWeight = float.TryParse(weightStr, NumberStyles.Float, CultureInfo.InvariantCulture, out float w)
                    ? Mathf.Max(0f, w)
                    : 1f;

                item.effectCode = GetCol(cols, 6).Trim();
                item.iconName = GetCol(cols, 7).Trim();

                if (!string.IsNullOrEmpty(item.iconName))
                {
                    var sprite = Resources.Load<Sprite>($"InventoryIcons/{item.iconName}");
                    if (sprite != null) item.icon = sprite;
                }

                EditorUtility.SetDirty(item);
                db.items.Add(item);
            }

            db.InvalidateCache();
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeObject = db;
            EditorGUIUtility.PingObject(db);

            EditorUtility.DisplayDialog(
                "Import CSV hoàn tất",
                $"Tạo mới: {created}\nCập nhật: {updated}\nBỏ qua: {skipped}\nTổng trong ItemDatabase: {db.items.Count}",
                "OK");
        }

        [MenuItem("Tools/Export Items to Sample CSV")]
        public static void ExportSampleCsv()
        {
            EnsureFolders();
            var sb = new StringBuilder();
            sb.AppendLine("id,itemName,description,tier,tags,dropWeight,effectCode,iconName");

            var all = BagItemCatalog.All;
            for (int i = 0; i < all.Count; i++)
            {
                var d = all[i];
                if (d == null) continue;
                int tier = i % 4;
                string tierName = ((ItemTier)tier).ToString();
                string tags = d.Category.ToString();
                if (d.OnHitEffect != OnHitEffectType.None)
                    tags += ";" + d.OnHitEffect;

                float weight = tier switch
                {
                    0 => 50f,
                    1 => 30f,
                    2 => 15f,
                    _ => 5f
                };

                string effectCode = d.OnHitEffect != OnHitEffectType.None
                    ? $"{d.OnHitEffect}:{d.OnHitValue}"
                    : (d.BonusDamage > 0 ? $"DMG:+{d.BonusDamage}" : string.Empty);

                sb.AppendLine(string.Join(",",
                    EscapeCsv(d.Id),
                    EscapeCsv(d.DisplayName),
                    EscapeCsv(d.Description),
                    tierName,
                    EscapeCsv(tags),
                    weight.ToString(CultureInfo.InvariantCulture),
                    EscapeCsv(effectCode),
                    EscapeCsv(d.Id)));
            }

            File.WriteAllText(SampleCsvPath, sb.ToString(), new UTF8Encoding(true));
            AssetDatabase.Refresh();

            var csvAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(SampleCsvPath);
            if (csvAsset != null)
            {
                Selection.activeObject = csvAsset;
                EditorGUIUtility.PingObject(csvAsset);
            }

            EditorUtility.DisplayDialog(
                "Xuất CSV mẫu hoàn tất",
                $"Đã xuất {all.Count} vật phẩm ra:\n{SampleCsvPath}\n\nBạn có thể mở bằng Excel / Google Sheets để chỉnh sửa rồi Import lại bằng Tools → Import Items from CSV.",
                "OK");
        }

        static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Data"))
                AssetDatabase.CreateFolder("Assets", "Data");
            if (!AssetDatabase.IsValidFolder(ItemsFolder))
                AssetDatabase.CreateFolder("Assets/Data", "Items");
        }

        static ItemDatabase LoadOrCreateDatabase()
        {
            var db = AssetDatabase.LoadAssetAtPath<ItemDatabase>(DatabasePath);
            if (db == null)
            {
                db = ScriptableObject.CreateInstance<ItemDatabase>();
                AssetDatabase.CreateAsset(db, DatabasePath);
            }
            return db;
        }

        static ItemTier ParseTier(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return ItemTier.White;
            string s = raw.Trim();
            if (int.TryParse(s, out int n))
                return (ItemTier)Mathf.Clamp(n, 0, 3);
            if (Enum.TryParse(s, true, out ItemTier parsed))
                return parsed;

            string lower = s.ToLowerInvariant();
            if (lower.Contains("lục") || lower.Contains("luc") || lower.Contains("green") || lower.Contains("uncommon"))
                return ItemTier.Green;
            if (lower.Contains("dương") || lower.Contains("duong") || lower.Contains("lam") || lower.Contains("blue") || lower.Contains("rare"))
                return ItemTier.Blue;
            if (lower.Contains("vàng") || lower.Contains("vang") || lower.Contains("gold") || lower.Contains("legendary"))
                return ItemTier.Gold;
            return ItemTier.White;
        }

        static string GetCol(List<string> cols, int index) => index < cols.Count ? cols[index] : string.Empty;

        static string EscapeCsv(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            if (value.Contains(",") || value.Contains("\"") || value.Contains("\n"))
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            return value;
        }

        static List<string> ParseCsvLine(string line)
        {
            var result = new List<string>();
            var current = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"')
                        {
                            current.Append('"');
                            i++;
                        }
                        else
                        {
                            inQuotes = false;
                        }
                    }
                    else
                    {
                        current.Append(c);
                    }
                }
                else
                {
                    if (c == '"')
                        inQuotes = true;
                    else if (c == ',')
                    {
                        result.Add(current.ToString());
                        current.Clear();
                    }
                    else
                    {
                        current.Append(c);
                    }
                }
            }
            result.Add(current.ToString());
            return result;
        }
    }
}
