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
        const string ScenePath = "Assets/Scenes/RestRoom_Demo.unity";

        [MenuItem("Tools/Dungeon/Build RestRoom Demo Scene")]
        public static void BuildDemoScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.2f;
            cam.backgroundColor = new Color(0.08f, 0.07f, 0.12f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            camGo.AddComponent<AudioListener>();

            // 1. ART GROUP (easily deleted & replaced with the final illustrated Rest Room)
            var artRoot = new GameObject("--- ART (REPLACE WITH FINAL SCENE) ---");
            CreateBlock("BG_Placeholder", artRoot.transform, new Vector3(0f, 0.6f, 1f), new Vector3(22f, 12f, 1f), new Color(0.14f, 0.11f, 0.18f), -10);
            CreateBlock("Floor_Visual", artRoot.transform, new Vector3(0f, -4.0f, 0f), new Vector3(22f, 1.4f, 1f), new Color(0.24f, 0.20f, 0.26f), 0);

            CreateBlock("ShopStation_Visual", artRoot.transform, new Vector3(-3.2f, -2.45f, 0f), new Vector3(1.2f, 1.7f, 1f), new Color(0.92f, 0.68f, 0.24f), 2);
            CreateBlock("HealStation_Visual", artRoot.transform, new Vector3(0.0f, -2.55f, 0f), new Vector3(1.1f, 1.5f, 1f), new Color(0.22f, 0.78f, 0.56f), 2);
            CreateBlock("StashStation_Visual", artRoot.transform, new Vector3(3.2f, -2.75f, 0f), new Vector3(1.3f, 1.1f, 1f), new Color(0.58f, 0.36f, 0.82f), 2);
            CreateBlock("ExitPortal_Visual", artRoot.transform, new Vector3(6.8f, -2.2f, 0f), new Vector3(1.4f, 2.2f, 1f), new Color(0.45f, 0.72f, 1.0f), 2);

            // 2. LOGIC GROUP (keep intact when swapping artwork)
            var logicRoot = new GameObject("--- LOGIC (KEEP WHEN SWAPPING ART) ---");

            var groundGo = new GameObject("GroundCollider");
            groundGo.transform.SetParent(logicRoot.transform, false);
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer >= 0) groundGo.layer = groundLayer;
            groundGo.transform.position = new Vector3(0f, -4.0f, 0f);
            var groundCol = groundGo.AddComponent<BoxCollider2D>();
            groundCol.size = new Vector2(22f, 1.4f);

            var spawnAnchor = CreateAnchor("SpawnPoint", logicRoot.transform, new Vector3(-6.8f, -2.5f, 0f));
            var shopAnchor = CreateAnchor("ShopStation", logicRoot.transform, new Vector3(-3.2f, -2.6f, 0f));
            var healAnchor = CreateAnchor("HealStation", logicRoot.transform, new Vector3(0.0f, -2.6f, 0f));
            var stashAnchor = CreateAnchor("StashStation", logicRoot.transform, new Vector3(3.2f, -2.6f, 0f));
            var exitAnchor = CreateAnchor("ExitPortal", logicRoot.transform, new Vector3(6.8f, -2.6f, 0f));

            var controller = logicRoot.AddComponent<RestRoomController>();
            var so = new SerializedObject(controller);
            so.FindProperty("spawnPoint").objectReferenceValue = spawnAnchor;
            so.FindProperty("healStationPoint").objectReferenceValue = healAnchor;
            so.FindProperty("shopStationPoint").objectReferenceValue = shopAnchor;
            so.FindProperty("stashStationPoint").objectReferenceValue = stashAnchor;
            so.FindProperty("exitPortalPoint").objectReferenceValue = exitAnchor;
            so.ApplyModifiedPropertiesWithoutUndo();

            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.CreateFolder("Assets", "Scenes");

            EditorSceneManager.SaveScene(scene, ScenePath);

            // Ensure RestRoom_Demo is added to Build Settings
            var scenes = EditorBuildSettings.scenes.ToList();
            if (!scenes.Any(s => s.path == ScenePath))
            {
                scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }

            EditorUtility.DisplayDialog(
                "Hoàn tất",
                $"Đã tạo scene demo '{ScenePath}'!\n\n" +
                "Sau này khi có map Rest Room chính, chỉ cần thay thế nhóm:\n" +
                "'--- ART (REPLACE WITH FINAL SCENE) ---'\n" +
                "và kéo lại vị trí các điểm mốc trong nhóm LOGIC.",
                "OK");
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
