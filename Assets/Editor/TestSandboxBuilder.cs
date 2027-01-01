using System.Collections.Generic;
using System.IO;
using System.Linq;
using DungeonDACN.Level;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DungeonDACN.EditorTools
{
    /// <summary>
    /// Builds a simple TestSandbox scene with:
    /// - Shared Player prefab
    /// - Cheat Pillar (+9999 Gold & +9999 Skill Points)
    /// - Shop Station (6x2 buy/sell + refresh + buy SP)
    /// - Craft Station (Pentagram Craft Book)
    /// - Enemy Spawner Pillar (all 15 enemies + 7 bosses)
    /// Open via: Tools > Dungeon > Build Test Sandbox Scene
    /// </summary>
    public static class TestSandboxBuilder
    {
        const string ScenePath = "Assets/Scenes/TestSandbox.unity";

        [MenuItem("Tools/Dungeon/Build Test Sandbox Scene")]
        public static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.8f;
            cam.backgroundColor = new Color(0.08f, 0.08f, 0.12f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            camGo.transform.position = new Vector3(0f, 0.5f, -10f);
            camGo.AddComponent<AudioListener>();

            // Global Light 2D
            var lightGo = new GameObject("Global Light 2D");
            var gl = lightGo.AddComponent<Light2D>();
            gl.lightType = Light2D.LightType.Global;
            gl.intensity = 1.0f;
            gl.color = Color.white;

            // Ground & side boundary walls
            var floor = CreateBlock("GroundFloor", null, new Vector3(0f, -3.5f, 0f), new Vector3(28f, 1.2f, 1f), new Color(0.22f, 0.21f, 0.27f), 0);
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer >= 0) floor.layer = groundLayer;
            floor.AddComponent<BoxCollider2D>();

            var lw = new GameObject("LeftWall");
            lw.transform.position = new Vector3(-13.8f, 1f, 0f);
            lw.AddComponent<BoxCollider2D>().size = new Vector2(0.8f, 16f);

            var rw = new GameObject("RightWall");
            rw.transform.position = new Vector3(13.8f, 1f, 0f);
            rw.AddComponent<BoxCollider2D>().size = new Vector2(0.8f, 16f);

            // 4 Test Pillars / Stations
            var spawnPt = new GameObject("SpawnPoint").transform;
            spawnPt.position = new Vector3(-9.5f, -2.0f, 0f);

            var cheatPillar = CreateBlock("CheatPillar_9999", null, new Vector3(-5.8f, -2.1f, 0f), new Vector3(1.1f, 1.6f, 1f), new Color(1.0f, 0.82f, 0.22f), 2).transform;
            var shopStation = CreateBlock("ShopStation_6x2", null, new Vector3(-2.3f, -2.1f, 0f), new Vector3(1.2f, 1.6f, 1f), new Color(0.32f, 0.72f, 1.0f), 2).transform;
            var craftStation = CreateBlock("CraftStation_Book", null, new Vector3(1.2f, -2.1f, 0f), new Vector3(1.2f, 1.6f, 1f), new Color(0.76f, 0.42f, 1.0f), 2).transform;
            var spawnerPillar = CreateBlock("SpawnerPillar", null, new Vector3(4.8f, -2.1f, 0f), new Vector3(1.1f, 1.6f, 1f), new Color(0.95f, 0.30f, 0.30f), 2).transform;

            var enemySpawnPt = new GameObject("EnemySpawnPoint").transform;
            enemySpawnPt.position = new Vector3(9.0f, -2.0f, 0f);

            // Shared Player prefab
            var playerPrefab = Resources.Load<GameObject>("Prefabs/Player");
            if (playerPrefab != null)
            {
                var p = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
                p.name = "Player";
                p.transform.position = spawnPt.position;
            }

            // Collect all enemy & boss prefabs automatically from Assets/Prefabs/Creatures/
            var enemyPrefabs = new List<GameObject>();
            const string creaturesDir = "Assets/Prefabs/Creatures";
            if (Directory.Exists(creaturesDir))
            {
                var files = Directory.GetFiles(creaturesDir, "*.prefab", SearchOption.AllDirectories).OrderBy(f => f);
                foreach (var f in files)
                {
                    var p = AssetDatabase.LoadAssetAtPath<GameObject>(f.Replace("\\", "/"));
                    if (p != null) enemyPrefabs.Add(p);
                }
            }

            var ctrlGo = new GameObject("TestSandboxController");
            var ctrl = ctrlGo.AddComponent<TestSandboxController>();
            var so = new SerializedObject(ctrl);
            so.FindProperty("spawnPoint").objectReferenceValue = spawnPt;
            so.FindProperty("cheatPillar").objectReferenceValue = cheatPillar;
            so.FindProperty("shopStation").objectReferenceValue = shopStation;
            so.FindProperty("craftStation").objectReferenceValue = craftStation;
            so.FindProperty("spawnerPillar").objectReferenceValue = spawnerPillar;
            so.FindProperty("enemySpawnPoint").objectReferenceValue = enemySpawnPt;

            var arrProp = so.FindProperty("enemyPrefabs");
            arrProp.arraySize = enemyPrefabs.Count;
            for (int i = 0; i < enemyPrefabs.Count; i++)
                arrProp.GetArrayElementAtIndex(i).objectReferenceValue = enemyPrefabs[i];

            so.ApplyModifiedPropertiesWithoutUndo();

            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.CreateFolder("Assets", "Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);

            var scenes = EditorBuildSettings.scenes.ToList();
            if (!scenes.Any(s => s.path == ScenePath))
            {
                scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }

            EditorUtility.DisplayDialog(
                "Hoàn tất",
                $"Đã tạo scene test '{ScenePath}' với {enemyPrefabs.Count} prefab quái/boss!\n\n" +
                "• Trụ Vàng: +9999 Vàng & +9999 SP\n" +
                "• Trụ Xanh dương: Shop 6×2\n" +
                "• Trụ Tím: Bàn ghép ngũ mang\n" +
                "• Trụ Đỏ: Bảng Spawn quái/boss",
                "OK");
        }

        static GameObject CreateBlock(string name, Transform parent, Vector3 pos, Vector3 scale, Color color, int sortingOrder)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = sortingOrder;
            sr.color = color;

            var tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            return go;
        }
    }
}
