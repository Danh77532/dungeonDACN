using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using DungeonDACN.UI;

public sealed class MapWorkshop : EditorWindow
{
    const string key="DungeonDACN.MapWorkshop.Preview";
    [MenuItem("Tools/DungeonDACN/Bake Map/Mo ban chinh sua",false,1)]
    static void Open()
    {
        var w=GetWindow<MapWorkshop>("Bake Map");
        w.minSize=new Vector2(350,330);
    }

    [InitializeOnLoadMethod]
    static void Listen()
    {
        Undo.postprocessModifications+=Modified;
        Undo.undoRedoPerformed+=QueueRefresh;
        EditorApplication.playModeStateChanged+=state=>{
            if(state==PlayModeStateChange.EnteredEditMode) SessionState.EraseInt(key);
            if(state!=PlayModeStateChange.EnteredPlayMode) return;
            int i=SessionState.GetInt(key,-1);
            SessionState.EraseInt(key);
            if(i<0 || !DungeonRun.Current || !MainMenuUI.Instance) return;
            MainMenuUI.Instance.HideMenuAndStartGame();
            if(i!=DungeonRun.Floor) DungeonRun.Current.ChangeFloor(i);
        };
    }

    static UndoPropertyModification[] Modified(UndoPropertyModification[] changes)
    {
        if(!Application.isPlaying && changes.Any(c=>c.currentValue.target is Transform ||
            c.currentValue.target is RealmMachine || c.currentValue.target is GameObject)) QueueRefresh();
        return changes;
    }

    static void QueueRefresh()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) return;
        EditorApplication.delayCall-=Refresh;
        EditorApplication.delayCall+=Refresh;
    }
    static void Refresh()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) return;
        foreach(var r in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if(r.TryGetComponent<RealmMap>(out var m) && m.GetComponentInChildren<BakedRealm>()) m.RefreshPreview();
            if(r.TryGetComponent<DungeonScenery>(out var d) && d.ground && d.ground.GetComponentInParent<BakedFloor>()) d.Redraw();
        }
        EditorApplication.QueuePlayerLoopUpdate();
    }

    void OnHierarchyChange()=>Repaint();
    void OnGUI()
    {
        var scene=SceneManager.GetActiveScene();
        using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
        {
            EditorGUILayout.LabelField("PHONG NGHI  /  5 MAP",EditorStyles.boldLabel);
            foreach(var file in RealmLayout.Scenes)
                if(GUILayout.Button(file) && Load(file)) GUIUtility.ExitGUI();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("CHIEN DICH  /  LEVEL_01_GOTY",EditorStyles.boldLabel);
            using(new EditorGUILayout.HorizontalScope())
                for(int i=0;i<5;i++)
                    if(GUILayout.Button("Tang "+(i+1)) && Load("Level_01_GOTY")) { MapBaker.Show(i); GUIUtility.ExitGUI(); }
            EditorGUILayout.Space();
            if(!scene.isLoaded) return;
            var roots=scene.GetRootGameObjects();
            var floor=roots.Select(o=>o.GetComponentInChildren<BakedFloor>()).FirstOrDefault(o=>o);
            var realm=roots.Select(o=>o.GetComponentInChildren<BakedRealm>()).FirstOrDefault(o=>o);
            if(floor)
            {
                EditorGUILayout.LabelField("Tang "+(floor.index+1)+"   /   "+DungeonRun.Titles[floor.index]);
                using(new EditorGUILayout.HorizontalScope())
                {
                    Pick("San",floor.ground);
                    Pick("Buc",floor.wood);
                    Pick("Vom",floor.architecture);
                    Pick("Boss",floor.boss);
                    Pick("Cong",floor.exit);
                }
                EditorGUILayout.HelpBox("Dung Tile Palette de ve san. Keo cac moc trong Hierarchy de doi vi tri. Play thu dung tang dang xem, bo qua menu.",MessageType.Info);
                if(GUILayout.Button("Chay thu tang dang xem") && Save())
                {
                    SessionState.SetInt(key,floor.index);
                    EditorApplication.EnterPlaymode();
                }
            }
            else if(realm)
            {
                using(new EditorGUILayout.HorizontalScope())
                {
                    Pick("San va buc",realm.terrain);
                    Pick("Nen",realm.middle);
                    Pick("Bay",realm.hazards.parent);
                    Pick("Cong",realm.exit);
                    if(scene.name==RealmLayout.Scenes[4]) Pick("Boss",realm.GetComponentInParent<RealmMap>().boss);
                }
                EditorGUILayout.HelpBox("Keo doi tuong cha Ground / OneWay de di chuyen ca hinh va va cham. Nhan Ctrl+D de nhan doi. Quai theo dot dang an cho den khi kich hoat.",MessageType.Info);
            }
            else EditorGUILayout.HelpBox("Chon map can sua o tren.",MessageType.Info);
            if((realm || floor) && GUILayout.Button("Luu scene hien tai")) Save();
        }
    }

    static void Pick(string title,Component c)
    {
        if(!c || !GUILayout.Button(title)) return;
        Selection.activeGameObject=c.gameObject;
        EditorGUIUtility.PingObject(c.gameObject);
    }

    static bool Save()
    {
        var s=SceneManager.GetActiveScene();
        return !s.isDirty || EditorSceneManager.SaveScene(s);
    }
    static bool Load(string name)
    {
        string path="Assets/Scenes/"+name+".unity";
        if(SceneManager.GetActiveScene().path==path) return true;
        if(PrefabStageUtility.GetCurrentPrefabStage()!=null || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
        EditorSceneManager.OpenScene(path);
        return true;
    }
}
