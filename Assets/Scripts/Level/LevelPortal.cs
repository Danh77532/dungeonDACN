using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Collider2D))]
public class LevelPortal : MonoBehaviour
{
    [Header("Chuyen man choi")]
    [SerializeField] string nextSceneName;
    [SerializeField] bool requireInteractKey = true;
    [SerializeField] GameObject promptUI;
    [SerializeField] LayerMask playerLayer;

    [Header("Cong ket thuc sau khi ha Boss")]
    [SerializeField] bool finishLevel;
    [SerializeField] Health guardian;

    [Header("Ve phong nghi sau khi hoan thanh ban do")]
    [SerializeField] bool returnToRestRoom = false;

    bool _playerInside;
    bool _loading;

    void Reset()
    {
        var col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;

        int pLayer = LayerMask.NameToLayer("Player");
        if (pLayer >= 0) playerLayer = 1 << pLayer;
    }

    void Awake()
    {
        if (promptUI != null)
            promptUI.SetActive(false);

        if (playerLayer.value == 0)
        {
            int pLayer = LayerMask.NameToLayer("Player");
            if (pLayer >= 0) playerLayer = 1 << pLayer;
        }

        ApplyAnimatedPortalSheet();
    }

    void ApplyAnimatedPortalSheet()
    {
        if (GetComponentInParent<HubMapPortal>() != null) return;
        if (GetComponentInChildren<DungeonDACN.Level.RestRoomSpriteAnimator>(true) != null) return;
        bool usePurple = returnToRestRoom || RoguelikeRoute.Number(gameObject.scene.name) > 0;
        string sheetPath = usePurple ? "RestRoom/congtim_sheet" : "RestRoom/golden_cutout_sheet";

        // Match RestRoom proportion: grand gate ~2.45x Player height
        float playerHeight = 1.75f;
        var player = GameObject.Find("Player");
        if (player != null && player.TryGetComponent(out CapsuleCollider2D pCol) && pCol.size.y > 0.2f)
            playerHeight = pCol.size.y * Mathf.Abs(player.transform.lossyScale.y);
        float desiredWorldHeight = Mathf.Clamp(playerHeight * 2.45f, 3.6f, 4.8f);

        float parentScaleY = Mathf.Max(0.1f, Mathf.Abs(transform.lossyScale.y));
        float localHeight = desiredWorldHeight / parentScaleY;

        var visualGo = new GameObject("AnimatedPortalSheet");
        visualGo.transform.SetParent(transform, false);
        visualGo.transform.localPosition = new Vector3(0f, -0.95f / parentScaleY, 0f);
        var sr = visualGo.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 2;

        // Hide any old static placeholder sprite on the root if present
        if (TryGetComponent(out SpriteRenderer rootSr))
            rootSr.enabled = false;

        var anim = visualGo.AddComponent<DungeonDACN.Level.RestRoomSpriteAnimator>();
        anim.Configure(sheetPath, 7, 4, 28, 14f, localHeight, new Vector2(0.5f, 0.0f));
    }

    void Start()
    {
        if (guardian != null && guardian.Current > 0 && gameObject.activeSelf)
        {
            guardian.Died += Unlock;
            gameObject.SetActive(false);
        }
    }

    void Unlock()
    {
        if (guardian != null) guardian.Died -= Unlock;
        guardian = null;
        gameObject.SetActive(true);
    }

    void OnDestroy()
    {
        if (guardian != null) guardian.Died -= Unlock;
    }

    void Update()
    {
        if (_loading || !_playerInside || !requireInteractKey) return;

        if (PlayerInputReader.TryInteract())
            EnterPortal();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (_loading || !IsPlayer(other)) return;
        _playerInside = true;

        if (!requireInteractKey)
        {
            EnterPortal();
            return;
        }

        if (promptUI != null)
            promptUI.SetActive(true);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!IsPlayer(other)) return;
        _playerInside = false;
        if (promptUI != null)
            promptUI.SetActive(false);
    }

    public void EnterPortal()
    {
        if (_loading || !isActiveAndEnabled || guardian != null) return;
        if (returnToRestRoom || RoguelikeRoute.Number(gameObject.scene.name) > 0)
        {
            var hub = HubProgressionManager.Ensure();
            hub.CompleteMapAndReturnToRestRoom();
            _loading = hub.Loading;
            if (_loading && promptUI) promptUI.SetActive(false);
            return;
        }
        if (finishLevel)
        {
            if (GameManager.Instance == null) return;
            _loading = true;
            if (promptUI != null) promptUI.SetActive(false);
            GameManager.Instance.TriggerVictory();
            return;
        }
        if (string.IsNullOrEmpty(nextSceneName)) return;
        _loading = true;

        if (GameManager.Instance != null)
            GameManager.Instance.LoadScene(nextSceneName);
        else
            SceneManager.LoadScene(nextSceneName);
    }

    bool IsPlayer(Collider2D other)
    {
        if (other == null || other.GetComponentInParent<DungeonDACN.Networking.RemotePlayerAvatar>()) return false;
        return playerLayer.value == 0 || (playerLayer.value & (1 << other.gameObject.layer)) != 0;
    }

}
