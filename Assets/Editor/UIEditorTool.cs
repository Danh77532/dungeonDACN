using System.IO;
using DungeonDACN.Inventory;
using DungeonDACN.UI;
using UnityEditor;
using UnityEngine;

public static class UIEditorTool
{
    const string PrefabFolder = "Assets/Prefabs/UI";

    [MenuItem("Tools/Dungeon/UI/Add Editable HUDs To Scene")]
    public static void AddEditableHudsToScene()
    {
        EnsureInScene<PixelHealthBarUI>("PixelHealthBarUI");
        EnsureInScene<MainMenuUI>("MainMenuUI");
        EnsureInScene<PauseMenuUI>("PauseMenuUI");
        EnsureInScene<GridInventoryUI>("GridInventoryUI");
        EnsureInScene<BackgroundMusicManager>("BackgroundMusicManager");

        Debug.Log("[UIEditorTool] Da them cac HUD/UI vao Hierarchy de ban chinh sua truc tiep tren Inspector.");
    }

    [MenuItem("Tools/Dungeon/UI/Create UI Prefabs (Assets/Prefabs/UI)")]
    public static void CreateUiPrefabs()
    {
        if (!Directory.Exists(PrefabFolder))
            Directory.CreateDirectory(PrefabFolder);

        SaveComponentPrefab<PixelHealthBarUI>("PixelHealthBarUI");
        SaveComponentPrefab<MainMenuUI>("MainMenuUI");
        SaveComponentPrefab<PauseMenuUI>("PauseMenuUI");
        SaveComponentPrefab<GridInventoryUI>("GridInventoryUI");
        SaveComponentPrefab<BackgroundMusicManager>("BackgroundMusicManager");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("UI Prefabs", $"Da tao cac Prefab UI trong:\n{PrefabFolder}", "OK");
    }

    static T EnsureInScene<T>(string name) where T : Component
    {
        var existing = Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
        if (existing != null)
            return existing;

        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
        return go.AddComponent<T>();
    }

    static void SaveComponentPrefab<T>(string name) where T : Component
    {
        string path = $"{PrefabFolder}/{name}.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
            return;

        var temp = new GameObject(name);
        temp.AddComponent<T>();
        PrefabUtility.SaveAsPrefabAsset(temp, path);
        Object.DestroyImmediate(temp);
    }
}
