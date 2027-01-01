using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Developer/testing tool to warp the Player straight into the Boss Room.
/// Press F8 during gameplay (or call WarpToBossRoom from Editor/UI).
/// </summary>
public class BossRoomWarpTool : MonoBehaviour
{
    public static BossRoomWarpTool Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoBootstrap()
    {
        if (!Debug.isDebugBuild && !Application.isEditor) return;
        if (Instance != null) return;
        var go = new GameObject("BossRoomWarpTool");
        go.AddComponent<BossRoomWarpTool>();
    }
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void Update()
    {
        if (!Debug.isDebugBuild && !Application.isEditor) return;
        bool pressed;
#if ENABLE_INPUT_SYSTEM
        pressed = Keyboard.current != null && Keyboard.current.f8Key.wasPressedThisFrame;
#else
        pressed = Input.GetKeyDown(KeyCode.F8);
#endif
        if (pressed)
            WarpToBossRoom();
    }

    public static bool WarpToBossRoom()
    {
        var player = GameObject.Find("Player");
        if (player == null)
        {
            Debug.LogWarning("[BossRoomWarpTool] Player not found in current scene.");
            return false;
        }

        var trigger = FindAnyObjectByType<BossRoomTrigger>(FindObjectsInactive.Include);
        var boss = FindAnyObjectByType<BossAI>(FindObjectsInactive.Include);

        Vector3 targetPos;
        if (trigger != null)
        {
            targetPos = trigger.transform.position + new Vector3(1.2f, 0.5f, 0f);
        }
        else if (boss != null)
        {
            targetPos = boss.transform.position + new Vector3(-4.5f, 0.5f, 0f);
        }
        else
        {
            Debug.LogWarning("[BossRoomWarpTool] No BossRoomTrigger or BossAI found in current scene.");
            return false;
        }

        // If Main Menu is still open, close it and enter gameplay
        if (DungeonDACN.UI.MainMenuUI.Instance != null && DungeonDACN.UI.MainMenuUI.Instance.IsOpen)
            DungeonDACN.UI.MainMenuUI.Instance.HideMenuAndStartGame();

        if (GameManager.Instance != null && GameManager.Instance.IsPausedOrEnded)
            GameManager.Instance.ResumeGame();

        player.transform.position = targetPos;
        if (player.TryGetComponent(out Rigidbody2D rb))
            rb.linearVelocity = Vector2.zero;

        if (player.TryGetComponent(out Health hp) && hp.Current < hp.Max)
            hp.Heal(hp.Max);

        if (trigger != null)
            trigger.LockRoom();

        Debug.Log($"[BossRoomWarpTool] Warped Player to Boss Room at {targetPos}");
        return true;
    }
}
