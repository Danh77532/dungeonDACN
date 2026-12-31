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
        if (portals.Length != 2 || portals.Count(p => p.entrance) != 1 || All<RestRoomShop>().Select(s => s.service).Distinct().Count() != 3 ||
            All<RestRoomShrine>().Length != 1 || All<Camera>().Length != 1 ||
            All<CinemachineCamera>().Single().Follow != All<PlayerMovement>().Single().transform ||
            !All<CinemachineConfiner2D>().Single().BoundingShape2D)
            throw new InvalidOperationException("Can kiem tra cac tram, nguoi choi va may quay.");
        for (int i = 1; i <= 5; i++)
            if (hub.GetMap(i).sceneName != System.IO.Path.GetFileNameWithoutExtension(paths[i]))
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
            Node(root.transform, "HubProgressionManager").AddComponent<HubProgressionManager>();
            var hall = Node(root.transform, "Dai sanh").transform;
            BuildHall(hall);
            var spawn = Node(root.transform, "PlayerSpawnPoint", -20.2f, 1);
            var hero = BuildPlayer(root.transform, spawn.transform);
            Node(root.transform, "GameManager").AddComponent<GameManager>();
            BuildCamera(root.transform, hero.transform);
            Stations(root.transform);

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
        label.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Sprites/RestRoomLabels.asset") ?? label.font;
        label.rectTransform.sizeDelta = new Vector2(8.2f, .66f);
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
        Solid(t, "San da", 0, -1, 56, 2);
        Solid(t, "Tuong trai", -26.9f, 6, 1, 16);
        Solid(t, "Tuong phai", 26.9f, 6, 1, 16);
        Panel(t, "Cua so hoc vien", 720, 944);
    }

    // Moi manh tranh di cung tram tuong ung. Goc toa do nam ngay tren mat san.
    const float Pixels = 31f;
    static float X(float pixel) => (pixel - 836f) / Pixels;
    static void Panel(Transform parent, string name, int left, int right)
    {
        var art = AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/RestRoomHall.png")
            .OfType<Sprite>().Single(s => s.name == name);
        var paint = Node(parent, name, X((left + right) * .5f) - parent.localPosition.x)
            .AddComponent<SpriteRenderer>();
        paint.sprite = art;
        paint.sortingOrder = -10;
        paint.transform.localScale = new Vector3(1, Pixels / 37f, 1);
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
        go.transform.localScale = new Vector3(2.2f, 2.2f, 1);
        var rb = Need<Rigidbody2D>(go);
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.freezeRotation = true;
        if (!usable) rb.gravityScale = 3.5f;
        var body = go.GetComponents<Collider2D>().FirstOrDefault(c => c.enabled && !c.isTrigger);
        if (!body)
        {
            var capsule = go.AddComponent<CapsuleCollider2D>();
            capsule.size = new Vector2(.56f, .91f);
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
        bounds.points = new[] { new Vector2(-26.9f, -2.35f), new Vector2(-26.9f, 16),
                                new Vector2(26.9f, 16), new Vector2(26.9f, -2.35f) };
        var camera = Node(root, "Main Camera", -15.2f, 4.4f).AddComponent<Camera>();
        camera.transform.position += Vector3.back * 10;
        camera.tag = "MainCamera";
        camera.orthographic = true;
        camera.orthographicSize = 6.55f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Tint("171528");
        camera.gameObject.AddComponent<AudioListener>();
        camera.gameObject.AddComponent<CinemachineBrain>();
        var rig = Node(root, "May quay theo nguoi choi").AddComponent<CinemachineCamera>();
        rig.transform.position = camera.transform.position;
        rig.Lens.ModeOverride = LensSettings.OverrideModes.Orthographic;
        rig.Lens.OrthographicSize = camera.orthographicSize;
        rig.Follow = player;
        rig.gameObject.AddComponent<CinemachinePositionComposer>().TargetOffset = new Vector3(0, 3.35f, 0);
        var confiner = rig.gameObject.AddComponent<CinemachineConfiner2D>();
        confiner.BoundingShape2D = bounds;
        confiner.InvalidateBoundingShapeCache();
    }

    static T Station<T>(Transform root, string name, string title, string subtitle, string color, int pixel)
        where T : HubStation
    {
        var go = Node(root, name, X(pixel));
        var range = go.AddComponent<BoxCollider2D>();
        range.size = new Vector2(5.6f, 3.6f);
        range.offset = new Vector2(0, 1.75f);
        range.isTrigger = true;
        var station = go.AddComponent<T>();
        var t = go.transform;
        Part(t, "Bang ten", 0, -1.08f, 8.55f, 1.55f, "120F26", 1);
        Part(t, "Vien", 0, -.33f, 8.4f, .045f, color, 2);
        station.title = Label(t, "Ten", title, -.75f, 4f, color);
        var caption = Label(t, "Phu de", subtitle, -1.38f, 3.45f, "EFE2D1");
        station.subtitle = caption;
        station.prompt = Label(t, "Tuong tac", "", -1.38f, 3.7f, "FFFFFF");
        station.prompt.gameObject.SetActive(false);
        return station;
    }

    static void Sparks(Transform parent, float y, string color, float width)
    {
        var dust = Node(parent, "Hat phep", 0, y).AddComponent<ParticleSystem>();
        dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = dust.main;
        main.startColor = Tint(color);
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.5f);
        main.startSpeed = 0;
        main.startSize = new ParticleSystem.MinMaxCurve(.035f, .095f);
        main.startRotation = Mathf.PI / 4;
        main.maxParticles = 24;
        var shape = dust.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(width, .9f, .01f);
        var motion = dust.velocityOverLifetime;
        motion.enabled = true;
        motion.x = new ParticleSystem.MinMaxCurve(-.3f, .3f);
        motion.y = new ParticleSystem.MinMaxCurve(.6f, 1.6f);
        motion.z = new ParticleSystem.MinMaxCurve(0, 0);
        var fade = dust.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .25f), new GradientAlphaKey(0, 1) });
        fade.color = gradient;
        var renderer = dust.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
        renderer.sortingOrder = -2;
    }

    static void Training(Transform root)
    {
        var shop = root.GetComponentsInChildren<RestRoomShop>().Single(s => s.service == RestRoomShop.Service.Items);
        shop.title.text = "XƯỞNG VẬT PHẨM";
        shop.subtitle.text = "Q/R chọn món  ·  E nâng cấp";
        var skill = Station<RestRoomShop>(root, "Nang ky nang", "KỸ NĂNG", "Giảm 8% hồi chiêu lướt", "89DDFF", 710);
        skill.service = RestRoomShop.Service.Dash;
        var vitality = Station<RestRoomShop>(root, "Nang nhan vat", "NHÂN VẬT", "+10 máu tối đa", "FFAB9B", 916);
        vitality.service = RestRoomShop.Service.Vitality;
        foreach (var station in new HubStation[] { shop, skill, vitality, root.GetComponentInChildren<RestRoomShrine>() })
        {
            var t = station.transform;
            foreach (var label in new[] { station.title, station.subtitle, station.prompt })
                label.rectTransform.sizeDelta = new Vector2(6.2f, .64f);
            foreach (string name in new[] { "Bang ten", "Vien" })
            {
                var part = t.Find(name);
                var scale = part.localScale;
                scale.x = (name == "Vien" ? 6.28f : 6.4f) / tile.bounds.size.x;
                part.localScale = scale;
            }
            station.GetComponent<BoxCollider2D>().size = new Vector2(4.8f, 3.6f);
        }
        Altar(skill.transform, "wind_feather", "87DEFF");
        Altar(vitality.transform, "ruby_heart", "FF8379");
    }

    static void Altar(Transform t, string icon, string color)
    {
        Part(t, "Chan", 0, .11f, 2.4f, .22f, "382037", -9);
        Part(t, "Nep dong", 0, .245f, 2.2f, .08f, "CB8C56", -8);
        Part(t, "Tru", 0, .78f, 1.7f, 1.03f, "4F3756", -9);
        Part(t, "Loi", 0, .8f, 1.32f, 1, "271E3F", -8);
        Part(t, "An", 0, .77f, .43f, .43f, "BC794C", -7, 45);
        Part(t, "Ngoc", 0, .77f, .27f, .27f, color, -6, 45);
        Part(t, "Be", 0, 1.34f, 2.34f, .24f, "A76644", -7);
        Part(t, "Loi sang", 0, 1.5f, 2.13f, .09f, color, -6);
        var art = Node(t, "Bieu tuong", 0, 2.45f).AddComponent<SpriteRenderer>();
        art.sprite = AssetDatabase.LoadAllAssetsAtPath("Assets/Resources/InventoryIcons/" + icon + ".png").OfType<Sprite>().First();
        art.transform.localScale = Vector3.one * (1.45f / Mathf.Max(art.sprite.bounds.size.x, art.sprite.bounds.size.y));
        art.sortingOrder = -4;
        Lamp(t, 0, 2, color, 2.1f);
        Sparks(t, 1.65f, color, 1.85f);
    }

    static void Stations(Transform root)
    {
        var entry = Station<HubMapPortal>(root, "Cong vao", "CỔNG ĐẾN", "Xưởng phép và đài lưu  →", "DFABFF", 172);
        entry.entrance = true;
        Panel(entry.transform, "Cong tim", 0, 316);
        entry.portalLight = Lamp(entry.transform, 0, 3.1f, "A362FF", 3.3f);

        var shop = Station<RestRoomShop>(root, "Quay nang cap", "XƯỞNG PHÉP", "Nâng cấp trượng bằng vàng", "FFD180", 500);
        // Quay cu giu nguyen vi tri trong tranh.
        Panel(shop.transform, "Cu va ban phep", 316, 720);
        Lamp(shop.transform, 0, 4, "FF9242", 3.6f);

        var shrine = Station<RestRoomShrine>(root, "RestRoomShrine", "ĐÀI HỒI PHỤC", "Hồi đầy máu và lưu game", "86FFE0", 1128);
        Panel(shrine.transform, "Suoi hoi phuc", 944, 1340);
        shrine.shrineLight = Lamp(shrine.transform, 0, 4, "5CF7EE", 4.6f);

        Training(root);
        var exit = Station<HubMapPortal>(root, "Cong ra", "CỔNG NGẪU NHIÊN", "Vượt đủ 5 bản đồ để leo Tháp", "FFCB62", 1504);
        Panel(exit.transform, "Cong vang", 1340, 1672);
        exit.portalLight = Lamp(exit.transform, 0, 3.1f, "FFAF39", 3.5f);
        Sparks(entry.transform, .65f, "FFD1FF", 4.6f);
        Sparks(shop.transform, 3, "FFD270", 3.5f);
        Sparks(shrine.transform, 4.8f, "A0FFE7", 4);
        Sparks(exit.transform, .65f, "FFF2AD", 4.6f);

        var progress = Node(root, "Nam dau an", 0, 4.2f).transform;
        exit.seals = new SpriteRenderer[5];
        for (int i = 0; i < 5; i++)
        {
            float x = (i - 2) * 1.1f;
            Part(progress, "Vien", x, 0, .66f, .66f, "BB8654", -7, 45);
            Part(progress, "De", x, 0, .55f, .55f, "201832", -6, 45);
            exit.seals[i] = Part(progress, "Map 0" + (i + 1), x, 0, .36f, .36f, "FFCF58", -5, 45);
            exit.seals[i].enabled = false;
        }
        exit.progress = Label(progress, "Tien do", "DẤU ẤN HỌC VIỆN", -.95f, 4f, "FFDA93");
    }
}
