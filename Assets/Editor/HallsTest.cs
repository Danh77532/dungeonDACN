using UnityEditor;
using UnityEditor.SceneManagement;

public static class HallsTest
{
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