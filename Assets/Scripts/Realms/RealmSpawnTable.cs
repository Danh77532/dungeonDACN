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

        public int Weight(int type) => type switch
        {
            0=>sword, 1=>bow, 2=>thornback, 3=>twinReaper, 4=>plagueCap, 5=>ironRoller, 6=>duskOwl, _=>0
        };
    }

    public Pool[] pools;
    public GameObject thornback,twinReaper,plagueCap,ironRoller,duskOwl;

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
