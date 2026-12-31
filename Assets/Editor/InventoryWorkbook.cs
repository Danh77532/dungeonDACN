using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;
using DungeonDACN.Inventory;
using UnityEditor;
using UnityEngine;

public sealed class InventoryWorkbook : EditorWindow
{
    public const string Source = "Assets/GameData/VatPham.xlsx";
    const string Target = "Assets/Resources/InventoryBalance.json";
    InventoryBalance data;
    string search = "", status;
    int grade;
    Vector2 scroll;
    bool failed;

    [MenuItem("Tools/DungeonDACN/Quan ly vat pham (Excel)")]
    static void Open()
    {
        var window = GetWindow<InventoryWorkbook>("Kho vật phẩm");
        window.minSize = new Vector2(660, 450);
        window.Show();
    }

    void OnEnable()
    {
        var file = AssetDatabase.LoadAssetAtPath<TextAsset>(Target);
        if (file) data = JsonUtility.FromJson<InventoryBalance>(file.text);
    }

    void OnGUI()
    {
        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("HỌC VIỆN   /   KHO VẬT PHẨM", EditorStyles.boldLabel);
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Mo bang Excel", GUILayout.Height(27)))
                EditorUtility.OpenWithDefaultApp(Path.GetFullPath(Source));
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            if (GUILayout.Button("Nhap va ap dung", GUILayout.Height(27)))
            {
                try
                {
                    data = Import();
                    failed = false;
                    status = "Đã cập nhật 30 vật phẩm và 5 mức sâu. Bấm Play để dùng dữ liệu mới.";
                }
                catch (Exception e) { failed = true; status = "Không thể nhập. " + e.Message; }
            }
        }
        EditorGUILayout.HelpBox(status ?? "Sửa hai trang VatPham và TiLe, lưu Excel rồi nhập lại. Giữ nguyên mã, loại và tiêu đề.", failed ? MessageType.Error : MessageType.Info);
        if (data == null) return;
        EditorGUILayout.LabelField("TỈ LỆ RƠI THEO ĐỘ SÂU (%)", EditorStyles.boldLabel);
        using (new EditorGUILayout.HorizontalScope())
        {
            GUILayout.Label("Độ sâu", GUILayout.Width(90));
            foreach (var name in InventoryBalance.Names) GUILayout.Label(name, EditorStyles.boldLabel, GUILayout.Width(108));
        }
        for (int i = 0; i < 5; i++)
        {
            using var line = new EditorGUILayout.HorizontalScope();
            GUILayout.Label((i + 1).ToString(), GUILayout.Width(90));
            for (int j = 0; j < 4; j++)
            {
                int n = data.rates[i * 4 + j];
                var r = GUILayoutUtility.GetRect(108, 18, GUILayout.Width(108));
                EditorGUI.DrawRect(new Rect(r.x, r.y + 5, n, 8), InventoryBalance.ColorFor((LootGrade)j));
                GUI.Label(new Rect(r.x + 74, r.y, 33, 18), n + "%");
            }
        }
        EditorGUILayout.Space();
        using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
        {
            GUILayout.Label("Tìm tên hoặc mã", GUILayout.Width(110));
            search = EditorGUILayout.TextField(search, EditorStyles.toolbarSearchField);
            grade = EditorGUILayout.Popup(grade, new[] { "Tất cả", "Xám", "Xanh lá", "Vàng", "Đỏ" }, GUILayout.Width(100));
        }
        scroll = EditorGUILayout.BeginScrollView(scroll);
        foreach (var row in data.items)
        {
            if (grade != 0 && (int)row.grade != grade - 1) continue;
            if ((row.id + " " + row.name).IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0) continue;
            using var line = new EditorGUILayout.HorizontalScope(EditorStyles.helpBox);
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/InventoryIcons/" + row.id + ".png");
            GUILayout.Label(icon, GUILayout.Width(36), GUILayout.Height(36));
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(182)))
            {
                GUILayout.Label(row.name, EditorStyles.boldLabel);
                GUILayout.Label(row.id, EditorStyles.miniLabel);
            }
            EditorGUI.DrawRect(GUILayoutUtility.GetRect(7, 36, GUILayout.Width(7)), InventoryBalance.ColorFor(row.grade));
            GUILayout.Label(InventoryBalance.Names[(int)row.grade], GUILayout.Width(63));
            using (new EditorGUILayout.VerticalScope())
            {
                GUILayout.Label($"Trọng số {row.weight}    •    Công +{row.damage}    •    Máu +{row.hp}");
                GUILayout.Label($"Tốc đánh {row.attack}%    •    Chí mạng {row.crit}%    •    Tốc chạy +{row.move}", EditorStyles.miniLabel);
            }
        }
        EditorGUILayout.EndScrollView();
    }

    // Chi doc gia tri cua hai trang tinh. Khong chay cong thuc, macro hay lien ket ngoai.
    static readonly XNamespace Ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    static XDocument Read(ZipArchive zip, string path)
    {
        var entry = zip.GetEntry(path);
        if (entry == null || entry.Length > 4 * 1024 * 1024) throw new InvalidDataException("Kiểm tra " + path);
        using var input = entry.Open();
        using var reader = System.Xml.XmlReader.Create(input, new System.Xml.XmlReaderSettings { DtdProcessing = System.Xml.DtdProcessing.Prohibit, XmlResolver = null });
        return XDocument.Load(reader);
    }

    static Dictionary<string, string> Sheet(ZipArchive zip, string name, string[] strings)
    {
        var sheet = Read(zip, "xl/workbook.xml").Descendants(Ns+"sheet").SingleOrDefault(e => (string)e.Attribute("name") == name);
        if (sheet == null) throw new InvalidDataException("Thiếu trang " + name);
        var id = sheet.Attributes().Single(a => a.Name.LocalName == "id").Value;
        var rel = Read(zip, "xl/_rels/workbook.xml.rels").Root.Elements().Single(e => (string)e.Attribute("Id") == id);
        string target = (string)rel.Attribute("Target");
        string path = target.StartsWith("/") ? target.Substring(1) : "xl/" + target;
        var cells = new Dictionary<string, string>();
        foreach (var cell in Read(zip, path).Descendants(Ns+"c"))
        {
            string key = (string)cell.Attribute("r");
            if (cell.Element(Ns+"f") != null) throw new InvalidDataException($"{name} {key} cần giá trị, không dùng công thức.");
            string value = (string)cell.Element(Ns+"v") ?? "";
            switch ((string)cell.Attribute("t"))
            {
                case "s": value = strings[int.Parse(value)]; break;
                case "inlineStr": value = string.Concat(cell.Descendants(Ns+"t").Select(t => t.Value)); break;
            }
            if (!string.IsNullOrWhiteSpace(value)) cells.Add(key, value.Trim());
        }
        return cells;
    }

    public static InventoryBalance Parse(string path)
    {
        using var file = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var zip = new ZipArchive(file, ZipArchiveMode.Read);
        var strings = zip.GetEntry("xl/sharedStrings.xml") == null ? Array.Empty<string>() :
            Read(zip, "xl/sharedStrings.xml").Descendants(Ns+"si").Select(s => string.Concat(s.Descendants(Ns+"t").Select(t => t.Value))).ToArray();
        var cells = Sheet(zip, "VatPham", strings);
        var rates = Sheet(zip, "TiLe", strings);
        var result = new InventoryBalance { items = new InventoryBalance.Row[30], rates = new int[20] };
        string Cell(string key) => cells.TryGetValue(key, out var value) ? value : throw new InvalidDataException("Thiếu ô " + key);
        float Number(string key, int max = 1000, bool integer = false)
        {
            if (!float.TryParse(Cell(key), NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ||
                !(v >= 0 && v <= max) || (integer && v != Mathf.Floor(v)))
                throw new InvalidDataException("Giá trị không hợp lệ ở ô " + key);
            return v;
        }
        int Int(string key, int max = 1000) => (int)Number(key, max, true);
        string[] headers = { "Mã","Vật phẩm","Độ hiếm","Trọng số","Sát thương","Máu","Tốc chạy","Tốc đánh %","Chí mạng %","Đẩy lùi","Khi đánh","Định kỳ","Hồi (giây)","Loại gốc","Mô tả" };
        for (int j = 0; j < headers.Length; j++)
            if (Cell(((char)('A'+j))+"2") != headers[j]) throw new InvalidDataException("Sai cột " + headers[j]);
        var ids = new HashSet<string>();
        if (cells.Keys.Any(k => k.StartsWith("A") && int.Parse(k.Substring(1)) > 32))
            throw new InvalidDataException("Cần đúng 30 mã vật phẩm.");
        for (int i = 3; i <= 32; i++)
        {
            string id = Cell("A"+i);
            var def = BagItemCatalog.Get(id);
            int g = Array.IndexOf(InventoryBalance.Names, Cell("C"+i));
            if (def == null || !ids.Add(id) || g < 0 || Int("D"+i) == 0 || Cell("B"+i).Length > 28)
                throw new InvalidDataException("Kiểm tra mã, tên, màu và trọng số dòng " + i);
            var row = new InventoryBalance.Row {
                id=id, name=Cell("B"+i), grade=(LootGrade)g, weight=Int("D"+i),
                damage=Int("E"+i), hp=Int("F"+i), move=Number("G"+i,10), attack=Number("H"+i,75),
                crit=Number("I"+i,100), knockback=Number("J"+i,30), onHit=Int("K"+i),
                proc=Int("L"+i), cooldown=Number("M"+i), description=Cell("O"+i)
            };
            if ((def.OnHitEffect == OnHitEffectType.None && row.onHit != 0) ||
                (def.ProcEffect == ProcEffectType.None ? row.proc != 0 || row.cooldown != 0 : row.cooldown < .5f))
                throw new InvalidDataException("Chỉ số hiệu ứng không phù hợp ở dòng " + i);
            result.items[i-3] = row;
        }
        if (result.items.Select(r => r.grade).Distinct().Count() != 4) throw new InvalidDataException("Mỗi màu cần ít nhất một món.");
        cells = rates;
        for (int j = 0; j < 4; j++)
            if (Cell(((char)('B'+j))+"2") != InventoryBalance.Names[j]) throw new InvalidDataException("Sai thứ tự màu ở TiLe.");
        for (int i = 0; i < 5; i++)
        {
            int sum = 0;
            for (int j = 0; j < 4; j++)
            {
                int value = Int(((char)('B'+j)).ToString()+(i+3),100);
                result.rates[i*4+j] = value;
                sum += value;
            }
            if (Int("A"+(i+3)) != i+1 || sum != 100)
                throw new InvalidDataException($"TiLe dòng {i+3} cần đúng độ sâu và tổng 100%.");
        }
        return result;
    }

    public static InventoryBalance Import()
    {
        var balance = Parse(Source);
        File.WriteAllText(Target, JsonUtility.ToJson(balance, true), new System.Text.UTF8Encoding(false));
        AssetDatabase.ImportAsset(Target, ImportAssetOptions.ForceSynchronousImport);
        return balance;
    }
}
