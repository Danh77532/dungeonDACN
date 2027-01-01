using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Lightweight smooth black fade transition between scenes (RestRoom, Maps, FirstRoom, GameOver).
/// </summary>
public class SceneFader : MonoBehaviour
{
    public static SceneFader Instance { get; private set; }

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

    public static void LoadScene(string sceneName, float duration = 0.35f)
    {
        if (string.IsNullOrEmpty(sceneName)) return;
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogWarning($"[SceneFader] Scene '{sceneName}' chưa có trong Build Settings.");
            return;
        }
        if (Instance == null || Instance._transitioning)
        {
            SceneManager.LoadScene(sceneName);
            return;
        }
        Instance.StartCoroutine(Instance.FadeAndLoad(sceneName, Mathf.Max(0.1f, duration)));
    }

    IEnumerator FadeAndLoad(string sceneName, float duration)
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
        GUI.depth = -1000;
        var old = GUI.color;
        GUI.color = new Color(0.03f, 0.02f, 0.05f, _alpha);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = old;
    }
}
