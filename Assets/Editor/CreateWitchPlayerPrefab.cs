#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace DungeonDACN.EditorTools
{
    public static class CreateWitchPlayerPrefab
    {
        const string FolderPath = "Assets/Resources/Prefabs";
        const string PrefabPath = FolderPath + "/Player.prefab";

        [MenuItem("Tools/Dungeon/Create Player Prefab")]
        public static void CreateOrUpdate()
        {
            EnsureFolder(FolderPath);

            // Prefer cloning the live Player in the currently open scene so all tuned inspector values are kept.
            var existing = GameObject.Find("Player");
            GameObject temp;

            if (existing != null)
            {
                temp = Object.Instantiate(existing);
                temp.name = "Player";
                if (PrefabUtility.IsPartOfAnyPrefab(temp))
                    PrefabUtility.UnpackPrefabInstance(temp, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            }
            else
            {
                temp = BuildFreshWitchPlayer();
            }

            // Ensure essential identity & components exist on the prefab
            temp.tag = "Player";
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer >= 0) temp.layer = playerLayer;

            EnsureComponent<SpriteRenderer>(temp).sortingOrder = Mathf.Max(10, EnsureComponent<SpriteRenderer>(temp).sortingOrder);
            EnsureComponent<Rigidbody2D>(temp);
            EnsureComponent<Health>(temp);
            EnsureComponent<PlayerInventory>(temp);
            EnsureComponent<PlayerPotions>(temp);
            EnsureComponent<PlayerInputReader>(temp);
            EnsureComponent<PlayerMovement>(temp);
            EnsureComponent<PlayerDash>(temp);
            EnsureComponent<MeleeAttack>(temp);
            EnsureComponent<PlayerSpriteAnimator>(temp);

            // Assign idle witch preview sprite if missing
            var sr = temp.GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite == null)
            {
                var sheet = Resources.Load<Texture2D>("Player/witch_run");
                if (sheet != null)
                {
                    sheet.filterMode = FilterMode.Point;
                    sr.sprite = Sprite.Create(sheet, new Rect(96, sheet.height - 48, 48, 48), new Vector2(0.5f, 0.5f), 22f);
                }
            }

            var saved = PrefabUtility.SaveAsPrefabAsset(temp, PrefabPath, out bool success);
            Object.DestroyImmediate(temp);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (success && saved != null)
            {
                EditorGUIUtility.PingObject(saved);
                Selection.activeObject = saved;
                Debug.Log($"[CreateWitchPlayerPrefab] Đã tạo thành công: {PrefabPath}");
                EditorUtility.DisplayDialog("Thành công", $"Đã tạo xong prefab nhân vật phù thủy tại:\n{PrefabPath}\n\nToàn bộ các màn (RestRoom, TestSandbox, ...) sẽ tự dùng prefab này.", "OK");
            }
            else
            {
                Debug.LogError($"[CreateWitchPlayerPrefab] Không thể lưu prefab tại: {PrefabPath}");
            }
        }

        static GameObject BuildFreshWitchPlayer()
        {
            var go = new GameObject("Player");
            go.tag = "Player";
            int pLayer = LayerMask.NameToLayer("Player");
            if (pLayer >= 0) go.layer = pLayer;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 10;

            var col = go.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(0.75f, 1.55f);
            col.offset = Vector2.zero;

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3.5f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var inv = go.AddComponent<PlayerInventory>();
            inv.AddCoins(100);

            return go;
        }

        static T EnsureComponent<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
#endif
