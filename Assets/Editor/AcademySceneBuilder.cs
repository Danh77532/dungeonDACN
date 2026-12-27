using System;
using System.Linq;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Dung hai canh rieng. Khong luu thay doi vao canh chien dich.
public static class AcademySceneBuilder
{
    const string Campaign="Assets/Scenes/Level_01_GOTY.unity";
    const string Intro="Assets/Scenes/StoryIntro.unity";
    const string Tower="Assets/Scenes/TowerHardMode.unity";

    static Color C(int rgb) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);

    static void Bind(Object owner, string field, Object value)
    {
        if (!owner || !value) throw new InvalidOperationException("Thieu " + field);
        var data=new SerializedObject(owner);
        data.FindProperty(field).objectReferenceValue=value;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    static void BindMany(Object owner,string field,params Object[] values)
    {
        var data=new SerializedObject(owner);
        var list=data.FindProperty(field);
        list.arraySize=values.Length;
        for(int i=0;i<values.Length;i++)
        {
            if(!values[i]) throw new InvalidOperationException("Thieu " + field);
            list.GetArrayElementAtIndex(i).objectReferenceValue=values[i];
        }
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    static RectTransform Rect(Transform parent,string title,float x,float y,float w,float h)
    {
        var r=new GameObject(title,typeof(RectTransform)).GetComponent<RectTransform>();
        if(parent) r.SetParent(parent,false);
        r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);
        r.sizeDelta=new Vector2(w,h);
        r.anchoredPosition=new Vector2(x,y);
        return r;
    }

    static RectTransform ScreenUI(string name,int priority)
    {
        var root=Rect(null,name,0,0,1280,720);
        var canvas=root.gameObject.AddComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder=priority;
        var scaler=root.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1280,720);
        scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        root.gameObject.AddComponent<GraphicRaycaster>();
        return root;
    }

    static TMP_Text Label(Transform root,string name,string text,float x,float y,float w,float h,
        float size,int color,FontStyles style=FontStyles.Normal,float spacing=0)
    {
        var label=Rect(root,name,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
        label.text=text;
        label.fontSize=size;
        label.fontStyle=style;
        label.characterSpacing=spacing;
        label.color=C(color);
        label.alignment=TextAlignmentOptions.Center;
        label.raycastTarget=false;
        return label;
    }

    static AcademyArtwork Art(Transform root,AcademyArtwork.Layout layout)
    {
        var g=Rect(root,"Hoa van",0,0,1280,720).gameObject.AddComponent<AcademyArtwork>();
        g.layout=layout;
        g.raycastTarget=false;
        return g;
    }

    static Button ActionButton(Transform root,string name,string label,float x,float y,float w,bool primary=false)
    {
        var edge=Rect(root,name,x,y,w,52);
        var bg=edge.gameObject.AddComponent<Image>();
        bg.color=C(0xe4bd7b);
        var face=Rect(edge,"Nen",0,0,w-4,48).gameObject.AddComponent<Image>();
        face.color=primary ? C(0xf4d49c) : C(0x242039);
        var button=edge.gameObject.AddComponent<Button>();
        button.targetGraphic=face;
        var colors=button.colors;
        colors.highlightedColor=new Color(1.22f,1.23f,1.35f,1);
        colors.pressedColor=new Color(.78f,.74f,.67f,1);
        button.colors=colors;
        button.navigation=new Navigation {mode=Navigation.Mode.None};
        Label(edge,"Nhan",label,0,0,w-12,46,20,primary?0x281d32:0xffe5b4,FontStyles.Bold,1.5f);
        return button;
    }

    static void Story()
    {
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var camera=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener));
        camera.tag="MainCamera";
        camera.GetComponent<Camera>().orthographic=true;
        camera.GetComponent<Camera>().clearFlags=CameraClearFlags.SolidColor;
        camera.GetComponent<Camera>().backgroundColor=C(0x0c0e1f);
        new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
        var canvas=ScreenUI("Thu nhap hoc",300);
        var intro=canvas.gameObject.AddComponent<StoryIntroController>();
        var art=Art(canvas,AcademyArtwork.Layout.Story);
        var group=Rect(canvas,"Trang truyen",0,0,1280,720);
        var layer=group.gameObject.AddComponent<CanvasGroup>();
        var image=Rect(group,"Tranh tuy chon",-305,0,499,531).gameObject.AddComponent<Image>();
        image.enabled=false;
        image.preserveAspect=true;
        image.raycastTarget=false;
        var sprite=Rect(group,"Phu thuy",-428,-126,165,165).gameObject.AddComponent<RawImage>();
        sprite.texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Player/witch_run.png");
        sprite.uvRect=new Rect(2f/9,2f/3,1f/9,1f/3);
        sprite.raycastTarget=false;
        Label(canvas,"Hoc vien","HỌC VIỆN PHÁP THUẬT",269,214,535,40,18,0xf7cc87,FontStyles.Bold,5.5f);
        var title=Label(group,"Tua de","Lá thư niêm kín",269,140,536,80,50,0xffefd0);
        var body=Label(group,"Loi ke","",269,-22,488,186,27,0xf7ebdd);
        body.lineSpacing=14;
        Label(canvas,"Chi dan","SPACE   /   NHẤP CHUỘT    ·    TIẾP TỤC",268,-209,530,46,16,0xf0d5a4,FontStyles.Bold,2);
        var skip=ActionButton(canvas,"Bo qua","Bỏ qua    ESC",454,-275,183);
        Bind(intro,"storyText",body);
        Bind(intro,"chapterTitle",title);
        Bind(intro,"slideImage",image);
        Bind(intro,"slideGroup",layer);
        Bind(intro,"artwork",art);
        Bind(intro,"skipButton",skip);
        Save(scene,Intro);
    }

    static GraduationCertificateUI Certificate()
    {
        var canvas=ScreenUI("Le tot nghiep",900);
        var panel=Rect(canvas,"Chung chi",0,0,1280,720);
        var cert=panel.gameObject.AddComponent<GraduationCertificateUI>();
        Art(panel,AcademyArtwork.Layout.Diploma);
        const int ink=0x173c39, red=0x80263a, sepia=0x754427;
        Label(panel,"Hoc vien","HỌC VIỆN PHÁP THUẬT",0,171,780,42,21,sepia,FontStyles.Bold,6);
        Label(panel,"Tua de","Chứng chỉ tốt nghiệp",0,113,907,92,62,ink,FontStyles.Bold,1);
        Label(panel,"Loi xac nhan","Hội đồng Học viện trân trọng chứng nhận",0,60,770,43,21,sepia,FontStyles.Italic);
        var student=Label(panel,"Hoc vien nhan bang","Phù thủy tập sự",0,10,449,63,43,red,FontStyles.Bold);
        var data=new SerializedObject(cert);
        data.FindProperty("studentName").stringValue="Phù thủy tập sự";
        data.ApplyModifiedPropertiesWithoutUndo();
        Label(panel,"Thanh tich","đã vượt qua năm tầng Tháp và hoàn thành kỳ thi Pháp thuật.",0,-40,873,38,22,ink);
        Bind(cert,"studentText",student);
        Bind(cert,"timeText",Label(panel,"Thoi gian","", -258,-106,253,46,21,ink));
        Bind(cert,"killsText",Label(panel,"Chien cong","",0,-106,248,46,21,ink));
        Bind(cert,"hitsText",Label(panel,"So lan trung don","",258,-106,253,46,21,ink));
        Bind(cert,"rankText",Label(panel,"Hang","S",0,-184,73,82,55,0xffe3a3,FontStyles.Bold));
        Bind(cert,"playAgainButton",ActionButton(panel,"Thi lai","Chơi lại",-215,-280,229,true));
        Bind(cert,"backToMenuButton",ActionButton(panel,"Ve menu","Về menu",215,-280,229));
        cert.Hide();
        return cert;
    }

    static void Arena()
    {
        if (!AssetDatabase.CopyAsset(Campaign,Tower)) throw new InvalidOperationException("Khong sao chep duoc phong Boss");
        var scene=EditorSceneManager.OpenScene(Tower);
        var roots=scene.GetRootGameObjects();
        var world=roots.Single(o=>o.name=="GOTY_5_Zones");
        world.name="Thanh duong tren dinh thap";
        var art=world.GetComponent<DungeonScenery>();
        var player=roots.Single(o=>o.name=="Player");
        var canvas=roots.Single(o=>o.name=="Canvas");
        var bossBar=canvas.transform.Find("BossHealthBar").GetComponent<HealthBarUI>();
        foreach(var child in world.transform.Cast<Transform>().ToArray())
        {
            if (child.name.StartsWith("Zone_") || child.name=="RouteGuides" ||
                child.name=="CameraBounds" || child.name=="ZoneTitleBanner")
                Object.DestroyImmediate(child.gameObject);
        }
        var cam=world.GetComponentInChildren<Camera>();
        var rig=world.GetComponentInChildren<CinemachineCamera>();
        RemoveFollow(rig);
        rig.Follow=null;
        rig.LookAt=null;
        rig.Lens.OrthographicSize=7.55f;
        cam.orthographic=true;
        cam.orthographicSize=7.55f;
        cam.transform.position=rig.transform.position=new Vector3(142,3.7f,-10);
        player.transform.position=new Vector3(136,1,0);

        var stone=art.ground.GetTile(new Vector3Int(140,-1,0));
        if(!stone) throw new InvalidOperationException("Thieu gach nen");
        var lower=art.ground.GetTile(new Vector3Int(140,-2,0)) ?? stone;
        foreach(var map in world.GetComponentsInChildren<UnityEngine.Tilemaps.Tilemap>(true))
        {
            map.ClearAllTiles();
            if(map!=art.ground && map!=art.wood) map.gameObject.SetActive(false);
        }
        for(int x=126;x<=157;x++)
        for(int y=-9;y<(x<130 || x>=154 ? 18 : 0);y++)
            art.ground.SetTile(new Vector3Int(x,y,0),y==-1?stone:lower);
        art.ground.CompressBounds();
        var light=world.GetComponentsInChildren<Light2D>().First(l=>l.lightType==Light2D.LightType.Global);
        light.color=new Color(1,.88f,.93f);
        light.intensity=1;

        var run=new GameObject("Ky thi vuot thap").AddComponent<TowerAscentManager>();
        var banner=ScreenUI("Bao tang",330);
        var frame=Rect(banner,"Khung",0,177,510,68);
        Art(frame,AcademyArtwork.Layout.Banner);
        var text=Label(frame,"Tang","TẦNG 1 / 5  ·  CHẾ ĐỘ KHÓ",0,0,433,55,24,0xffe3a8,FontStyles.Bold,1.5f);
        Transform Point(string name,float x,float y)
        {
            var p=new GameObject(name).transform;
            p.SetParent(run.transform,false);
            p.position=new Vector3(x,y,0);
            return p;
        }
        GameObject Prefab(string name)=>AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/"+name+".prefab");
        Bind(run,"playerHealth",player.GetComponent<Health>());
        BindMany(run,"enemyPrefabs",Prefab("Skeleton"),Prefab("RangedEnemy"));
        BindMany(run,"spawnPoints",Point("Tien ve",140,.6f),Point("Cung thu",147,.6f),
            Point("Canh trai",132.5f,.6f),Point("Canh phai",151,.6f),Point("Ho ve",143,.6f));
        Bind(run,"bossPrefab",Prefab("Boss"));
        Bind(run,"bossSpawnPoint",Point("Chua thap",146,1));
        Bind(run,"floorBanner",text);
        Bind(run,"bannerFrame",frame.gameObject);
        Bind(run,"bossBar",bossBar);
        Bind(run,"certificate",Certificate());
        foreach(var t in bossBar.GetComponentsInChildren<TMP_Text>(true))
            if (t.text.Contains("GUARDIAN")) t.text="CHÚA THÁP";
        bossBar.gameObject.SetActive(false);
        Save(scene,Tower);
    }

    static void RemoveFollow(CinemachineCamera rig)
    {
        if (rig.TryGetComponent(out CameraLookAhead look)) Object.DestroyImmediate(look);
        if (rig.TryGetComponent(out CinemachinePositionComposer composer)) Object.DestroyImmediate(composer);
        if (rig.TryGetComponent(out CinemachineConfiner2D confiner)) Object.DestroyImmediate(confiner);
    }

    public static void TestBuild()
    {
        foreach (string path in new[] {Intro, Tower})
        {
            var scene=EditorSceneManager.OpenScene(path);
            if (path==Tower)
            {
                var rig=Object.FindAnyObjectByType<CinemachineCamera>();
                if (rig && rig.TryGetComponent<CinemachinePositionComposer>(out _))
                {
                    RemoveFollow(rig);
                    Save(scene,path);
                }
            }
            foreach (var root in scene.GetRootGameObjects())
                foreach (var item in root.GetComponentsInChildren<Transform>(true))
                    if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(item.gameObject)>0)
                        throw new InvalidOperationException("Thieu script "+item.name);
            Debug.Log("CHECK SCENE "+path);
        }
        // URP mo tung canh cong don de thu thap bien the do bong.
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var oldName=PlayerSettings.productName;
        try
        {
            PlayerSettings.productName="AcademyTrialQA";
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),
                locationPathName=Environment.GetEnvironmentVariable("WAVE_TEST_EXE"),
                target=BuildTarget.StandaloneWindows64,
                extraScriptingDefines=new[]{"WAVE_TEST"}
            });
            Debug.Log("WAVE BUILD "+report.summary.result+" errors="+report.summary.totalErrors);
            if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new InvalidOperationException("Loi xuat ban kiem thu");
        }
        finally { PlayerSettings.productName=oldName; }
    }

    static void Save(Scene scene,string path)
    {
        if (!EditorSceneManager.SaveScene(scene,path)) throw new InvalidOperationException(path);
        Debug.Log("ACADEMY SAVED "+path);
    }

    public static void BuildScenes()
    {
        if (System.IO.File.Exists(Intro) || System.IO.File.Exists(Tower))
            throw new InvalidOperationException("Canh da ton tai, khong ghi de.");
        Story();
        Arena();
        var scenes=EditorBuildSettings.scenes.ToList();
        foreach(string path in new[]{Intro,Tower})
        {
            var entry=scenes.Find(s=>s.path==path);
            if(entry==null) scenes.Add(new EditorBuildSettingsScene(path,true));
            else entry.enabled=true;
        }
        if(scenes[0].path!=Campaign || !scenes[0].enabled) throw new InvalidOperationException("Kiem tra canh dau");
        EditorBuildSettings.scenes=scenes.ToArray();
        EditorSceneManager.OpenScene(Campaign);
        Debug.Log("ACADEMY READY");
    }
}
