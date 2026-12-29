using UnityEngine;

[CreateAssetMenu(fileName = "EnemyCombatProfile", menuName = "DungeonDACN/Enemy Combat Profile")]
public sealed class EnemyCombatProfile : ScriptableObject
{
    [Header("Danh tinh va sinh luc")]
    public string enemyName = "Linh";
    [Min(1)] public int baseMaxHealth = 40;
    public bool isElite;

    [Header("Sat thuong co dinh va ti le mau toi da cua muc tieu")]
    [Min(0f)] public float baseFlatDamage = 8f;
    [Range(0f, 0.25f)] public float percentMaxHpDamage;

    [Header("He so di chuyen va thoi gian hoi don")]
    [Min(0f)] public float moveSpeedMultiplier = 1f;
    [Min(0.05f)] public float attackCooldownMultiplier = 1f;

#if UNITY_EDITOR
    [UnityEditor.MenuItem("Tools/DungeonDACN/Tao ho so quai con thieu")]
    public static void CreateDefaults()
    {
        const string folder = "Assets/Resources/Combat";
        if (!UnityEditor.AssetDatabase.IsValidFolder(folder))
            UnityEditor.AssetDatabase.CreateFolder("Assets/Resources", "Combat");
        Create("Normal", "Lính", 40, 8, 0);
        Create("Elite", "Tinh Anh", 90, 12, .03f, true);
        Create("Boss", "Chúa tầng", 450, 16, .05f);

        void Create(string id, string title, int hp, float flat, float percent, bool elite = false)
        {
            string path = folder + "/" + id + ".asset";
            if (UnityEditor.AssetDatabase.LoadMainAssetAtPath(path)) return;
            var asset = CreateInstance<EnemyCombatProfile>();
            asset.enemyName = title;
            asset.baseMaxHealth = hp;
            asset.baseFlatDamage = flat;
            asset.percentMaxHpDamage = percent;
            asset.isElite = elite;
            asset.moveSpeedMultiplier = elite ? 1.1f : 1f;
            asset.attackCooldownMultiplier = elite ? .9f : 1f;
            UnityEditor.AssetDatabase.CreateAsset(asset, path);
            UnityEditor.AssetDatabase.SaveAssetIfDirty(asset);
        }
    }
#endif
}
