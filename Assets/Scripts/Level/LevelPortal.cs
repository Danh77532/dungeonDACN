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
    [SerializeField, Range(1, 5)] int currentMapIndex = 1;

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
        if (returnToRestRoom)
        {
            var hub = HubProgressionManager.Ensure();
            hub.CompleteMapAndReturnToRestRoom(currentMapIndex);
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
