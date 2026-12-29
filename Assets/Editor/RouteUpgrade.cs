using System.Linq;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public static class RouteUpgrade
{
    static GameObject Node(Transform parent,string name,float x,float y)
    {
        var obj=new GameObject(name);
        obj.transform.SetParent(parent,false);
        obj.transform.localPosition=new Vector3(x,y,0);
        return obj;
    }

    static SpriteRenderer Bar(Transform parent,float x,float y,float w,float h,float angle,Color color,int order)
    {
        var sr=Node(parent,"Net",x,y).AddComponent<SpriteRenderer>();
        sr.sprite=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        sr.color=color;
        sr.sortingOrder=order;
        var size=sr.sprite.bounds.size;
        sr.transform.localScale=new Vector3(w/size.x,h/size.y,1);
        sr.transform.localRotation=Quaternion.Euler(0,0,angle);
        return sr;
    }

    static RouteGuide Sign(Transform root,string message,float x,float y,Vector2 dir,float width)
    {
        var guide=Node(root,message,x,y).AddComponent<RouteGuide>();
        var t=guide.transform;
        guide.direction=dir;
        var pivot=Node(t,"Mui ten",0,-0.72f).transform;
        pivot.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg);
        guide.arrow=new[]{
            Bar(pivot,-0.08f,0,0.56f,0.11f,0,Color.yellow,15),
            Bar(pivot,0.15f,0.12f,0.4f,0.12f,-40,Color.yellow,15),
            Bar(pivot,0.15f,-0.12f,0.4f,0.12f,40,Color.yellow,15)};
        var light=pivot.gameObject.AddComponent<Light2D>();
        light.lightType=Light2D.LightType.Point;
        light.color=new Color(1,0.68f,0.13f);
        light.pointLightOuterRadius=1.25f;
        light.intensity=1.65f;
        if (width<=0) return guide;
        Bar(t,0,0,width,0.86f,0,new Color(0.03f,0.045f,0.09f,0.94f),13);
        var text=new GameObject("Chi dan",typeof(RectTransform)).AddComponent<TextMeshPro>();
        text.transform.SetParent(t,false);
        text.rectTransform.sizeDelta=new Vector2(width-0.15f,0.77f);
        text.alignment=TextAlignmentOptions.Center;
        text.fontSize=5.3f;
        text.enableAutoSizing=true;
        text.fontSizeMin=3;
        text.fontSizeMax=5.3f;
        text.sortingOrder=16;
        text.color=new Color(1,0.9f,0.65f);
        text.text=message;
        guide.label=text;
        return guide;
    }

    [MenuItem("Tools/DungeonDACN/Mo duong tat va noi mep vuc")]
    static void Apply()
    {
        var scene=SceneManager.GetActiveScene();
        if (scene.path!="Assets/Scenes/Level_01_GOTY.unity" || scene.isDirty ||
            SceneManager.sceneCount!=1 || EditorApplication.isPlayingOrWillChangePlaymode ||
            PrefabStageUtility.GetCurrentPrefabStage()!=null) return;
        var map=GameObject.Find("GOTY_5_Zones").transform;
        if (map.Find("RouteGuides")) return;
        var root=Node(map,"RouteGuides",0,0).transform;
        Undo.RegisterCreatedObjectUndo(root.gameObject,"Chi dan");
        var floor=map.GetComponentsInChildren<Tilemap>().Single(m=>m.name=="Tilemap_Ground");
        Undo.RegisterCompleteObjectUndo(floor,"Noi mep vuc");
        foreach(int x in new[]{43,44,55,60,71,72})
        {
            int source=x<55?38:x<71?57:74;
            for(int y=-1;y>=(x<55?-2:x<71?-3:-5);y--)
            {
                var a=new Vector3Int(source,y,0);
                floor.SetTile(new TileChangeData(new Vector3Int(x,y,0),floor.GetTile(a),
                    floor.GetColor(a),floor.GetTransformMatrix(a)),true);
            }
        }
        foreach(var platform in map.GetComponentsInChildren<MovingPlatform>())
        {
            using var so=new SerializedObject(platform);
            so.FindProperty("moveSpeed").floatValue=2.15f;
            so.FindProperty("waitAtPoint").floatValue=0.85f;
            var points=so.FindProperty("waypoints");
            bool west=platform.name.EndsWith("West");
            for(int i=0;i<2;i++)
            {
                var point=(Transform)points.GetArrayElementAtIndex(i).objectReferenceValue;
                Undo.RecordObject(point,"Diem dung");
                point.position=new Vector3((west?47:63)+6*i,-0.2f,0);
            }
            so.ApplyModifiedProperties();
            var t=platform.transform;
            Undo.RecordObject(t,"Buc rong");
            t.localScale=new Vector3(8,5,1);
            t.position=new Vector3(west?47:63,-0.2f,0);
            PrefabUtility.RecordPrefabInstancePropertyModifications(t);
        }
        var shrine=Object.Instantiate(GameObject.Find("Checkpoint_01"),root);
        shrine.name="Checkpoint_Abyss";
        shrine.transform.position=new Vector3(37.8f,0.6f,0);
        Sign(root,"[S + SPACE]  Xuống hầm",21,2.65f,Vector2.down,7);
        Sign(root,"Xuống tiếp",21,-2.65f,Vector2.down,3.8f);
        Sign(root,"Lối tắt",24,-7.25f,Vector2.right,3.3f);
        Sign(root,"[E]  Gạt cần",30,-7.35f,Vector2.down,3.6f);
        Sign(root,"Chờ bục tới gần",43,3.2f,Vector2.right,5.6f);
        Sign(root,"Qua bờ",59,3.65f,Vector2.right,3.5f);
        var door=Sign(root,"Gạt cần bên trái",34.65f,-7.42f,Vector2.down,5.1f);
        door.gate=GameObject.Find("ShortcutGate");
        door.destination=Node(root,"TowerExit",81,1).transform;
        door.cam=map.GetComponentInChildren<CinemachineCamera>();
        var box=door.gameObject.AddComponent<BoxCollider2D>();
        box.isTrigger=true;
        box.offset=new Vector2(0,-1.6f);
        box.size=new Vector2(2.5f,2);
        door.passage=Node(root,"Loi vao",34.65f,-8.85f);
        var entry=door.passage.transform;
        Bar(entry,0,0,1.65f,2.3f,0,new Color(0.06f,0.1f,0.2f),0);
        foreach(int side in new[]{-1,1})
        {
            Bar(entry,side*0.8f,-0.1f,0.14f,2.1f,0,Color.cyan,1);
            Bar(entry,side*0.4f,1.15f,0.92f,0.14f,-side*30,Color.cyan,1);
        }
        door.passage.SetActive(false);
        Undo.FlushUndoRecordObjects();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }
}
