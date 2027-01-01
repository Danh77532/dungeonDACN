using UnityEngine;
using UnityEngine.SceneManagement;

// Moi he thong chi thay doi trang thai cua minh, khong khoi phuc gia tri cu cua he khac.
internal static class GameplayClock
{
    internal static void Refresh()
    {
        bool online = DungeonDACN.Networking.P2PNetworkManager.Instance?.IsOnline == true;
        bool paused = RestHall.Active || GameFeelManager.Instance?.InHitstop == true ||
            RealmSession.Instance?.IsPausedOrEnded == true ||
            DungeonDACN.UI.PauseMenuUI.StoryPaused ||
            (!online && (GameManager.Instance?.IsPausedOrEnded == true ||
                         DungeonDACN.UI.MainMenuUI.Instance?.IsOpen == true ||
                         DungeonDACN.Inventory.GridInventoryUI.Instance?.IsOpen == true));
        Time.timeScale = paused ? 0f : 1f;
    }
}

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Tham chieu")]
    [SerializeField] Health playerHealth;

    [Header("Cac bang UI")]
    [SerializeField] GameObject pausePanel;
    [SerializeField] GameObject gameOverPanel;
    [SerializeField] GameObject victoryPanel;

    [Header("An toan Demo")]
    [SerializeField] float fallDeathY = -12f;

    bool _isPaused;
    bool _isEnded;

    public bool IsPausedOrEnded => _isPaused || _isEnded;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        ResetRuntimeState();

        if (playerHealth == null)
        {
            var playerObj = GameObject.Find("Player");
            if (playerObj != null) playerHealth = playerObj.GetComponent<Health>();
        }
    }

    void OnEnable()
    {
        if (playerHealth != null)
            playerHealth.Died += TriggerGameOver;
    }

    void OnDisable()
    {
        if (playerHealth != null)
            playerHealth.Died -= TriggerGameOver;
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            Time.timeScale = 1f;
            Instance = null;
        }
    }

    void Start()
    {
        if (pausePanel != null) pausePanel.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (victoryPanel != null) victoryPanel.SetActive(false);

        if (playerHealth != null &&
            CheckpointShrine.TryGetRespawnPoint(SceneManager.GetActiveScene().buildIndex, out Vector3 respawnPos))
        {
            playerHealth.transform.position = respawnPos;
            if (playerHealth.TryGetComponent(out Rigidbody2D rb))
                rb.linearVelocity = Vector2.zero;
        }
    }

    void Update()
    {
        if(RestHall.Active) return;
        if (DungeonDACN.UI.MainMenuUI.Instance != null && DungeonDACN.UI.MainMenuUI.Instance.IsOpen)
            return;
        if (DungeonDACN.Inventory.GridInventoryUI.BlocksInput)
            return;

        if (_isEnded) return;

        // Bao hiem neu Player roi khoi gioi han ban do: tru 15% HP va dua ve mep vuc an toan
        if (playerHealth != null && playerHealth.Current > 0 &&
            playerHealth.transform.position.y < fallDeathY)
        {
            KillZone.HandlePlayerFall(playerHealth.gameObject, playerHealth, gameObject);
            return;
        }
    }

    static void ResetRuntimeState()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;

        int playerLayer = LayerMask.NameToLayer("Player");
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        if (playerLayer >= 0 && enemyLayer >= 0)
            Physics2D.IgnoreLayerCollision(playerLayer, enemyLayer, false);
    }

    public void TogglePause()
    {
        if (_isEnded) return;

        _isPaused = !_isPaused;
        GameplayClock.Refresh();
        if (pausePanel != null) pausePanel.SetActive(false);
        if (DungeonDACN.UI.PauseMenuUI.Instance != null)
            DungeonDACN.UI.PauseMenuUI.Instance.SetVisible(_isPaused);
    }

    public void ResumeGame()
    {
        _isPaused = false;
        GameplayClock.Refresh();
        if (pausePanel != null) pausePanel.SetActive(false);
        if (DungeonDACN.UI.PauseMenuUI.Instance != null)
            DungeonDACN.UI.PauseMenuUI.Instance.SetVisible(false);
    }

    public void TriggerGameOver()
    {
        if (_isEnded) return;

        var net = DungeonDACN.Networking.P2PNetworkManager.Instance;
        if (net != null && net.IsOnline)
        {
            if (!net.AreAllPlayersDead()) return;
            net.BroadcastGameStateEvent(DungeonDACN.Networking.GameStateEventType.GameOver);
        }

        TriggerGameOverFromNetwork();
    }

    public void TriggerGameOverFromNetwork()
    {
        if (_isEnded) return;
        _isEnded = true;
        _isPaused = false;
        GameplayClock.Refresh();
        if (pausePanel != null) pausePanel.SetActive(false);
        if (DungeonDACN.UI.PauseMenuUI.Instance != null)
            DungeonDACN.UI.PauseMenuUI.Instance.SetVisible(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (DungeonDACN.UI.GameOverUI.Instance != null)
            DungeonDACN.UI.GameOverUI.Instance.Show();
        else if (gameOverPanel != null)
            gameOverPanel.SetActive(true);
    }

    public void TriggerVictory()
    {
        if (_isEnded) return;
        var net = DungeonDACN.Networking.P2PNetworkManager.Instance;
        if (net != null && net.IsOnline)
            net.BroadcastGameStateEvent(DungeonDACN.Networking.GameStateEventType.Victory);

        TriggerVictoryFromNetwork();
    }

    public void TriggerVictoryFromNetwork() => FinishVictory(true);

    internal void FinishTower() => FinishVictory(false);

    void FinishVictory(bool showVictoryPanel)
    {
        if (_isEnded) return;
        if (DungeonRun.Current && DungeonRun.Floor == DungeonRun.Titles.Length - 1 &&
            DungeonRun.Current.exit && DungeonRun.Current.exit.gameObject.activeSelf)
            TowerAscentManager.UnlockTowerMode();
        _isEnded = true;
        _isPaused = false;
        GameplayClock.Refresh();
        if (pausePanel != null) pausePanel.SetActive(false);
        if (DungeonDACN.UI.PauseMenuUI.Instance != null)
            DungeonDACN.UI.PauseMenuUI.Instance.SetVisible(false);
        if (victoryPanel != null) victoryPanel.SetActive(showVictoryPanel);
    }

    public void RestartGame()
    {
        var net = DungeonDACN.Networking.P2PNetworkManager.Instance;
        if (net != null && net.IsOnline)
        {
            if (net.IsClient && DungeonRun.Current) return;
            net.BroadcastGameStateEvent(DungeonDACN.Networking.GameStateEventType.RestartLevel);
        }

        RestartLevelFromNetwork();
    }

    public void RestartLevelFromNetwork()
    {
        if (DungeonDACN.UI.PauseMenuUI.Instance != null)
            DungeonDACN.UI.PauseMenuUI.Instance.SetVisible(false);
        DungeonDACN.Inventory.GridInventoryUI.Instance?.SetOpen(false);
        ResetRuntimeState();
        var scene = SceneManager.GetActiveScene();
#if UNITY_EDITOR
        // Cho phep thu lai canh chua co trong danh sach ban dung.
        if (scene.buildIndex < 0 && !string.IsNullOrEmpty(scene.path))
        {
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                scene.path, new LoadSceneParameters(LoadSceneMode.Single));
            return;
        }
#endif
        SceneFader.LoadScene(scene.buildIndex);
    }

    public void Retry() => RestartGame();

    public void PlayAgain() => RestartGame();

    public void LoadScene(int buildIndex)
    {
        ResetRuntimeState();
        SceneFader.LoadScene(buildIndex);
    }

    public void LoadScene(string sceneName)
    {
        ResetRuntimeState();
        SceneFader.LoadScene(sceneName);
    }

    public void QuitGame()
    {
        ResetRuntimeState();
        Application.Quit();
    }
}
