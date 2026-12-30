using UnityEditor;
using UnityEngine;
using static CreatureKind;

[CustomEditor(typeof(CreatureEnemy)), CanEditMultipleObjects]
public sealed class CreatureInspector : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        var unit=(CreatureEnemy)target;
        bool mixed=serializedObject.FindProperty("kind").hasMultipleDifferentValues;
        var k=unit.kind;
        string hint=mixed?"Đang chọn nhiều loài.":k switch
        {
            Thornback=>"Nhím gai • Chạm gai mất máu. Quay về phía nhím và bắn F hoặc RB để xuyên giáp.",
            TwinReaper=>"Song liêm • Hai lưỡi liềm liên tiếp quét ở hai độ cao.",
            PlagueCap=>"Nấm độc • Ba vùng khói. Độc kéo dài 4,2 giây sau lần nhiễm cuối.",
            IronRoller=>"Tê tê sắt • Báo hướng, cuộn tròn rồi lăn nhanh. Dừng trước mép vực hoặc tường.",
            DuskOwl=>"Cú pháp sư • Ưu tiên chữa cho đồng minh bị thương, nếu không sẽ bắn ba lông vũ.",
            Caldera=>"Hỏa Sơn • Mưa dung nham và dậm đất. Ở nửa máu, tăng từ 5 lên 7 viên mỗi loạt.",
            _=>"Long Máy • Phun lửa, bắn bom và quét lửa. Ở nửa máu, phun lâu hơn và hồi chiêu nhanh hơn."
        };
        EditorGUILayout.HelpBox(hint+"\nĐặt gốc prefab sát mặt sàn. Vòng xanh là tầm phát hiện.",MessageType.Info);
        Field("maxHealth","Máu tối đa");
        Field("damage",!mixed && k==PlagueCap?"Sát thương mỗi nhịp":"Sát thương");
        Field("moveSpeed","Tốc độ di chuyển");
        Field("sight","Tầm phát hiện");
        if(mixed || k!=Thornback)
        {
            Field("cooldown","Hồi chiêu (giây)");
            Field("warning","Báo đòn (giây)");
        }
        if(mixed || !unit.Boss)Field("patrolRadius","Bán kính tuần tra");
        Field("joinArena","Theo đợt quái");
        if(mixed || unit.joinArena || serializedObject.FindProperty("joinArena").hasMultipleDifferentValues)
        {
            Field("wave","Đợt xuất hiện");
            EditorGUILayout.HelpBox("Chỉ áp dụng giữa hai cửa đấu trường. Nếu chọn quá số đợt của phòng, quái xuất hiện ở đợt cuối. Tắt để hoạt động ngay.", MessageType.None);
        }
        if(mixed || k!=Thornback && k!=PlagueCap)
            Field("reach",mixed?"Tầm kỹ năng":k switch
            {
                IronRoller=>"Quãng lăn", DuskOwl=>"Bán kính hồi máu", Caldera=>"Tầm dậm đất",
                FurnaceDrake=>"Chiều dài lửa", _=>"Tầm lưỡi liềm"
            });
        if(mixed || k==IronRoller || k==TwinReaper || k==Caldera || k==DuskOwl)
            Field("attackSpeed",!mixed && k==IronRoller?"Tốc độ lăn":"Tốc độ đạn");
        if(mixed || k==DuskOwl)Field("healing","Lượng hồi máu");
        serializedObject.ApplyModifiedProperties();
    }

    void Field(string property,string label) =>
        EditorGUILayout.PropertyField(serializedObject.FindProperty(property),new GUIContent(label));
}
