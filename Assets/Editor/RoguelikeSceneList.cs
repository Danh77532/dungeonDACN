using System;
using System.Linq;
using UnityEditor;

// Register maps created, renamed or copied into Assets/Scenes. Keep existing indices
// and respect scenes the designer has explicitly disabled in Build Profiles.
internal sealed class RoguelikeSceneList : AssetPostprocessor
{
    static bool IsMap(string path) =>
        path.StartsWith("Assets/Scenes/", StringComparison.OrdinalIgnoreCase) &&
        path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase) &&
        RoguelikeRoute.Number(System.IO.Path.GetFileNameWithoutExtension(path)) > 0;

    static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved,
        string[] oldPaths, bool didDomainReload)
    {
        if (!didDomainReload && !imported.Any(IsMap) && !moved.Any(IsMap)) return;
        EditorApplication.delayCall -= Register;
        EditorApplication.delayCall += Register;
    }

    static void Register()
    {
        var list = EditorBuildSettings.scenes.ToList();
        int count = list.Count;
        foreach (string path in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" })
            .Select(AssetDatabase.GUIDToAssetPath).Where(IsMap).OrderBy(p => p))
        {
            if (list.Any(s => s.path == path)) continue;
            list.Add(new EditorBuildSettingsScene(path, true));
        }
        if (list.Count != count) EditorBuildSettings.scenes = list.ToArray();
    }
}
