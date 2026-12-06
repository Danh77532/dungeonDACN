using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Tham chiếu")]
    [SerializeField] Health playerHealth;

    [Header("Các bảng UI")]
    [SerializeField] GameObject pausePanel;
    [SerializeField] GameObject gameOverPanel;
    [SerializeField] GameObject victoryPanel;

    bool _isPaused;
    bool _isEnded;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Time.timeScale = 1f;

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

    void Start()
    {
        if (pausePanel != null) pausePanel.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (victoryPanel != null) victoryPanel.SetActive(false);
    }

    void Update()
    {
        if (_isEnded) return;

        if (IsPauseKeyPressed())
            TogglePause();
    }

    bool IsPauseKeyPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    public void TogglePause()
    {
        if (_isEnded) return;

        _isPaused = !_isPaused;
        Time.timeScale = _isPaused ? 0f : 1f;
        if (pausePanel != null) pausePanel.SetActive(_isPaused);
    }

    public void ResumeGame()
    {
        _isPaused = false;
        Time.timeScale = 1f;
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    public void TriggerGameOver()
    {
        if (_isEnded) return;
        _isEnded = true;
        Time.timeScale = 0f;
        if (pausePanel != null) pausePanel.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(true);
    }

    public void TriggerVictory()
    {
        if (_isEnded) return;
        _isEnded = true;
        Time.timeScale = 0f;
        if (pausePanel != null) pausePanel.SetActive(false);
        if (victoryPanel != null) victoryPanel.SetActive(true);
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;
        Application.Quit();
    }
}
