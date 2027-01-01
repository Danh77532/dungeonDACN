#if UNITY_EDITOR
using System.Collections.Generic;
using DungeonDACN.Level;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DungeonDACN.EditorTools
{
    public static class BossRoomBuilder
    {
        const string ScenePath = "Assets/Scenes/BossRoom.unity";

        static readonly string[] BossPrefabPaths =
        {
            "Assets/Prefabs/Creatures/Boss_01_HoaSon.prefab",
            "Assets/Prefabs/Creatures/Boss_02_LongMay.prefab",
            "Assets/Prefabs/Creatures/HocVien/Boss_03_LocVuong.prefab",
            "Assets/Prefabs/Creatures/HocVien/Boss_04_NgaiTrang.prefab",
            "Assets/Prefabs/Creatures/HocVien/Boss_05_ThoRenKhongLo.prefab",
            "Assets/Prefabs/Creatures/HocVien/Boss_06_ThoDongHo.prefab",
            "Assets/Prefabs/Creatures/HocVien/Boss_07_HieuTruongHacNguyet.prefab"
        };

        [MenuItem("Tools/Dungeon/Build BossRoom Scene")]
        public static void BuildBossRoomScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.6f;
            cam.backgroundColor = new Color(0.05f, 0.04f, 0.08f, 1f);
            camGo.transform.position = new Vector3(0f, 0.5f, -10f);
            camGo.AddComponent<AudioListener>();

            // Global Light 2D (URP) if available
            var lightType = System.Type.GetType("UnityEngine.Rendering.Universal.Light2D, Unity.RenderPipelines.Universal.Runtime");
            if (lightType != null)
            {
                var lGo = new GameObject("Global Light 2D");
                var l = lGo.AddComponent(lightType);
                var propType = lightType.GetProperty("lightType");
                var propInt = lightType.GetProperty("intensity");
                propType?.SetValue(l, 4); // Global
                propInt?.SetValue(l, 0.85f);
            }

            // Atmospheric background using existing RestRoom background tinted moody dark crimson
            var bgTex = Resources.Load<Texture2D>("RestRoom/RestRoom_CleanBG");
            if (bgTex != null)
            {
                var bgGo = new GameObject("BossArenaBackground");
                bgGo.transform.position = new Vector3(0f, 0.5f, 2f);
                var sr = bgGo.AddComponent<SpriteRenderer>();
                sr.sprite = Sprite.Create(bgTex, new Rect(0, 0, bgTex.width, bgTex.height), new Vector2(0.5f, 0.5f), 82f);
                sr.color = new Color(0.58f, 0.42f, 0.52f, 1f);
                sr.sortingOrder = -20;
                bgGo.transform.localScale = new Vector3(1.45f, 1.25f, 1f);
            }

            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer < 0) groundLayer = 0;

            // Ground floor collider
            var floor = new GameObject("Ground");
            floor.layer = groundLayer;
            floor.transform.position = new Vector3(0f, -4.1f, 0f);
            var fCol = floor.AddComponent<BoxCollider2D>();
            fCol.size = new Vector2(24f, 1.2f);
            var fSr = floor.AddComponent<SpriteRenderer>();
            fSr.sprite = CreateSolidSprite(new Color(0.16f, 0.12f, 0.18f, 1f));
            floor.transform.localScale = new Vector3(24f, 1.2f, 1f);
            fSr.sortingOrder = -5;

            // Left & Right side walls so player/boss cannot leave arena
            var leftWall = new GameObject("Wall_Left");
            leftWall.layer = groundLayer;
            leftWall.transform.position = new Vector3(-10.8f, 1f, 0f);
            leftWall.AddComponent<BoxCollider2D>().size = new Vector2(1.2f, 14f);

            var rightWall = new GameObject("Wall_Right");
            rightWall.layer = groundLayer;
            rightWall.transform.position = new Vector3(10.8f, 1f, 0f);
            rightWall.AddComponent<BoxCollider2D>().size = new Vector2(1.2f, 14f);

            // Spawn points
            var playerSpawn = new GameObject("PlayerSpawn").transform;
            playerSpawn.position = new Vector3(-7.0f, -2.5f, 0f);

            var bossSpawn = new GameObject("BossSpawn").transform;
            bossSpawn.position = new Vector3(4.5f, -2.1f, 0f);

            // Exit golden portal (unlocked after defeating boss)
            var exitPortal = new GameObject("ExitGoldenPortal");
            exitPortal.transform.position = new Vector3(7.6f, -3.5f, 0f);
            var pSr = exitPortal.AddComponent<SpriteRenderer>();
            pSr.sortingOrder = 2;
            var anim = exitPortal.AddComponent<RestRoomSpriteAnimator>();
            anim.Configure("RestRoom/golden_cutout_sheet", 7, 4, 28, 14f, 4.2f, new Vector2(0.5f, 0f));
            exitPortal.SetActive(false);

            // Gather all existing Boss prefabs
            var bosses = new List<GameObject>();
            foreach (var path in BossPrefabPaths)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null) bosses.Add(prefab);
            }

            // BossRoomController
            var ctrlGo = new GameObject("BossRoomController");
            var ctrl = ctrlGo.AddComponent<BossRoomController>();
            ctrl.SetReferences(playerSpawn, bossSpawn, exitPortal, bosses);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog("Thành công",
                $"Đã tạo xong BossRoom.unity với {bosses.Count} Boss ngẫu nhiên và tự thêm vào Build Settings!",
                "OK");
        }

        static Sprite CreateSolidSprite(Color c)
        {
            var tex = new Texture2D(4, 4);
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                    tex.SetPixel(x, y, c);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        }

        static void AddSceneToBuildSettings(string path)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var s in list)
                if (s.path == path) return;
            list.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
#endif
