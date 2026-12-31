using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using Object=UnityEngine.Object;

public static partial class MapBaker
{
    // Scene chien dich cu con tro toi RealmSession sau khi tach hai bo dieu khien.
    // Gan lai script ngay tren component cu de giu cac lien ket nut UI va panel.
    internal static void BindCampaignManager(Scene scene)
    {
        if(scene.path!=Campaign) throw new System.InvalidOperationException(scene.path);
        var objects=scene.GetRootGameObjects();
        if(objects.Any(o=>o.GetComponentInChildren<GameManager>(true))) return;
        var old=objects.SelectMany(o=>o.GetComponentsInChildren<RealmSession>(true)).Single();
        var script=AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/Scripts/Core/GameManager.cs");
        if(!script || script.GetClass()!=typeof(GameManager)) throw new System.InvalidOperationException("Thieu GameManager");
        var data=new SerializedObject(old);
        data.FindProperty("m_Script").objectReferenceValue=script;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    static void BakeCampaign(GameObject root)
    {
        BindCampaignManager(root.scene);
        var art=root.GetComponent<DungeonScenery>();
        var stone=art.ground;
        var wood=art.wood;
        var sword=root.GetComponentsInChildren<EnemyAI>(true).OrderBy(e=>e.transform.position.x).First();
        var bow=root.GetComponentInChildren<RangedEnemyAI>(true);
        var gate=root.GetComponentInChildren<LockedGate>(true);
        var shrine=root.GetComponentInChildren<CheckpointShrine>(true);
        var chest=root.GetComponentInChildren<Chest>(true);
        foreach(Transform child in root.transform)
            if(child.name.StartsWith("Zone_") || child.name=="RouteGuides" || child.name=="Grid")
                child.gameObject.SetActive(false);
        for(int i=0;i<5;i++)
        {
            var t=Node(root.transform,$"Tang {i+1} - {DungeonRun.Titles[i]}");
            var floor=t.gameObject.AddComponent<BakedFloor>();
            floor.index=i;
            var grid=Node(t,"Grid");
            grid.gameObject.AddComponent<Grid>();
            floor.ground=Object.Instantiate(stone,grid);
            floor.ground.name=stone.name;
            floor.wood=Object.Instantiate(wood,grid);
            floor.wood.name=wood.name;
            DungeonRun.DrawFloor(floor.ground,floor.wood,i,Node(t,"Ruong va den"),shrine,chest);
            floor.architecture=Node(t,"Kien truc - Vom va duoc");
            for(int n=0;n<14;n++)
                Node(floor.architecture,"Vom "+(n+1),6+12*n,n<11?DungeonRun.Elevation(i,n*12):0);
            floor.boss=Node(t,"Boss - Diem xuat hien",141,1);
            floor.exit=Node(t,"Cong ra",155,1.5f);
            DungeonRun.CreateArena(t,i,gate,out floor.arena,out floor.leftDoor,out floor.rightDoor);
            floor.leftDoor.SetActive(false);
            var patrol=Node(t,"Tuan tra");
            floor.guards=new Health[DungeonRun.Posts.Length];
            for(int s=0;s<floor.guards.Length;s++)
            {
                int x=DungeonRun.Posts[s];
                var original=DungeonRun.Ranged(i,s) ? bow.gameObject : sword.gameObject;
                var unit=Put(s<7 ? patrol : floor.arena.transform,original,x,DungeonRun.Elevation(i,x)+.55f,s<7);
                unit.name=(s<7 ? "Linh " : $"Dot {(s-7)/3+1} - ")+s+" "+original.name;
                floor.guards[s]=unit.GetComponent<Health>();
            }
            if(!floor.Valid || floor.guards.Any(h=>!h)) throw new System.Exception(t.name);
            if(i==0) { art.ground=floor.ground; art.wood=floor.wood; }
            else t.gameObject.SetActive(false);
        }
        art.Redraw();
    }

    [MenuItem(Menu+"Xem tang chien dich/1 - Phe tich")] static void First()=>Show(0);
    [MenuItem(Menu+"Xem tang chien dich/2 - Vuc pha le")] static void Second()=>Show(1);
    [MenuItem(Menu+"Xem tang chien dich/3 - Ham mo")] static void Third()=>Show(2);
    [MenuItem(Menu+"Xem tang chien dich/4 - Thap canh")] static void Fourth()=>Show(3);
    [MenuItem(Menu+"Xem tang chien dich/5 - Thanh duong")] static void Fifth()=>Show(4);

    internal static void Show(int index)
    {
        var scene=SceneManager.GetActiveScene();
        if(EditorApplication.isPlayingOrWillChangePlaymode || scene.path!=Campaign) return;
        var root=scene.GetRootGameObjects().FirstOrDefault(r=>r.name=="GOTY_5_Zones");
        if(!root) return;
        var floors=root.GetComponentsInChildren<BakedFloor>(true);
        var f=floors.FirstOrDefault(c=>c.index==index);
        if(!f) return;
        var art=root.GetComponent<DungeonScenery>();
        Undo.RecordObject(art,"Chon tang");
        foreach(var item in floors)
        {
            Undo.RecordObject(item.gameObject,"Chon tang");
            item.gameObject.SetActive(item==f);
        }
        art.ground=f.ground;
        art.wood=f.wood;
        art.Redraw();
        Selection.activeGameObject=f.gameObject;
        EditorSceneManager.MarkSceneDirty(scene);
        SceneView.RepaintAll();
    }
}
