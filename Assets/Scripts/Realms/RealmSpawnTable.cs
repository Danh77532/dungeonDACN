using UnityEngine;

[CreateAssetMenu(menuName="Dungeon/Realm Spawn Table")]
public sealed class RealmSpawnTable : ScriptableObject
{
    [System.Serializable]
    public class Pool
    {
        [Min(1)] public int mapNumber;
        [Tooltip("Tổng số quái trong cả màn, kể cả tuần tra và tinh anh. Boss được tính riêng.")]
        [Min(0)] public int minEnemies, maxEnemies;
        [Tooltip("Lính 1 điểm. Cung, Nhím, Tê Tê 2 điểm. Tinh anh, Song Liềm, Nấm, Cú 3 điểm.")]
        [Min(0)] public int budget;
        [Min(0)] public int rangedPerWave=1;
        [Min(1)] public float rangedSpacing=12f;
        [Tooltip("0 = không có, 1 hoặc 2 = rương thưởng của nhánh tương ứng")]
        [Range(0,2)] public int cursedWing;
        [Header("Trọng số, 0 để loại khỏi màn")]
        [Min(0)] public int sword, bow, thornback, twinReaper, plagueCap, ironRoller, duskOwl;
        [Header("Trọng số quái Học Viện mới")]
        [Min(0)] public int pike, ashBow, bell, grimoire, duelist, jailer, firepot, mantis, scarab, prism;

        public int Weight(int type) => type switch
        {
            0=>sword, 1=>bow, 2=>thornback, 3=>twinReaper, 4=>plagueCap, 5=>ironRoller, 6=>duskOwl,
            7=>pike, 8=>ashBow, 9=>bell, 10=>grimoire, 11=>duelist, 12=>jailer, 13=>firepot, 14=>mantis, 15=>scarab, 16=>prism,
            _=>0
        };
    }

    public Pool[] pools;
    public GameObject thornback,twinReaper,plagueCap,ironRoller,duskOwl;
    [Header("Prefab quái Học Viện (Assets/Prefabs/Creatures/HocVien/)")]
    public GameObject pike, ashBow, bell, grimoire, duelist, jailer, firepot, mantis, scarab, prism;

#if UNITY_EDITOR
    [ContextMenu("Auto-Fill HocVien Prefabs")]
    void AutoFillHocVienPrefabs()
    {
        const string dir = "Assets/Prefabs/Creatures/HocVien/";
        pike     = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(dir + "06_ThuongVe.prefab");
        ashBow   = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(dir + "07_CungTro.prefab");
        bell     = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(dir + "08_ChuongDong.prefab");
        grimoire = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(dir + "09_SachCam.prefab");
        duelist  = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(dir + "10_SongDao.prefab");
        jailer   = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(dir + "11_NgucTot.prefab");
        firepot  = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(dir + "12_DenLua.prefab");
        mantis   = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(dir + "13_BoNgua.prefab");
        scarab   = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(dir + "14_BoNgoc.prefab");
        prism    = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(dir + "15_LangKinh.prefab");
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.AssetDatabase.SaveAssets();
    }
#endif

    public Pool ForMap(int number)
    {
        // New maps inherit the nearest previous difficulty until a custom row is added.
        Pool best=null;
        foreach(var row in pools)
            if(row!=null && row.mapNumber<=number && (best==null || row.mapNumber>best.mapNumber))
                best=row;
        return best;
    }
}
