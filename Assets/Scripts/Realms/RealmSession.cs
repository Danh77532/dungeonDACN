using UnityEngine;
using UnityEngine.SceneManagement;

public class RealmSession : MonoBehaviour
{
    public static RealmSession Instance { get; private set; }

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
        // Realm maps own their session state and use the common pause overlay.
        // The existing branch C manager resumes control outside the map campaign.
        if (GameManager.Instance != null)
        {
            GameManager.Instance.ResumeGame();
            GameManager.Instance.enabled = false;
        }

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
            if (GameManager.Instance != null) GameManager.Instance.enabled = true;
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
        if (_isEnded || DungeonDACN.Inventory.GridInventoryUI.BlocksInput) return;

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
        DungeonDACN.UI.PauseMenuUI.Instance?.SetVisible(_isPaused);
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    public void ResumeGame()
    {
        _isPaused = false;
        GameplayClock.Refresh();
        DungeonDACN.UI.PauseMenuUI.Instance?.SetVisible(false);
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    public void TriggerGameOver()
    {
        if (_isEnded) return;
        _isEnded = true;
        _isPaused = false;
        GameplayClock.Refresh();
        DungeonDACN.UI.PauseMenuUI.Instance?.SetVisible(false);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (DungeonDACN.UI.GameOverUI.Instance != null)
            DungeonDACN.UI.GameOverUI.Instance.Show();
        else if (gameOverPanel != null)
            gameOverPanel.SetActive(true);
    }

    public void TriggerVictory()
    {
        if (_isEnded) return;
        _isEnded = true;
        _isPaused = false;
        GameplayClock.Refresh();
        DungeonDACN.UI.PauseMenuUI.Instance?.SetVisible(false);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (victoryPanel != null) victoryPanel.SetActive(true);
    }

    public void RestartGame()
    {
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
