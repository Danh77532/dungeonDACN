using System.Linq;
using DungeonDACN.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DungeonDACN.EditorTools
{
    /// <summary>
    /// Creates a dedicated MainMenu scene at Assets/Scenes/MainMenu.unity
    /// so developers can press Play directly in any gameplay/test scene
    /// without the Main Menu hijacking the screen.
    /// Open via: Tools > Dungeon > Build MainMenu Scene
    /// </summary>
    public static class MainMenuSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/MainMenu.unity";

        [MenuItem("Tools/Dungeon/Build MainMenu Scene")]
        public static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var menuGo = new GameObject("MainMenuUI");
            menuGo.AddComponent<MainMenuManager>();
            menuGo.AddComponent<MainMenuUI>();

            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.CreateFolder("Assets", "Scenes");

            EditorSceneManager.SaveScene(scene, ScenePath);

            // Put MainMenu at index 0 while preserving all other scenes
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            EditorUtility.DisplayDialog(
                "Hoàn tất",
                $"Đã tạo scene '{ScenePath}' và đặt ở vị trí đầu tiên trong Build Settings!\n\n" +
                "Giờ bạn có thể mở bất kỳ scene nào (FirstRoom, RestRoom_Demo, Map_01...) và bấm Play test trực tiếp.",
                "OK");
        }
    }
}
