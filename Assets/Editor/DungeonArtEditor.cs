using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public static class DungeonArtEditor
{
    [MenuItem("Tools/DungeonDACN/Trang tri nam khu")]
    static void Apply()
    {
        var scene=SceneManager.GetActiveScene();
        if (scene.path!="Assets/Scenes/Level_01_GOTY.unity" || scene.isDirty ||
            SceneManager.sceneCount!=1 || PrefabStageUtility.GetCurrentPrefabStage()!=null ||
            EditorApplication.isPlayingOrWillChangePlaymode) return;
        var root=scene.GetRootGameObjects().Single(g=>g.name=="GOTY_5_Zones");
        var maps=root.GetComponentsInChildren<Tilemap>();
        var floor=maps.Single(m=>m.name=="Tilemap_Ground");
        var deck=maps.Single(m=>m.name=="Tilemap_OneWay");
        var art=root.GetComponent<DungeonScenery>();
        if (!art) art=Undo.AddComponent<DungeonScenery>(root);
        Undo.RecordObject(art,"Ve kien truc");
        art.ground=floor;
        art.wood=deck;
        foreach(var map in maps)
        {
            var renderer=map.GetComponent<TilemapRenderer>();
            if (!renderer || !map.name.StartsWith("Tilemap_")) continue;
            Undo.RecordObject(renderer,"An hinh cu");
            renderer.enabled=false;
        }
        Undo.FlushUndoRecordObjects();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject=root;
    }
}
