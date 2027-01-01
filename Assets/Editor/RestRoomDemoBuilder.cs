using System.Linq;
using DungeonDACN.Level;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DungeonDACN.EditorTools
{
    /// <summary>
    /// Creates a clean, modular RestRoom_Demo scene split into two top-level groups:
    /// - ART (REPLACE WITH FINAL SCENE): placeholder background & station visuals
    /// - LOGIC (KEEP WHEN SWAPPING ART): collider, anchors, and RestRoomController
    /// Open via: Tools > Dungeon > Build RestRoom Demo Scene
    /// </summary>
    public static class RestRoomDemoBuilder
    {
        const string DemoScenePath = "Assets/Scenes/RestRoom_Demo.unity";
        const string MainScenePath = "Assets/Scenes/RestRoom.unity";

        [MenuItem("Tools/Dungeon/Add Side Walls to Current Scene")]
        public static void AddSideWallsToCurrentScene()
        {
            var logicRoot = GameObject.Find("--- LOGIC (KEEP WHEN SWAPPING ART) ---");
            Transform parent = logicRoot != null ? logicRoot.transform : null;

            GameObject EnsureWall(string name, Vector3 pos)
            {
                var existing = GameObject.Find(name);
                if (existing != null) return existing;
                var go = new GameObject(name);
                Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
                if (parent != null) go.transform.SetParent(parent, false);
                go.transform.position = pos;
                var col = go.AddComponent<BoxCollider2D>();
                col.size = new Vector2(0.8f, 14f);
                return go;
            }

            var left = EnsureWall("LeftWallCollider", new Vector3(-9.65f, 0.5f, 0f));
            var right = EnsureWall("RightWallCollider", new Vector3(9.65f, 0.5f, 0f));
            Selection.objects = new Object[] { left, right };
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        [MenuItem("Tools/Dungeon/Build RestRoom Demo Scene")]
        public static void BuildDemoScene()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera framed to show the entire 16:9 Rest Room hall
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.2f;
            cam.backgroundColor = new Color(0.06f, 0.05f, 0.09f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            camGo.AddComponent<AudioListener>();

            // Global Light 2D dimmed gently (0.78) so the 4 station spotlights pop beautifully
            var lightGo = new GameObject("Global Light 2D");
            var globalLight = lightGo.AddComponent<UnityEngine.Rendering.Universal.Light2D>();
            globalLight.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Global;
            globalLight.intensity = 0.78f;
            globalLight.color = new Color(0.95f, 0.93f, 1.0f, 1f);

            // 1. ART GROUP: Clean empty hall background + 4 animated sprite sheets (7x4 = 28 frames, 14 fps)
            var artRoot = new GameObject("--- ART (REPLACE WITH FINAL SCENE) ---");
            var cleanBg = Resources.Load<Texture2D>("RestRoom/RestRoom_CleanBG");
            if (cleanBg != null)
            {
                var bgGo = new GameObject("RestRoomHall_BG");
                bgGo.transform.SetParent(artRoot.transform, false);
                bgGo.transform.position = new Vector3(0f, 0f, 1f);
                var sr = bgGo.AddComponent<SpriteRenderer>();
                sr.sortingOrder = -10;
                var litShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default") ?? Shader.Find("Sprites/Default");
                if (litShader != null)
                    sr.sharedMaterial = new Material(litShader);
                float ppu = cleanBg.height / 10.4f;
                sr.sprite = Sprite.Create(cleanBg, new Rect(0, 0, cleanBg.width, cleanBg.height), new Vector2(0.5f, 0.5f), ppu);
            }
            else
            {
                CreateBlock("BG_Placeholder", artRoot.transform, new Vector3(0f, 0.6f, 1f), new Vector3(22f, 12f, 1f), new Color(0.14f, 0.11f, 0.18f), -10);
            }

            // Animated landmarks placed along the stone floor (y = -3.05f)
            const float floorY = -3.05f;
            CreateAnimatedStation("CongTim_Anim", artRoot.transform, "RestRoom/congtim_sheet", new Vector3(-7.4f, floorY, 0f), 7, 4, 28, 14f, 5.4f, new Vector2(0.5f, 0.08f), 1);
            CreateAnimatedStation("OwlShop_Anim", artRoot.transform, "RestRoom/owl_sheet", new Vector3(-3.1f, floorY, 0f), 7, 4, 28, 14f, 4.3f, new Vector2(0.5f, 0.08f), 1);
            CreateAnimatedStation("FountainHeal_Anim", artRoot.transform, "RestRoom/fountain_sheet", new Vector3(3.4f, floorY, 0f), 7, 4, 28, 14f, 3.8f, new Vector2(0.5f, 0.08f), 1);
            CreateAnimatedStation("GoldenPortal_Anim", artRoot.transform, "RestRoom/golden_cutout_sheet", new Vector3(7.4f, floorY, 0f), 7, 4, 28, 14f, 4.7f, new Vector2(0.5f, 0.0f), 1);

            // 2. LOGIC GROUP (aligned precisely to the 4 animated stations)
            var logicRoot = new GameObject("--- LOGIC (KEEP WHEN SWAPPING ART) ---");

            var groundGo = new GameObject("GroundCollider");
            groundGo.transform.SetParent(logicRoot.transform, false);
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer >= 0) groundGo.layer = groundLayer;
            groundGo.transform.position = new Vector3(0f, -3.55f, 0f);
            var groundCol = groundGo.AddComponent<BoxCollider2D>();
            groundCol.size = new Vector2(20f, 1.0f);

            // Invisible left & right boundary walls so the Player cannot fall off the map
            var leftWall = new GameObject("LeftWallCollider");
            leftWall.transform.SetParent(logicRoot.transform, false);
            leftWall.transform.position = new Vector3(-9.65f, 0.5f, 0f);
            leftWall.AddComponent<BoxCollider2D>().size = new Vector2(0.8f, 14f);

            var rightWall = new GameObject("RightWallCollider");
            rightWall.transform.SetParent(logicRoot.transform, false);
            rightWall.transform.position = new Vector3(9.65f, 0.5f, 0f);
            rightWall.AddComponent<BoxCollider2D>().size = new Vector2(0.8f, 14f);

            var spawnAnchor = CreateAnchor("SpawnPoint_CongTim", logicRoot.transform, new Vector3(-7.4f, -2.2f, 0f));
            var shopAnchor = CreateAnchor("ShopStation_ConCu", logicRoot.transform, new Vector3(-3.1f, -2.3f, 0f));
            var craftAnchor = CreateAnchor("CraftStation_BanGhep", logicRoot.transform, new Vector3(0.2f, -2.3f, 0f));
            var healAnchor = CreateAnchor("HealStation_DaiPhun", logicRoot.transform, new Vector3(3.4f, -2.3f, 0f));
            var exitAnchor = CreateAnchor("ExitPortal_CongVang", logicRoot.transform, new Vector3(7.4f, -2.3f, 0f));

            // Add atmospheric lighting & particle FX to the 2 portals, Owl Shop, and Fountain
            spawnAnchor.gameObject.AddComponent<RestRoomStationFX>().Configure(RestRoomStationKind.PurplePortal);
            shopAnchor.gameObject.AddComponent<RestRoomStationFX>().Configure(RestRoomStationKind.OwlShop);
            healAnchor.gameObject.AddComponent<RestRoomStationFX>().Configure(RestRoomStationKind.FountainHeal);
            exitAnchor.gameObject.AddComponent<RestRoomStationFX>().Configure(RestRoomStationKind.GoldPortal);

            // Apply Player prefab directly into the Rest Room if it exists
            var playerPrefab = Resources.Load<GameObject>("Prefabs/Player");
            if (playerPrefab != null)
            {
                var playerInst = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
                playerInst.name = "Player";
                playerInst.transform.position = spawnAnchor.position;
            }

            var controller = logicRoot.AddComponent<RestRoomController>();
            var so = new SerializedObject(controller);
            so.FindProperty("spawnPoint").objectReferenceValue = spawnAnchor;
            so.FindProperty("shopStationPoint").objectReferenceValue = shopAnchor;
            so.FindProperty("craftStationPoint").objectReferenceValue = craftAnchor;
            so.FindProperty("healStationPoint").objectReferenceValue = healAnchor;
            so.FindProperty("exitPortalPoint").objectReferenceValue = exitAnchor;
            so.ApplyModifiedPropertiesWithoutUndo();

            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.CreateFolder("Assets", "Scenes");

            // Save as both RestRoom_Demo.unity AND main RestRoom.unity
            EditorSceneManager.SaveScene(scene, DemoScenePath);
            EditorSceneManager.SaveScene(scene, MainScenePath);

            // Ensure RestRoom.unity is in Build Settings
            var scenes = EditorBuildSettings.scenes.ToList();
            if (!scenes.Any(s => s.path == MainScenePath))
            {
                scenes.Add(new EditorBuildSettingsScene(MainScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }

            EditorUtility.DisplayDialog(
                "Hoàn tất",
                $"Đã áp dụng Player Prefab, hiệu ứng đèn + hạt cho 4 khu vực và lưu làm scene chính:\n{MainScenePath}",
                "OK");
        }

        static void CreateAnimatedStation(
            string name,
            Transform parent,
            string resourcePath,
            Vector3 pos,
            int cols,
            int rows,
            int frameCount,
            float fps,
            float worldHeight,
            Vector2 pivot,
            int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = sortingOrder;
            var litShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default") ?? Shader.Find("Sprites/Default");
            if (litShader != null)
                sr.sharedMaterial = new Material(litShader);

            var anim = go.AddComponent<RestRoomSpriteAnimator>();
            anim.Configure(resourcePath, cols, rows, frameCount, fps, worldHeight, pivot);
        }

        static Transform CreateAnchor(string name, Transform parent, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            return go.transform;
        }

        static void CreateBlock(string name, Transform parent, Vector3 pos, Vector3 scale, Color color, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = sortingOrder;
            sr.color = color;

            var tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        }
    }
}
