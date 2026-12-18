using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Dong bo bo vuc khi Composite chua co cac o moi.
static class LevelGroundSync
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= Sync;
        SceneManager.sceneLoaded += Sync;
    }

    static void Sync(Scene scene, LoadSceneMode mode)
    {
        if (scene.path != "Assets/Scenes/Level_01_GOTY.unity") return;
        foreach (var root in scene.GetRootGameObjects())
        foreach (var tiles in root.GetComponentsInChildren<TilemapCollider2D>())
        {
            if (tiles.name != "Tilemap_Ground" || !tiles.TryGetComponent(out CompositeCollider2D shape)) continue;
            var map = tiles.GetComponent<Tilemap>();
            if (!map) continue;
            Physics2D.SyncTransforms();
            foreach (int x in new[] {43,44,55,60,71,72})
            {
                var cell = new Vector3Int(x,-1,0);
                if (!map.HasTile(cell)) continue;
                Vector3 center = map.GetCellCenterWorld(cell);
                var hit = Physics2D.Raycast((Vector2)center + Vector2.up,Vector2.down,.6f,1 << tiles.gameObject.layer);
                if (hit.collider == shape || hit.collider == tiles) continue;
                // Chi bu va cham o cac o da ve nhung bi thieu mat san sau khi import.
                var edge = new GameObject("Bo vuc " + x) { layer = tiles.gameObject.layer };
                edge.transform.SetParent(map.transform,false);
                edge.transform.position = center;
                edge.AddComponent<BoxCollider2D>().size = Vector2.one;
            }
        }
    }
}