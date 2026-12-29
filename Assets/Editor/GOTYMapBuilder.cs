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
using UnityEngine.Tilemaps;
using UnityEngine.UI;

public sealed class GOTYMapBuilder : EditorWindow
{
    const string RootName = "GOTY_5_Zones";
    const string Menu = "Tools/DungeonDACN/Build GOTY 5-Zone Map";
    readonly Dictionary<string, GameObject> prefabs = new(StringComparer.OrdinalIgnoreCase);
    readonly List<string> missing = new();
    readonly Transform[] zones = new Transform[6];
    TileBase floor, fill, wood, stone, detail;
    Tilemap far, wall, ground, oneWay, decor, front;
    Transform root;
    Light2D global;
    CinemachineCamera cam;
    int groundLayer;

    [MenuItem(Menu)]
    static void Open() => GetWindow<GOTYMapBuilder>("Dung ban do 5 khu");

    [MenuItem("Tools/DungeonDACN/Tao va dung Level_01_GOTY")]
    static void CreateLevel()
    {
        const string path = "Assets/Scenes/Level_01_GOTY.unity";
        if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
            return;
        if (System.IO.File.Exists(path) || SceneManager.GetSceneByPath(path).IsValid())
        {
            Debug.LogWarning("Level_01_GOTY da ton tai. Khong ghi de.");
            return;
        }

        var builder = GetWindow<GOTYMapBuilder>("Dung ban do 5 khu");
        builder.Scan();
        var scene = SceneManager.GetActiveScene();
        if (!string.IsNullOrEmpty(scene.path) || scene.rootCount != 0 || scene.isDirty)
            scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        if (SceneManager.GetActiveScene() != scene) SceneManager.SetActiveScene(scene);
        if (!scene.IsValid() || SceneManager.GetActiveScene() != scene || scene.rootCount != 0) return;
        string error = builder.Check(scene);
        if (error != null)
        {
            Debug.LogError(error);
            return;
        }
        builder.Build(scene);
        var map = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
        if (map == null || map.GetComponentsInChildren<Tilemap>().Length != 6 ||
            map.GetComponentsInChildren<ZoneAtmosphereTrigger>().Length != 5 ||
            map.GetComponentsInChildren<CheckpointShrine>().Length != 2 ||
            map.GetComponentsInChildren<PendulumTrap>().Length != 2 ||
            map.GetComponentInChildren<ShortcutLever>() == null)
        {
            Debug.LogError("Khung ban do chua du thanh phan. Chua luu canh.");
            return;
        }
        if (System.IO.File.Exists(path) || !EditorSceneManager.SaveScene(scene, path))
        {
            Debug.LogError("Khong luu duoc canh moi.");
            return;
        }
        Selection.activeGameObject = map;
        var view = SceneView.lastActiveSceneView;
        if (view != null)
        {
            view.Focus();
            view.in2DMode = true;
            view.Frame(new Bounds(new Vector3(80, 5, 0), new Vector3(164, 46, 1)), true);
        }
        Debug.Log("Da luu " + path, map);
    }

    [MenuItem("Tools/DungeonDACN/Chuyen Player sang Level_01_GOTY")]
    static void SetupPlayer()
    {
        var src = SceneManager.GetSceneByPath("Assets/Scenes/SampleScene.unity");
        var dst = SceneManager.GetSceneByPath("Assets/Scenes/Level_01_GOTY.unity");
        if (EditorApplication.isPlayingOrWillChangePlaymode || !src.isLoaded || !dst.isLoaded ||
            dst.isDirty || SceneManager.GetActiveScene() != dst || Existing<PlayerInputReader>(dst) != null)
            throw new InvalidOperationException("Mo ca hai canh, chon Level_01_GOTY da luu va chua co Player.");

        var source = src.GetRootGameObjects().Single(o => o.name == "Player");
        var spawn = dst.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Transform>())
            .Single(t => t.name == "PlayerSpawn");
        var cm = Existing<CinemachineCamera>(dst);
        var main = Existing<Camera>(dst);
        var boss = Existing<BossAI>(dst);
        if (!main || !cm || !source.GetComponent<PlayerInputReader>()) return;

        string backup = AssetDatabase.GenerateUniqueAssetPath("Assets/Scenes/SampleScene_Backup.unity");
        if (!EditorSceneManager.SaveScene(src, backup, true) || !System.IO.File.Exists(backup))
            throw new InvalidOperationException("Khong the luu ban sao.");

        var links = new Dictionary<UnityEngine.Object, UnityEngine.Object>();
        void Pair(Transform a, Transform b)
        {
            links[a.gameObject] = b.gameObject;
            var originals = a.GetComponents<Component>();
            var copies = b.GetComponents<Component>();
            for (int i = 0; i < originals.Length; i++)
                if (originals[i] != null) links[originals[i]] = copies[i];
            for (int i = 0; i < a.childCount; i++) Pair(a.GetChild(i), b.GetChild(i));
        }
        foreach (var obj in src.GetRootGameObjects().Where(o => o == source ||
            o.name == "Canvas" || o.name == "GameManager" || o.name == "EventSystem"))
        {
            var copy = (GameObject)Instantiate(obj, dst);
            copy.name = obj.name;
            Pair(obj.transform, copy.transform);
        }
        var player = (GameObject)links[source];
        player.transform.position = spawn.position;
        player.SetActive(true);
        var oldBoss = src.GetRootGameObjects().FirstOrDefault(o => o.GetComponent<BossAI>());
        if (oldBoss && boss) links[oldBoss.GetComponent<Health>()] = boss.GetComponent<Health>();
        var oldCamera = Existing<Camera>(src);
        if (oldCamera) links[oldCamera] = main;

        // Chi sua tham chieu tren ban sao. Loai bo lien ket sang canh cu.
        foreach (var component in links.Values.OfType<Component>().Where(c => c && c.gameObject.scene == dst))
        {
            using var so = new SerializedObject(component);
            var p = so.GetIterator();
            while (p.Next(true))
            {
                if (p.propertyType != SerializedPropertyType.ObjectReference) continue;
                var obj = p.objectReferenceValue;
                if (!obj || EditorUtility.IsPersistent(obj)) continue;
                var go = obj as GameObject ?? (obj as Component)?.gameObject;
                if (go == null || go.scene != src) continue;
                p.objectReferenceValue = links.TryGetValue(obj, out var mapped) ? mapped : null;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        if (!player.GetComponent<OneWayDropThrough>()) player.AddComponent<OneWayDropThrough>();
        if (!main.GetComponent<AudioListener>()) main.gameObject.AddComponent<AudioListener>();
        cm.Follow = player.transform;
        cm.transform.position = main.transform.position = new Vector3(12, 2.4f, -10);
        var ahead = cm.GetComponent<CameraLookAhead>() ?? cm.gameObject.AddComponent<CameraLookAhead>();
        using (var settings = new SerializedObject(ahead))
        {
            settings.FindProperty("player").objectReferenceValue = player.GetComponent<Rigidbody2D>();
            settings.ApplyModifiedPropertiesWithoutUndo();
        }
        if (EditorSceneManager.DetectCrossSceneReferences(dst))
            throw new InvalidOperationException("Con tham chieu khac canh.");
        ConfigureLevel(dst);
        EditorSceneManager.MarkSceneDirty(dst);
        if (!EditorSceneManager.SaveScene(dst)) return;
        if (!EditorSceneManager.CloseScene(src, true)) return;
        Selection.activeGameObject = player;
        Debug.Log("Da noi Player va camera. Ban sao: " + backup, player);
    }

    [MenuItem("Tools/DungeonDACN/Noi cong cuoi va bay vuc")]
    static void WireLevel()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/Level_01_GOTY.unity" || scene.isDirty ||
            SceneManager.sceneCount != 1 || EditorApplication.isPlayingOrWillChangePlaymode) return;
        ConfigureLevel(scene);
        Undo.FlushUndoRecordObjects();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static void ConfigureLevel(Scene scene)
    {
        var maps = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Tilemap>()).ToArray();
        var decks = maps.Single(m => m.name == "Tilemap_OneWay");
        var source = new Vector3Int(41, -6, 0);
        Undo.RegisterCompleteObjectUndo(decks, "Noi san ra khoi ham");
        for (int x = 43; x < 46; x++)
        {
            var cell = new Vector3Int(x, -6, 0);
            if (!decks.HasTile(cell))
                decks.SetTile(new TileChangeData(cell, decks.GetTile(source), decks.GetColor(source),
                    decks.GetTransformMatrix(source)), true);
        }

        // Mo gieng nhay rieng, khong de buc di dong chan dau khi nhay tu ham.
        var rocks = maps.Single(m => m.name == "Tilemap_Ground");
        Undo.RegisterCompleteObjectUndo(rocks, "Mo loi len tu ham");
        for (int x = 39; x < 43; x++)
        {
            rocks.SetTile(new Vector3Int(x, -1, 0), null);
            rocks.SetTile(new Vector3Int(x, -2, 0), null);
            foreach (int y in new[] { -1, -3 })
            {
                var cell = new Vector3Int(x, y, 0);
                decks.SetTile(new TileChangeData(cell, decks.GetTile(source), decks.GetColor(source),
                    decks.GetTransformMatrix(source)), true);
            }
        }

        // Khong de quai tuan tra dung chan ngay tren mieng ham.
        var ruins = scene.GetRootGameObjects().Single(o => o.name == RootName).transform.Find("Zone_01_Ruins");
        foreach (var enemy in ruins.GetComponentsInChildren<EnemyAI>(true))
        {
            using var patrol = new SerializedObject(enemy);
            patrol.FindProperty("horizontalLimits").vector2Value = new Vector2(24, 36);
            patrol.ApplyModifiedProperties();
        }

        // EnemyArenaTrigger se danh thuc hai quai khi Player vao phong.
        using var arena = new SerializedObject(Existing<EnemyArenaTrigger>(scene));
        var guards = arena.FindProperty("arenaEnemies");
        for (int i = 0; i < guards.arraySize; i++)
        {
            var guard = guards.GetArrayElementAtIndex(i).objectReferenceValue as Health;
            if (!guard) continue;
            Undo.RecordObject(guard.gameObject, "Cho quai trong phong");
            guard.gameObject.SetActive(false);
            PrefabUtility.RecordPrefabInstancePropertyModifications(guard.gameObject);
            if (guard.TryGetComponent<RangedEnemyAI>(out _) && guard.TryGetComponent(out Rigidbody2D archer))
            {
                Undo.RecordObject(archer, "Giu vi tri cung thu");
                archer.constraints = RigidbodyConstraints2D.FreezeRotation | RigidbodyConstraints2D.FreezePositionX;
                PrefabUtility.RecordPrefabInstancePropertyModifications(archer);
            }
        }
        var boss = Existing<BossAI>(scene);
        var portal = Existing<LevelPortal>(scene);
        var manager = Existing<GameManager>(scene);
        var bar = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<HealthBarUI>(true))
            .First(b => b.name == "BossHealthBar");
        using var end = new SerializedObject(portal);
        end.FindProperty("finishLevel").boolValue = true;
        end.FindProperty("guardian").objectReferenceValue = boss.GetComponent<Health>();
        end.FindProperty("nextSceneName").stringValue = "";
        end.ApplyModifiedProperties();
        using var ai = new SerializedObject(boss);
        ai.FindProperty("bossHealthBarUI").objectReferenceValue = bar.gameObject;
        ai.ApplyModifiedProperties();
        using var gm = new SerializedObject(manager);
        gm.FindProperty("fallDeathY").floatValue = -15f;
        gm.ApplyModifiedProperties();
        foreach (var spike in UnityEngine.Object.FindObjectsByType<SpikeTrap>(FindObjectsInactive.Exclude))
        {
            if (spike.gameObject.scene != scene) continue;
            var t = spike.transform;
            Undo.RecordObject(t, "Nang gai len tren vung chet");
            t.position = new Vector3(t.position.x, -12, 0);
            PrefabUtility.RecordPrefabInstancePropertyModifications(t);
        }
    }

    void OnEnable()
    {
        minSize = new Vector2(390, 310);
        Scan();
    }

    void Scan()
    {
        var tiles = AssetDatabase.FindAssets("t:TileBase", new[] { "Assets" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<TileBase>).Where(t => t != null).ToArray();
        TileBase Pick(string key) => tiles.FirstOrDefault(t => t.name == key) ?? tiles.FirstOrDefault();
        if (floor == null) floor = Pick("Top");
        if (fill == null) fill = Pick("Middle");
        if (wood == null) wood = Pick("Single");
        if (stone == null) stone = Pick("Dungeon Tile Set_0");
        if (detail == null) detail = Pick("Dungeon Tile Set_1");
        prefabs.Clear();
        foreach (string id in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }))
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(id));
            if (p != null) prefabs[p.name] = p;
        }
    }

    static TileBase Field(string label, TileBase tile) =>
        (TileBase)EditorGUILayout.ObjectField(label, tile, typeof(TileBase), false);

    void OnGUI()
    {
        var scene = SceneManager.GetActiveScene();
        EditorGUILayout.LabelField("Canh dang mo", scene.name, EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Khung 160 o. Cho phep hoan tac bang Ctrl+Z. Khong tu luu canh.", MessageType.Info);
        floor = Field("Mat san da", floor);
        fill = Field("Than da", fill);
        wood = Field("San go mot chieu", wood);
        stone = Field("Tuong va vom", stone);
        detail = Field("Cot va trang tri", detail);
        if (GUILayout.Button("Quet lai tai nguyen")) Scan();
        string error = Check(scene);
        if (error != null) EditorGUILayout.HelpBox(error, MessageType.Warning);
        using (new EditorGUI.DisabledScope(error != null))
            if (GUILayout.Button("Dung ban do 5 khu", GUILayout.Height(34))) Build(scene);
    }

    string Check(Scene scene)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null ||
            !scene.IsValid() || !scene.isLoaded || EditorSceneManager.IsPreviewScene(scene))
            return "Hay mo canh thuong trong che do chinh sua.";
        if (scene.GetRootGameObjects().Any(g => g.name == RootName))
            return "Da co ban do. Hoan tac lan dung truoc neu muon dung lai.";
        if (LayerMask.NameToLayer("Ground") < 0 || LayerMask.NameToLayer("Player") < 0)
            return "Can co lop Ground va Player.";
        if (!floor || !fill || !wood || !stone || !detail) return "Chon du nam o Tile.";
        foreach (var tile in new[] { floor, fill, wood })
            if (tile is Tile t && t.colliderType == Tile.ColliderType.None)
                return "Tile san can co va cham: " + tile.name;
        return null;
    }

    void Build(Scene scene)
    {
        if (Check(scene) != null) return;
        Scan();
        missing.Clear();
        groundLayer = LayerMask.NameToLayer("Ground");
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        const string action = "Dung ban do 5 khu";
        Undo.SetCurrentGroupName(action);
        root = new GameObject(RootName).transform;
        try
        {
            if (root.gameObject.scene != scene) SceneManager.MoveGameObjectToScene(root.gameObject, scene);
            MakeGrid();
            Terrain();
            SetupCamera(scene);
            Atmosphere(scene);
            Populate();
            Undo.RegisterCreatedObjectUndo(root.gameObject, action);
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = root.gameObject;
            Debug.Log("Da dung 5 khu. Vi tri can bo sung: " + string.Join(", ", missing), root);
        }
        catch (Exception ex)
        {
            Undo.RevertAllDownToGroup(group);
            if (root != null) DestroyImmediate(root.gameObject);
            Debug.LogException(ex);
        }
    }

    static T Existing<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>()).FirstOrDefault();

    static GameObject Node(Transform parent, string name, float x = 0, float y = 0)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(x, y, 0);
        return go;
    }

    static GameObject Box(Transform parent, string name, float x, float y, float w, float h)
    {
        var go = Node(parent, name, x, y);
        var box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(w, h);
        box.isTrigger = true;
        return go;
    }

    void MakeGrid()
    {
        var grid = Node(root, "Grid").AddComponent<Grid>();
        Tilemap Layer(string name, int order, string tint)
        {
            var go = Node(grid.transform, "Tilemap_" + name);
            var map = go.AddComponent<Tilemap>();
            go.AddComponent<TilemapRenderer>().sortingOrder = order;
            ColorUtility.TryParseHtmlString(tint, out Color color);
            map.color = color;
            return map;
        }
        far = Layer("FarBG", -50, "#384456");
        wall = Layer("WallBG", -30, "#555E70");
        ground = Layer("Ground", -5, "#FFFFFF");
        oneWay = Layer("OneWay", -4, "#E2B888");
        decor = Layer("Decor", -2, "#ABA1A1");
        front = Layer("Foreground", 50, "#161827BB");
        foreach (var map in new[] { ground, oneWay })
        {
            map.gameObject.layer = groundLayer;
            map.gameObject.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
            var col = map.gameObject.AddComponent<TilemapCollider2D>();
            if (map == ground)
            {
                var composite = map.gameObject.AddComponent<CompositeCollider2D>();
                composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
                col.compositeOperation = Collider2D.CompositeOperation.Merge;
            }
            else
            {
                var effect = map.gameObject.AddComponent<PlatformEffector2D>();
                effect.useOneWay = true;
                effect.surfaceArc = 160f;
                col.usedByEffector = true;
            }
        }
        foreach (var map in new[] { far, front })
        {
            var parallax = map.gameObject.AddComponent<MultiAxisParallax>();
            parallax.factor = map == front ? Vector2.one * 1.2f : new Vector2(0.72f, 0.85f);
            parallax.referencePosition = new Vector2(80, 4);
        }
    }

    // Khoang ngang tinh tu trai den truoc canh phai. Y la cao do mat san.
    static void Paint(Tilemap map, TileBase tile, int left, int right, int bottom, int top)
    {
        if (right <= left || top <= bottom) return;
        var area = new BoundsInt(left, bottom, 0, right - left, top - bottom, 1);
        int count = area.size.x * area.size.y;
        if (tile is not Tile basic || basic.sprite == null)
        {
            map.SetTilesBlock(area, Enumerable.Repeat(tile, count).ToArray());
            return;
        }

        // Moi bo anh co the dung ti le pixel khac nhau. Chi can chinh o trong canh.
        var sprite = basic.sprite;
        var size = sprite.rect.size / sprite.pixelsPerUnit;
        if (size.x <= 0f || size.y <= 0f) throw new InvalidOperationException(tile.name);
        var pivot = sprite.pivot;
        var offset = new Vector3(pivot.x / sprite.rect.width - 0.5f, pivot.y / sprite.rect.height - 0.5f);
        var matrix = Matrix4x4.TRS(offset, Quaternion.identity, new Vector3(1f / size.x, 1f / size.y, 1f));
        var cells = new TileChangeData[count];
        int i = 0;
        foreach (var cell in area.allPositionsWithin)
            cells[i++] = new TileChangeData(cell, tile, basic.color, matrix * basic.transform);
        map.SetTiles(cells, true);
    }

    void Rock(int a, int b, int y, int depth = 2)
    {
        Paint(ground, fill, a, b, y - depth, y - 1);
        Paint(ground, floor, a, b, y - 1, y);
    }

    void Deck(int a, int b, int y) => Paint(oneWay, wood, a, b, y - 1, y);

    void Arch(int a, int b, int baseline, int spring, int height)
    {
        for (int x = a; x < b; x++)
        {
            float u = Mathf.Abs((2f * (x - a) + 1) / (b - a) - 1f);
            int y = spring + Mathf.RoundToInt(height * Mathf.Sqrt(1f - u * u));
            Paint(wall, stone, x, x + 1, y, y + 2);
            if (x == a || x == b - 1) Paint(wall, stone, x, x + 1, baseline, y);
        }
    }

    void Terrain()
    {
        Paint(far, stone, -4, 164, -19, 30);
        Paint(wall, stone, 8, 36, -11, 0);
        Paint(wall, stone, 78, 112, 0, 19);
        Arch(0, 20, 0, 10, 6);
        Arch(20, 38, 0, 10, 6);
        Arch(38, 78, -14, 9, 7);
        Arch(78, 112, 0, 16, 5);
        Arch(112, 160, 0, 13, 11);
        for (int x = 112; x < 160; x += 12) Arch(x, x + 12, 0, 10, 7);
        foreach (int x in new[] { 4, 27, 43, 57, 74, 89, 101, 119, 136, 152 })
            Paint(decor, detail, x, x + 1, 9 + x % 4, 16);
        foreach (int x in new[] { -10, 14, 32, 65, 98, 120, 145, 168 })
            Paint(front, detail, x, x + 1, 8 + x % 3, 24);

        // Phe tich, hai mieng ham va hoc ruong tren cao.
        Rock(-2, 0, 17, 30);
        Rock(0, 9, 0);
        Deck(9, 13, 0);
        Rock(13, 19, 0);
        Deck(19, 23, 0);
        Rock(23, 39, 0);
        Deck(39, 43, 0);
        Deck(6, 15, 3);
        Deck(13, 24, 6);
        Deck(22, 29, 9);
        Rock(29, 37, 9);
        Rock(36, 38, 14, 5);
        Rock(29, 38, 15);
        Rock(6, 8, 0, 13);
        Rock(8, 40, -10, 3);
        Rock(14, 16, -2, 4);
        foreach (int y in new[] { -8, -5, -2 }) Deck(9, 13, y);
        Deck(19, 23, -5);
        Deck(35, 41, -8);
        Deck(38, 46, -5);
        Deck(39, 46, -2);

        // Hai nhip vuot vuc va dao giua.
        Rock(56, 60, 0, 3);
        Rock(73, 160, 0, 5);
        Rock(40, 73, -15, 2);
        Rock(160, 162, 25, 30);

        // Ba tang thap, loi len so le va be chia khoa.
        Deck(80, 87, 3);
        Deck(84, 106, 6);
        Deck(101, 109, 9);
        Deck(93, 104, 12);
        Deck(84, 96, 15);
        Rock(96, 101, 16);
        Rock(109, 112, 21, 17);
        for (int x = 112; x < 160; x++)
        {
            float u = (x - 135.5f) / 24f;
            int height = 14 + Mathf.RoundToInt(11 * Mathf.Sqrt(1 - u * u));
            Rock(x, x + 1, 28, 28 - height);
        }
        foreach (var map in new[] { far, wall, ground, oneWay, decor, front }) map.CompressBounds();
    }

    void SetupCamera(Scene scene)
    {
        var bounds = Node(root, "CameraBounds").AddComponent<PolygonCollider2D>();
        bounds.isTrigger = true;
        bounds.gameObject.layer = 2;
        bounds.points = new[] { new Vector2(0,-17), new Vector2(0,28),
            new Vector2(160,28), new Vector2(160,-17) };
        bounds.excludeLayers = ~0;
        var main = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Camera>())
            .FirstOrDefault(c => c.CompareTag("MainCamera"));
        if (main == null)
        {
            main = Node(root, "Main Camera").AddComponent<Camera>();
            main.tag = "MainCamera";
            main.transform.position = new Vector3(12, 4, -10);
            main.orthographic = true;
            main.orthographicSize = 6.8f;
            main.clearFlags = CameraClearFlags.SolidColor;
            main.backgroundColor = new Color(0.035f, 0.045f, 0.075f);
        }
        if (main.GetComponent<CinemachineBrain>() == null)
        {
            if (main.transform.IsChildOf(root)) main.gameObject.AddComponent<CinemachineBrain>();
            else Undo.AddComponent<CinemachineBrain>(main.gameObject);
        }
        cam = Existing<CinemachineCamera>(scene);
        if (cam == null)
        {
            cam = Node(root, "Camera_5_Zones").AddComponent<CinemachineCamera>();
            cam.transform.position = new Vector3(12, 4, -10);
            cam.Lens.OrthographicSize = 6.8f;
            cam.Lens.ModeOverride = LensSettings.OverrideModes.Orthographic;
            cam.gameObject.AddComponent<CinemachinePositionComposer>();
            var player = Existing<PlayerInputReader>(scene);
            if (player != null) cam.Follow = player.transform;
        }
        var confiner = cam.GetComponent<CinemachineConfiner2D>();
        bool owned = cam.transform.IsChildOf(root);
        if (confiner == null) confiner = owned ? cam.gameObject.AddComponent<CinemachineConfiner2D>()
            : Undo.AddComponent<CinemachineConfiner2D>(cam.gameObject);
        if (!owned) Undo.RecordObject(confiner, "Gan bien camera");
        confiner.BoundingShape2D = bounds;
        confiner.InvalidateBoundingShapeCache();
        if (PrefabUtility.IsPartOfPrefabInstance(confiner))
            PrefabUtility.RecordPrefabInstancePropertyModifications(confiner);
    }

    void Atmosphere(Scene scene)
    {
        global = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Light2D>())
            .FirstOrDefault(l => l.lightType == Light2D.LightType.Global && l.enabled);
        if (global == null)
        {
            global = Node(root, "Global Light 2D").AddComponent<Light2D>();
            global.lightType = Light2D.LightType.Global;
            global.color = new Color(1f, 0.78f, 0.62f);
            global.intensity = 0.56f;
        }
        if (!Existing<ZoneTitleBanner>(scene))
        {
            var ui = new GameObject("ZoneTitleBanner", typeof(RectTransform), typeof(Canvas));
            ui.transform.SetParent(root, false);
            var canvas = ui.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60;
            var scaler = ui.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            var text = new GameObject("Title", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            text.transform.SetParent(ui.transform, false);
            text.rectTransform.anchorMin = new Vector2(0.05f, 0.72f);
            text.rectTransform.anchorMax = new Vector2(0.95f, 0.9f);
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
            text.alignment = TextAlignmentOptions.Center;
            text.characterSpacing = 7f;
            text.fontSize = 42;
            text.fontWeight = FontWeight.Light;
            text.color = new Color(1f, 0.94f, 0.78f);
            text.raycastTarget = false;
            ui.AddComponent<ZoneTitleBanner>().title = text;
            ui.GetComponent<CanvasGroup>().alpha = 0;
        }
        Zone(1, "Ruins", "PHẾ TÍCH LỐI VÀO", 0, 38, -2, 24, "#FFD0A2", 0.56f, 6.8f, 1.4f);
        Zone(2, "CrystalAbyss", "VỰC PHA LÊ SÂU", 38, 78, -17, 24, "#76D9FF", 0.48f, 8.8f, -1f);
        Zone(3, "Crypt", "HẦM MỘ ĐƯỜNG TẮT", 8, 38, -14, -2, "#998AA3", 0.32f, 5.5f, 0.5f);
        Zone(4, "Watchtower", "THÁP CANH", 78, 112, -5, 28, "#FFCE78", 0.58f, 7.4f, 2f);
        Zone(5, "BossCathedral", "THÁNH ĐƯỜNG BOSS", 112, 160, -5, 28, "#ED6474", 0.44f, 9.2f, 3f);
    }

    void Zone(int id, string key, string title, int left, int right, int low, int high,
        string hex, float intensity, float zoom, float offset)
    {
        zones[id] = Node(root, $"Zone_{id:00}_{key}").transform;
        var go = Box(zones[id], "Atmosphere", (left + right) / 2f, (low + high) / 2f,
            right - left, high - low);
        var trigger = go.AddComponent<ZoneAtmosphereTrigger>();
        trigger.zoneTitle = title;
        ColorUtility.TryParseHtmlString(hex, out Color tint);
        using var so = new SerializedObject(trigger);
        so.FindProperty("preset").enumValueIndex = 0;
        so.FindProperty("targetAmbientColor").colorValue = tint;
        so.FindProperty("targetIntensity").floatValue = intensity;
        so.FindProperty("globalLight").objectReferenceValue = global;
        so.FindProperty("playerLayer").intValue = LayerMask.GetMask("Player");
        so.ApplyModifiedPropertiesWithoutUndo();
        var cameraZone = go.AddComponent<CameraZoneTrigger>();
        cameraZone.cam = cam;
        cameraZone.orthographicSize = zoom;
        cameraZone.targetOffsetY = offset;
    }

    GameObject Place(int zone, string key, float x, float y, string label = null)
    {
        string name = label ?? key;
        if (!prefabs.TryGetValue(key, out var prefab) || prefab == null)
        {
            missing.Add(name);
            return Node(zones[zone], "MARKER_" + name, x, y);
        }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, zones[zone]);
        go.name = name;
        go.transform.position = new Vector3(x, y, 0);
        PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
        PrefabUtility.RecordPrefabInstancePropertyModifications(go);
        return go;
    }

    static void References(Component target, string field, params UnityEngine.Object[] items)
    {
        if (target == null) return;
        using var so = new SerializedObject(target);
        var list = so.FindProperty(field);
        list.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    void Bridge(string key, float a, float b)
    {
        var platform = Place(2, "MovingPlatform", a, -0.2f, "MovingPlatform_" + key);
        var start = Node(zones[2], key + "_Start", a, -0.2f);
        var end = Node(zones[2], key + "_End", b, -0.2f);
        References(platform.GetComponent<MovingPlatform>(), "waypoints", start.transform, end.transform);
    }

    void Lamp(int zone, float x, float y, string hex, float radius)
    {
        var lamp = Node(zones[zone], "Light_" + hex, x, y).AddComponent<Light2D>();
        lamp.lightType = Light2D.LightType.Point;
        ColorUtility.TryParseHtmlString(hex, out Color color);
        lamp.color = color;
        lamp.pointLightOuterRadius = radius;
        lamp.intensity = 1.3f;
        lamp.gameObject.AddComponent<TorchFlicker2D>();
    }

    // Dung cac chi tiet nho tu sprite co san, khong tao tai nguyen tren dia.
    Sprite partSprite;

    SpriteRenderer Part(Transform parent, string name, float x, float y, float w, float h,
        string hex, int order, float angle = 0)
    {
        var part = Node(parent, name, x, y);
        var renderer = part.AddComponent<SpriteRenderer>();
        renderer.sprite = partSprite;
        renderer.sortingOrder = order;
        ColorUtility.TryParseHtmlString(hex, out Color tint);
        renderer.color = tint;
        Vector3 size = partSprite.bounds.size;
        part.transform.localScale = new Vector3(w / size.x, h / size.y, 1f);
        part.transform.localRotation = Quaternion.Euler(0, 0, angle);
        return renderer;
    }

    void Shrine(int zone, string name, float x)
    {
        var go = Box(zones[zone], name, x, 0.6f, 1.8f, 2f);
        var shrine = go.AddComponent<CheckpointShrine>();
        var t = go.transform;
        Part(t, "Chan da", 0, -0.48f, 1.35f, 0.24f, "#435066", 1);
        Part(t, "Than be", 0, -0.14f, 0.84f, 0.52f, "#667691", 1);
        Part(t, "Ngoc", 0, -0.14f, 0.23f, 0.23f, "#69ECFF", 2, 45);
        Part(t, "Mieng be", 0, 0.19f, 1.2f, 0.21f, "#9BA9B6", 2);
        var flame = Part(t, "Lua xanh", 0, 0.64f, 0.52f, 0.52f, "#408CBFCC", 3, 45);
        Part(t, "Loi lua", 0, 0.53f, 0.24f, 0.24f, "#BCFFFF", 4, 45);
        var light = Node(t, "Hao quang", 0, 0.64f).AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Point;
        light.color = flame.color;
        light.intensity = 0.7f;
        light.pointLightOuterRadius = 2.7f;
        light.gameObject.AddComponent<TorchFlicker2D>();
        using var so = new SerializedObject(shrine);
        so.FindProperty("shrineLight").objectReferenceValue = light;
        so.FindProperty("flameRenderer").objectReferenceValue = flame;
        so.FindProperty("playerLayer").intValue = LayerMask.GetMask("Player");
        so.FindProperty("activateOnTouch").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    void Pendulum(string side, float x, float phase)
    {
        const float length = 4.1f;
        var go = Node(zones[2], "PendulumTrap_" + side, x, 5);
        var body = go.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        var trap = go.AddComponent<PendulumTrap>();
        using var so = new SerializedObject(trap);
        so.FindProperty("phaseOffset").floatValue = phase;
        so.FindProperty("gizmoArmLength").floatValue = length;
        so.FindProperty("targetLayers").intValue = LayerMask.GetMask("Player");
        so.ApplyModifiedPropertiesWithoutUndo();

        var t = go.transform;
        Part(t, "Chot treo", 0, 0, 0.38f, 0.38f, "#D6A55F", 3, 45);
        for (int i = 1; i <= 16; i++)
            Part(t, "Mat xich " + i, 0, -i * 0.23f, i % 2 == 0 ? 0.17f : 0.085f,
                0.29f, i % 2 == 0 ? "#8394A3" : "#425065", 2);

        // Chi qua cau gay sat thuong. Su kien va cham chuyen ve than vat ly o truc treo.
        var head = Node(t, "Qua cau gai", 0, -length);
        var hit = head.AddComponent<CircleCollider2D>();
        hit.isTrigger = true;
        hit.radius = 0.68f;
        var ball = head.transform;
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI / 4;
            Part(ball, "Gai " + i, Mathf.Cos(a) * 0.49f, Mathf.Sin(a) * 0.49f,
                0.34f, 0.34f, "#D1E1E7", 3, 45 + i * 45);
        }
        Part(ball, "Vien thep", 0, 0, 0.88f, 0.88f, "#354358", 4);
        Part(ball, "Mat thep", 0, 0, 0.74f, 0.74f, "#65768A", 5, 45);
        Part(ball, "Loi do", 0, 0, 0.29f, 0.29f, "#FF5936", 6, 45);
    }

    void Lever(GameObject gate)
    {
        var go = Box(zones[3], "ShortcutLever", 31, -9, 2, 2);
        int enemy = LayerMask.NameToLayer("Enemy");
        if (enemy >= 0) go.layer = enemy;
        var lever = go.AddComponent<ShortcutLever>();
        lever.gate = gate;
        Part(go.transform, "De sat", 0, -0.86f, 1.36f, 0.28f, "#555261", 1);
        Part(go.transform, "Ban le", 0, -0.66f, 0.54f, 0.54f, "#BD8044", 4, 45);
        var handle = Node(go.transform, "Tay gat", 0, -0.66f).transform;
        handle.localRotation = Quaternion.Euler(0, 0, 30);
        Part(handle, "Can sat", 0, 0.55f, 0.14f, 1.1f, "#E2BA7F", 2);
        Part(handle, "Num do", 0, 1.09f, 0.34f, 0.34f, "#FF532F", 3, 45);
        lever.handle = handle;
    }

    void Populate()
    {
        partSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        if (partSprite == null) partSprite = ground.GetSprite(new Vector3Int(1, -1, 0));
        if (partSprite == null) throw new InvalidOperationException("Khong tim thay sprite de dung chi tiet.");
        Node(zones[1], "PlayerSpawn", 3, 1);
        Shrine(1, "Checkpoint_01", 6);
        Place(1, "Skeleton", 26, 1);
        Place(1, "Skeleton", 33, 1);
        Place(1, "Chest", 33, 9.6f, "Chest_Secret");
        Lamp(1, 3, 3, "#FF852A", 6);
        Lamp(1, 17, 3, "#FF9E37", 6);
        Lamp(1, 33, 11, "#FFC261", 5);

        Bridge("West", 44.5f, 54.5f);
        Bridge("East", 61.5f, 71.5f);
        Pendulum("West", 49, 0f);
        Pendulum("East", 67, Mathf.PI * 0.5f);
        for (int x = 40; x < 73; x++) Place(2, "SpikeTrap", x + 0.5f, -12f);
        Box(zones[2], "KillZone", 56.5f, -14.7f, 33, 1.4f).AddComponent<KillZone>();
        Lamp(2, 41, 2, "#38DFFF", 8);
        Lamp(2, 58, -3, "#3ACFFF", 9);
        Lamp(2, 73, 2, "#2CDAFF", 7);

        Place(3, "Chest", 11, -9.4f);
        Place(3, "PotionPrefab", 24, -9);
        var gate = Place(3, "LockedGate", 15, -8, "ShortcutGate");
        var lockScript = gate.GetComponent<LockedGate>();
        if (lockScript != null)
        {
            // Khong cho cong duong tat tu tru chia khoa khi va cham.
            using var settings = new SerializedObject(lockScript);
            settings.FindProperty("playerLayer").intValue = 1 << 2;
            settings.ApplyModifiedPropertiesWithoutUndo();
            lockScript.enabled = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(lockScript);
        }
        Lever(gate);
        Lamp(3, 30, -7, "#FF832E", 5);
        Lamp(3, 12, -8, "#F9914D", 4);

        Shrine(4, "Checkpoint_02", 99);
        Place(4, "LockedGate", 110.5f, 2);
        var melee = Place(4, "Skeleton", 90, 7);
        var ranged = Place(4, "RangedEnemy", 99, 7);
        var arena = Box(zones[4], "EnemyArena", 95, 8, 22, 4).AddComponent<EnemyArenaTrigger>();
        References(arena, "arenaEnemies", melee.GetComponentInChildren<Health>(), ranged.GetComponentInChildren<Health>());
        Place(4, "KeyPrefab", 98, 17, "GoldenKey");
        Lamp(4, 98, 17, "#FFCF40", 6);
        Lamp(4, 87, 8, "#FFAE41", 6);
        Lamp(4, 105, 4, "#FFB24A", 6);

        Place(5, "Boss", 138, 2);
        Place(5, "LevelPortal", 155, 1.5f);
        Lamp(5, 119, 4, "#FF3828", 8);
        Lamp(5, 138, 3, "#F42246", 10);
        Lamp(5, 149, 4, "#FF5034", 7);
        Lamp(5, 155, 2, "#576AFF", 6);
    }
}
