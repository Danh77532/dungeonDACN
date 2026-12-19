using UnityEditor;
using UnityEngine;

public static class BossWarpEditorTool
{
    [MenuItem("Tools/Dungeon/Jump To Boss Room (Play Mode) %#b")]
    public static void JumpToBossRoom()
    {
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "Boss Room Tool",
                "Hay nhan Play trong Unity Editor truoc, sau do chon menu nay (hoac nhan phim F8) de nhay thang vao phong Boss.",
                "OK");
            return;
        }

        if (!BossRoomWarpTool.WarpToBossRoom())
        {
            EditorUtility.DisplayDialog(
                "Boss Room Tool",
                "Khong tim thay BossRoomTrigger hoac BossAI trong scene hien tai.",
                "OK");
        }
    }

    [MenuItem("Tools/Dungeon/Focus Boss Room in Scene")]
    public static void FocusBossRoomInScene()
    {
        var trigger = Object.FindFirstObjectByType<BossRoomTrigger>(FindObjectsInactive.Include);
        var boss = Object.FindFirstObjectByType<BossAI>(FindObjectsInactive.Include);

        Transform target = boss != null ? boss.transform : (trigger != null ? trigger.transform : null);
        if (target == null)
        {
            EditorUtility.DisplayDialog("Boss Room Tool", "Khong tim thay Boss trong scene hien tai.", "OK");
            return;
        }

        Selection.activeTransform = target;
        if (SceneView.lastActiveSceneView != null)
        {
            SceneView.lastActiveSceneView.FrameSelected();
        }
    }
}
