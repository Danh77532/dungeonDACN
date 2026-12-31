using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class RestRoomSceneBuilder
{
    const string Path = "Tools/DungeonDACN/Setup RestRoom Hub";
    const string Action = "Dung phong nghi hoc vien";
    static readonly Dictionary<string, GameObject> prefabs = new(StringComparer.OrdinalIgnoreCase);
    static Sprite tile;

    // Diem vao cho Unity chay tu dong. Bao toan thu tu cac canh da co trong ban dung.
    public static void Install()
    {
        const string room = "Assets/Scenes/RestRoom.unity";
        if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null ||
            Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Can luu canh dang mo truoc khi dung phong.");

        var paths = new List<string> { room };
        for (int i = 1; i <= 5; i++)
        {
            var candidates = AssetDatabase.FindAssets($"Map_{i:00}_ t:Scene", new[] { "Assets/Scenes" })
                .Select(AssetDatabase.GUIDToAssetPath).Where(p => p.StartsWith($"Assets/Scenes/Map_{i:00}_")).ToArray();
            if (candidates.Length != 1) throw new InvalidOperationException($"Can dung mot canh Map_{i:00}.");
            paths.Add(candidates[0]);
        }
        paths.Add("Assets/Scenes/TowerHardMode.unity");
        foreach (var path in paths.Skip(1))
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(path)) throw new InvalidOperationException("Thieu " + path);

        if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(room))
        {
            if (System.IO.File.Exists(room)) throw new InvalidOperationException("RestRoom chua nhap xong.");
            var empty = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            empty.name = HubProgressionManager.Room;
            Build();
            ValidateRoom(empty, paths);
            if (!EditorSceneManager.SaveScene(empty, room)) throw new InvalidOperationException("Khong luu duoc RestRoom.");
        }
        ValidateRoom(EditorSceneManager.OpenScene(room, OpenSceneMode.Single), paths);
        var entries = EditorBuildSettings.scenes.ToList();
        foreach (var path in paths)
        {
            var entry = entries.Find(e => e.path == path);
            if (entry == null) entries.Add(new EditorBuildSettingsScene(path, true));
            else entry.enabled = true;
        }
        EditorBuildSettings.scenes = entries.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("HUB INSTALLED " + string.Join(", ", EditorBuildSettings.scenes.Where(e => e.enabled).Select(e => e.path)));
    }

    static void ValidateRoom(Scene scene, List<string> paths)
    {
        var roots = scene.GetRootGameObjects();
        T[] All<T>() where T : Component => roots.SelectMany(r => r.GetComponentsInChildren<T>(true)).ToArray();
        var hub = All<HubProgressionManager>().Single();
        var portals = All<HubMapPortal>();
        if (portals.Length != 6 || portals.Count(p => p.tower) != 1 || All<RestRoomShop>().Length != 1 ||
            All<RestRoomShrine>().Length != 1 || All<Camera>().Length != 1 ||
            All<CinemachineCamera>().Single().Follow != All<PlayerMovement>().Single().transform ||
            !All<CinemachineConfiner2D>().Single().BoundingShape2D)
            throw new InvalidOperationException("Can kiem tra cac tram, nguoi choi va may quay.");
        for (int i = 1; i <= 5; i++)
            if (portals.Count(p => !p.tower && p.mapIndex == i) != 1 ||
                hub.GetMap(i).sceneName != System.IO.Path.GetFileNameWithoutExtension(paths[i]))
                throw new InvalidOperationException($"Sai dich den cua cong {i}.");
    }

    [MenuItem(Path)]
    public static void Build()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null ||
            !scene.IsValid() || !scene.isLoaded || scene.name != HubProgressionManager.Room ||
            scene.rootCount != 0 || SceneManager.sceneCount != 1)
        {
            EditorUtility.DisplayDialog(Action,
                "Dung Play, chi mo mot scene trong da luu ten RestRoom. Chon mau Empty khi tao scene.", "Dong");
            return;
        }

        tile = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        if (!tile || LayerMask.NameToLayer("Ground") < 0 || LayerMask.NameToLayer("Player") < 0)
        {
            Debug.LogError("Thieu sprite mac dinh hoac lop Ground, Player.");
            return;
        }

        prefabs.Clear();
        if (AssetDatabase.IsValidFolder("Assets/Prefabs"))
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab && !prefabs.ContainsKey(prefab.name)) prefabs.Add(prefab.name, prefab);
            }
        }

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(Action);
        var root = new GameObject("Sanh hoc vien");
        try
        {
            var hub = Node(root.transform, "HubProgressionManager").AddComponent<HubProgressionManager>();
            var hall = Node(root.transform, "Dai sanh").transform;
            BuildHall(hall);
            var spawn = Node(root.transform, "PlayerSpawnPoint", -2.35f, 1);
            var hero = BuildPlayer(root.transform, spawn.transform);
            Node(root.transform, "GameManager").AddComponent<GameManager>();
            BuildCamera(root.transform, hero.transform);
            BuildShrine(root.transform);
            BuildShop(root.transform);
            float[] positions = { -13, -7, 5, 10.5f, 16 };
            string[] colors = { "5CC59F", "53B5FA", "F27747", "B9A3FA", "E55078" };
            for (int i = 0; i < positions.Length; i++)
                BuildPortal(root.transform, hub.GetMap(i + 1), positions[i], colors[i], false);
            BuildPortal(root.transform, default, 21.5f, "FFCC61", true);

            Undo.RegisterCreatedObjectUndo(root, Action);
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeObject = root;
            if (SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.FrameSelected();
            Debug.Log("Da dung phong nghi. Luu scene va them cac canh vao Build Profiles.", root);
        }
        catch
        {
            if (root) UnityEngine.Object.DestroyImmediate(root);
            throw;
        }
        finally { prefabs.Clear(); }
    }

    static GameObject Node(Transform parent, string name, float x = 0, float y = 0)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(x, y);
        return go;
    }

    static GameObject Prefab(params string[] names)
    {
        foreach (string name in names)
            if (prefabs.TryGetValue(name, out var prefab)) return prefab;
        return null;
    }

    static GameObject Place(GameObject prefab, Transform parent, float x, float y)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.transform.localPosition = new Vector3(x, y);
        go.SetActive(true);
        return go;
    }

    static T Need<T>(GameObject go) where T : Component =>
        go.TryGetComponent<T>(out var component) ? component : go.AddComponent<T>();

    static Color Tint(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out var c) ? c : Color.white;

    static SpriteRenderer Part(Transform parent, string name, float x, float y, float w, float h,
                               string color, int order, float angle = 0)
    {
        var sprite = Node(parent, name, x, y).AddComponent<SpriteRenderer>();
        sprite.sprite = tile;
        sprite.color = Tint(color);
        sprite.sortingOrder = order;
        var size = tile.bounds.size;
        sprite.transform.localScale = new Vector3(w / size.x, h / size.y, 1);
        sprite.transform.localRotation = Quaternion.Euler(0, 0, angle);
        return sprite;
    }

    static TMP_Text Label(Transform t, string name, string text, float y, float size, string color)
    {
        var label = Node(t, name, 0, y).AddComponent<TextMeshPro>();
        label.rectTransform.sizeDelta = new Vector2(4.9f, .58f);
        label.alignment = TextAlignmentOptions.Center;
        label.enableAutoSizing = true;
        label.fontSizeMin = 1.45f;
        label.fontSizeMax = size;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.sortingOrder = 40;
        label.color = Tint(color);
        label.text = text;
        return label;
    }

    static Light2D Lamp(Transform t, float x, float y, string color, float radius)
    {
        var prefab = Prefab("PortalLight", "PointLight2D", "Light2D", "Light");
        var lamp = prefab && prefab.TryGetComponent<Light2D>(out _) && !prefab.GetComponentInChildren<Camera>(true)
            ? Place(prefab, t, x, y).GetComponent<Light2D>()
            : Node(t, "Anh sang", x, y).AddComponent<Light2D>();
        lamp.lightType = Light2D.LightType.Point;
        lamp.color = Tint(color);
        lamp.pointLightOuterRadius = radius;
        lamp.intensity = 1.25f;
        return lamp;
    }

    static void Solid(Transform parent, string name, float x, float y, float width, float height)
    {
        var box = Node(parent, name, x, y).AddComponent<BoxCollider2D>();
        box.size = new Vector2(width, height);
        box.gameObject.layer = LayerMask.NameToLayer("Ground");
    }

    static void BuildHall(Transform t)
    {
        var sun = Node(t, "Global Light 2D").AddComponent<Light2D>();
        sun.lightType = Light2D.LightType.Global;
        sun.color = Tint("FFE6D2");
        sun.intensity = .78f;
        Solid(t, "San da", 0, -1, 50, 2);
        Solid(t, "Tuong trai", -24.5f, 5, 1, 12);
        Solid(t, "Tuong phai", 24.5f, 5, 1, 12);
        Part(t, "Nen dem", 0, 4, 54, 15, "171528", -50);
        Part(t, "Chan tuong", 0, .86f, 51, 1.75f, "352839", -42);
        Part(t, "Go op", 0, 1.72f, 51, .12f, "956047", -41);
        Part(t, "Da mong", 0, -1.5f, 52, 3, "231B2A", -12);
        for (int i = -12; i <= 12; i++)
        {
            Part(t, "Gach", 2*i, -.24f, 1.99f, .46f, i%2==0 ? "664553" : "51374A", -10);
            Part(t, "Vien dong", 2*i, -.05f, 2, .1f, "E1A675", -9);
        }
        foreach (float x in new[] { -22f, -16, -10, -3.6f, 2.6f, 7.75f, 13.25f, 18.75f, 24 })
        {
            var column = Node(t, "Tru den", x).transform;
            Part(column, "Tru", 0, 4, .64f, 10, "443044", -38);
            Part(column, "Song noi", 0, 4, .32f, 10, "674153", -37);
            Part(column, "De", 0, .38f, 1.07f, .76f, "8C5C52", -36);
            Part(column, "Dau cot", 0, 5.5f, 1.16f, .38f, "A77159", -36);
            Part(column, "Xich", 0, 5, .055f, 3.6f, "CE9161", -31);
            Part(column, "Long den", 0, 3.13f, .52f, .52f, "BF7544", -30, 45);
            Part(column, "Bac den", 0, 3.13f, .32f, .32f, "FFDA87", -29, 45);
            Lamp(column, 0, 3.13f, "FF9848", 3.8f);
        }
        Part(t, "Xa ngang", 0, 5.95f, 52, .45f, "754138", -33);
        Part(t, "Vien xa", 0, 5.82f, 52, .07f, "F2BE70", -32);
    }

    static GameObject BuildPlayer(Transform root, Transform spawn)
    {
        var prefab = Prefab("Player", "PlayerCharacter", "Witch");
        bool usable = prefab && !prefab.GetComponentInChildren<Camera>(true) &&
            !prefab.GetComponentInChildren<Canvas>(true) && !prefab.GetComponentInChildren<GameManager>(true);
        var go = usable ? Place(prefab, root, 0, 1) : Node(root, "Player");
        go.name = "Player";
        go.tag = "Player";
        go.layer = LayerMask.NameToLayer("Player");
        go.transform.position = spawn.position;
        var rb = Need<Rigidbody2D>(go);
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.freezeRotation = true;
        if (!usable) rb.gravityScale = 3.5f;
        var body = go.GetComponents<Collider2D>().FirstOrDefault(c => c.enabled && !c.isTrigger);
        if (!body)
        {
            var capsule = go.AddComponent<CapsuleCollider2D>();
            go.transform.localScale = Vector3.one * 2f;
            capsule.offset = new Vector2(.065484785f, -.17529225f);
            capsule.size = new Vector2(.198211f, .69788265f);
            body = capsule;
        }
        if (!go.GetComponentInChildren<SpriteRenderer>(true))
        {
            var placeholder = go.AddComponent<SpriteRenderer>();
            placeholder.sprite = tile;
            placeholder.sortingOrder = 10;
        }
        var reader = Need<PlayerInputReader>(go);
        Need<Health>(go);
        Need<PlayerInventory>(go);
        var movement = Need<PlayerMovement>(go);
        var so = new SerializedObject(movement);
        so.FindProperty("input").objectReferenceValue = reader;
        so.FindProperty("groundLayer").intValue = LayerMask.GetMask("Ground");
        so.ApplyModifiedPropertiesWithoutUndo();
        Physics2D.SyncTransforms();
        go.transform.position += Vector3.up * (.08f - body.bounds.min.y);
        // PlayerSpriteAnimator tu gan khi choi, khong luu sprite tam vao scene.
        spawn.position = go.transform.position;
        return go;
    }

    static void BuildCamera(Transform root, Transform player)
    {
        var bounds = Node(root, "CameraBounds").AddComponent<PolygonCollider2D>();
        bounds.isTrigger = true;
        bounds.points = new[] { new Vector2(-24, -1.8f), new Vector2(-24, 10),
                                new Vector2(24, 10), new Vector2(24, -1.8f) };
        var camera = Node(root, "Main Camera", 0, 3.2f).AddComponent<Camera>();
        camera.transform.position += Vector3.back * 10;
        camera.tag = "MainCamera";
        camera.orthographic = true;
        camera.orthographicSize = 4.85f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Tint("171528");
        camera.gameObject.AddComponent<AudioListener>();
        camera.gameObject.AddComponent<CinemachineBrain>();
        var rig = Node(root, "May quay theo nguoi choi").AddComponent<CinemachineCamera>();
        rig.transform.position = camera.transform.position;
        rig.Lens.ModeOverride = LensSettings.OverrideModes.Orthographic;
        rig.Lens.OrthographicSize = camera.orthographicSize;
        rig.Follow = player;
        rig.gameObject.AddComponent<CinemachinePositionComposer>().TargetOffset = new Vector3(0, 2.42f, 0);
        var confiner = rig.gameObject.AddComponent<CinemachineConfiner2D>();
        confiner.BoundingShape2D = bounds;
        confiner.InvalidateBoundingShapeCache();
    }

    static T Station<T>(Transform root, string name, string title, float x) where T : HubStation
    {
        var go = Node(root, name, x);
        var range = go.AddComponent<BoxCollider2D>();
        range.size = new Vector2(2.6f, 3);
        range.offset = new Vector2(0, 1.45f);
        range.isTrigger = true;
        var station = go.AddComponent<T>();
        Part(go.transform, "Bang ten", 0, 4.37f, 4.88f, .99f, "291F32", -6);
        Part(go.transform, "Vien vang", 0, 4.85f, 4.87f, .045f, "F2BC79", -5);
        station.title = Label(go.transform, "Ten", title, 4.54f, 3.15f, "FFE8A7");
        station.prompt = Label(go.transform, "Tuong tac", "", 3.46f, 2.85f, "FFFFFF");
        station.prompt.gameObject.SetActive(false);
        return station;
    }

    // Giu hinh va hat cua prefab, khong cho kich hoat cong hoac va cham cu.
    static GameObject Decoration(Transform root, float y, params string[] names)
    {
        var prefab = Prefab(names);
        if (!prefab || prefab.GetComponentInChildren<Camera>(true) ||
            prefab.GetComponentInChildren<Canvas>(true) || prefab.GetComponentInChildren<PlayerMovement>(true) ||
            !prefab.GetComponentInChildren<SpriteRenderer>(true)) return null;
        var art = Place(prefab, root, 0, y);
        foreach (var script in art.GetComponentsInChildren<MonoBehaviour>(true))
            if (script && script is not Light2D) script.enabled = false;
        foreach (var box in art.GetComponentsInChildren<Collider2D>(true)) box.enabled = false;
        foreach (var body in art.GetComponentsInChildren<Rigidbody2D>(true)) body.simulated = false;
        foreach (var light in art.GetComponentsInChildren<Light2D>(true)) light.enabled = false;
        return art;
    }

    static void BuildPortal(Transform root, HubProgressionManager.MapEntry map, float x, string color, bool tower)
    {
        var portal = Station<HubMapPortal>(root, tower ? "Cong Vuot Thap" : "Cong " + map.mapIndex,
            tower ? "VƯỢT THÁP" : $"{map.mapIndex:00}  {map.displayName}", x);
        var t = portal.transform;
        portal.mapIndex = tower ? 5 : map.mapIndex;
        portal.tower = tower;
        portal.subtitle = Label(t, "Phu de", tower ? "Thử thách tốt nghiệp" : map.subtitle, 4.12f, 2.25f, "DBB99C");
        Part(t, "Vong ngoai", 0, 1.52f, 2.72f, 3.04f, tower ? "D59656" : "796076", -24);
        Part(t, "Bong toi", 0, 1.48f, 2.41f, 2.96f, "20192B", -23);
        for (int i = -1; i <= 1; i += 2)
        {
            Part(t, "Tru cong", i * 1.25f, 1.12f, .29f, 2.25f, "AB7352", -20);
            Part(t, "Vom cong", i * .64f, 2.63f, 1.59f, .23f, "DEA464", -18, -i * 32);
            Part(t, "Bac them", i * 1.24f, .22f, .55f, .44f, "C68B63", -17);
        }
        var art = Decoration(t, 1.3f, "HubMapPortal", "LevelPortal", "Portal");
        if (art)
        {
            portal.surface = art.GetComponentInChildren<SpriteRenderer>(true);
            portal.portalVfx = art.GetComponentInChildren<ParticleSystem>(true);
            foreach (var sprite in art.GetComponentsInChildren<SpriteRenderer>(true)) sprite.sortingOrder = -14;
        }
        else portal.surface = Part(t, "Man phep", 0, 1.29f, 2.1f, 2.57f, color, -16);
        portal.portalLight = Lamp(t, 0, 1.6f, color, 3.1f);
        portal.nextObjectiveHighlight = Node(t, "Dich ke tiep");
        Part(portal.nextObjectiveHighlight.transform, "Ngoc dan duong", 0, 5.32f, .42f, .42f, "FFCA61", 2, 45);
        Part(portal.nextObjectiveHighlight.transform, "Loi sang", 0, 5.32f, .22f, .22f, "FFF4BA", 3, 45);
        portal.nextObjectiveHighlight.SetActive(!tower && map.mapIndex == 1);
    }

    static void BuildShrine(Transform root)
    {
        var shrine = Station<RestRoomShrine>(root, "RestRoomShrine", "ĐÀI HỒI PHỤC", 0);
        var t = shrine.transform;
        Label(t, "Phu de", "Hồi đầy máu và lưu hành trình", 4.12f, 2.3f, "A7FFE7");
        Part(t, "Buc da", 0, .17f, 2.48f, .34f, "775669", -13);
        Part(t, "Than be", 0, .6f, 1.51f, .75f, "B98559", -12);
        Part(t, "Mat be", 0, 1, 2, .2f, "FFE093", -11);
        Part(t, "Pha le", 0, 1.88f, .96f, .96f, "37D9D5", -10, 45);
        Part(t, "Tam ngoc", 0, 1.88f, .54f, .54f, "D0FFF7", -9, 45);
        shrine.shrineLight = Lamp(t, 0, 1.95f, "5CF7EE", 4.6f);
    }

    static void BuildShop(Transform root)
    {
        var shop = Station<RestRoomShop>(root, "Quay nang cap", "XƯỞNG PHÉP", -19);
        var t = shop.transform;
        Label(t, "Phu de", "Nâng cấp trượng bằng vàng", 4.12f, 2.3f, "FFC685");
        if (!Decoration(t, 1, "ShopNPC", "Shop", "Merchant"))
        {
            Part(t, "Ke sach", 0, 1.37f, 3.15f, 2.65f, "492735", -25);
            for (int i = 0; i < 9; i++)
                Part(t, "Sach", -1.18f + .29f*i, 2, .25f, .65f + i%3 * .1f,
                    i%2 == 0 ? "C15D48" : "756299", -23);
            Part(t, "Ke go", 0, 1.59f, 3.2f, .13f, "CB8852", -21);
            Part(t, "Ban go", 0, .56f, 3.36f, 1.08f, "875339", -18);
            Part(t, "Mat ban", 0, 1.05f, 3.55f, .16f, "F4B968", -17);
            Part(t, "Truong", .65f, 1.84f, .11f, 1.81f, "FFDB86", -15, -32);
            Part(t, "Ngoc", 1.13f, 2.62f, .46f, .46f, "FF9874", -14, 45);
        }
        Lamp(t, .7f, 2.4f, "FF9242", 3.6f);
    }
}
