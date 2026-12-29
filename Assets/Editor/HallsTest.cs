using UnityEditor;
using UnityEditor.SceneManagement;

public static class HallsTest
{
    [MenuItem("Tools/DungeonDACN/Cau hinh ban dung nam tang")]
    public static void ConfigureCampaign()
    {
        const string level = "Assets/Scenes/Level_01_GOTY.unity";
        if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(level))
            throw new System.InvalidOperationException("Thieu Level_01_GOTY");
        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>
            { new EditorBuildSettingsScene(level, true) };
        foreach (var entry in EditorBuildSettings.scenes)
            if (entry.path != level)
                scenes.Add(entry);
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    public static void Run()
    {
        SessionState.SetBool("HallsPending",true);
        Schedule();
    }
    [InitializeOnLoadMethod]
    static void Schedule()
    {
        if(!SessionState.GetBool("HallsPending",false)) return;
        double ready=EditorApplication.timeSinceStartup+8;
        EditorApplication.update+=Wait;
        void Wait()
        {
            if(EditorApplication.timeSinceStartup<ready || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            EditorApplication.update-=Wait;
            SessionState.SetBool("HallsPending",false);
            EditorSceneManager.OpenScene("Assets/Scenes/Level_01_GOTY.unity");
            EditorApplication.EnterPlaymode();
        }
    }
}