using System.Linq;
using DungeonDACN.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace DungeonDACN.EditorTools
{
    /// <summary>
    /// Creates a dedicated MainMenu scene at Assets/Scenes/MainMenu.unity
    /// with a visible Canvas preview right in Scene View (auto-replaced by live MainMenuUI on Play).
    /// Open via: Tools > Dungeon > Build MainMenu Scene
    /// </summary>
    public static class MainMenuSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/MainMenu.unity";

        [MenuItem("Tools/Dungeon/Build MainMenu Scene")]
        public static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera so Scene & Game views render properly even before Play
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.05f, 0.10f, 1f);
            cam.orthographic = true;
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            camGo.AddComponent<AudioListener>();

            // EventSystem
            var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif

            // Runtime MainMenuUI controller
            var menuGo = new GameObject("MainMenuUI");
            menuGo.AddComponent<MainMenuManager>();
            menuGo.AddComponent<MainMenuUI>();

            // Visible Editor Preview Canvas so the user can see & frame the Main Menu right in Scene View
            var previewRoot = new GameObject("MainMenu_EditorPreview", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = previewRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = previewRoot.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            var bgGo = new GameObject("Background", typeof(RectTransform), typeof(RawImage));
            bgGo.transform.SetParent(previewRoot.transform, false);
            var bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            var bgImg = bgGo.GetComponent<RawImage>();
            var bgTex = Resources.Load<Texture2D>("UI/MainMenuBg") ?? Resources.Load<Texture2D>("RestRoom/RestRoom_CleanBG");
            if (bgTex != null)
            {
                bgImg.texture = bgTex;
                bgImg.color = Color.white;
            }
            else
            {
                bgImg.color = new Color(0.06f, 0.05f, 0.10f, 1f);
            }

            CreatePreviewText(previewRoot.transform, "Title", "SHADOW DUNGEON", 64, new Vector2(0f, 88f), new Vector2(900f, 90f), Color.white, FontStyles.Bold);
            CreatePreviewText(previewRoot.transform, "Subtitle", "ECHOES OF THE ABYSS", 19, new Vector2(0f, 36f), new Vector2(600f, 40f), new Color(0.95f, 0.96f, 0.98f, 0.92f), FontStyles.Normal);

            string[] labels = { "Play", "Load", "Co-op", "Option", "Exit" };
            for (int i = 0; i < labels.Length; i++)
            {
                CreatePreviewText(previewRoot.transform, $"Btn_{labels[i]}", labels[i], 24,
                    new Vector2(0f, -45f - i * 42f), new Vector2(280f, 36f),
                    new Color(0.94f, 0.94f, 0.97f, 0.92f), FontStyles.Bold);
            }

            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.CreateFolder("Assets", "Scenes");

            EditorSceneManager.SaveScene(scene, ScenePath);

            // Put MainMenu at index 0 while preserving all other scenes
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            EditorUtility.DisplayDialog(
                "Hoàn tất",
                $"Đã cập nhật '{ScenePath}' hiển thị trực tiếp trên Scene View và đặt ở vị trí đầu tiên trong Build Settings!",
                "OK");
        }

        static void CreatePreviewText(Transform parent, string name, string text, int size, Vector2 pos, Vector2 delta, Color color, FontStyles style)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = delta;
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
        }
    }
}
