using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Lightweight smooth black fade transition between scenes (RestRoom, Maps, FirstRoom, GameOver).
/// </summary>
public class SceneFader : MonoBehaviour
{
    public static SceneFader Instance { get; private set; }
    public static bool IsTransitioning => Instance != null && Instance._transitioning;

    float _alpha;
    bool _transitioning;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void AutoBootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("SceneFader");
        go.AddComponent<SceneFader>();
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

    public static void LoadScene(string sceneName, float duration = 0.35f, System.Action onMidFade = null)
    {
        if (string.IsNullOrEmpty(sceneName)) return;
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogWarning($"[SceneFader] Scene '{sceneName}' chưa có trong Build Settings.");
            return;
        }
        if (Instance == null || Instance._transitioning)
        {
            onMidFade?.Invoke();
            SceneManager.LoadScene(sceneName);
            return;
        }
        Instance.StartCoroutine(Instance.FadeAndLoad(sceneName, Mathf.Max(0.1f, duration), onMidFade));
    }

    public static void LoadScene(int buildIndex, float duration = 0.35f)
    {
        if (buildIndex < 0 || buildIndex >= SceneManager.sceneCountInBuildSettings)
        {
            Debug.LogWarning($"[SceneFader] Build index {buildIndex} không hợp lệ.");
            return;
        }
        if (Instance == null || Instance._transitioning)
        {
            SceneManager.LoadScene(buildIndex);
            return;
        }
        Instance.StartCoroutine(Instance.FadeAndLoadIndex(buildIndex, Mathf.Max(0.1f, duration)));
    }

    IEnumerator FadeAndLoadIndex(int buildIndex, float duration)
    {
        _transitioning = true;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            _alpha = Mathf.Clamp01(t / duration);
            yield return null;
        }
        _alpha = 1f;
        Time.timeScale = 1f;
        AudioListener.pause = false;

        var op = SceneManager.LoadSceneAsync(buildIndex);
        if (op != null)
            while (!op.isDone) yield return null;

        t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            _alpha = 1f - Mathf.Clamp01(t / duration);
            yield return null;
        }
        _alpha = 0f;
        _transitioning = false;
    }

    IEnumerator FadeAndLoad(string sceneName, float duration, System.Action onMidFade = null)
    {
        _transitioning = true;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            _alpha = Mathf.Clamp01(t / duration);
            yield return null;
        }
        _alpha = 1f;
        Time.timeScale = 1f;
        AudioListener.pause = false;

        var op = SceneManager.LoadSceneAsync(sceneName);
        if (op != null)
            while (!op.isDone) yield return null;

        onMidFade?.Invoke();

        t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            _alpha = 1f - Mathf.Clamp01(t / duration);
            yield return null;
        }
        _alpha = 0f;
        _transitioning = false;
    }

    void OnGUI()
    {
        if (_alpha <= 0.001f) return;
        GUI.depth = -10000;
        var oldMatrix = GUI.matrix;
        var oldColor = GUI.color;
        GUI.matrix = Matrix4x4.identity;
        GUI.color = new Color(0.03f, 0.02f, 0.05f, _alpha);
        GUI.DrawTexture(new Rect(-8f, -8f, Screen.width + 16f, Screen.height + 16f), Texture2D.whiteTexture);
        GUI.color = oldColor;
        GUI.matrix = oldMatrix;
    }
}
