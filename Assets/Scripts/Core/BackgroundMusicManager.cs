using UnityEngine;

/// <summary>
/// Persistent looping background music player that runs across Main Menu and all gameplay scenes.
/// Automatically loads Assets/Resources/Audio/BackgroundMusic.mp3 and respects Master Volume.
/// </summary>
public class BackgroundMusicManager : MonoBehaviour
{
    public static BackgroundMusicManager Instance { get; private set; }

    [Header("Nhac nen")]
    [SerializeField] AudioClip musicClip;
    [SerializeField, Range(0f, 1f)] float baseVolume = 0.6f;

    AudioSource _source;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoBootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("BackgroundMusicManager");
        go.AddComponent<BackgroundMusicManager>();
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

        _source = gameObject.AddComponent<AudioSource>();
        _source.loop = true;
        _source.playOnAwake = false;
        _source.spatialBlend = 0f; // 2D music
        _source.ignoreListenerPause = true; // Keep playing smoothly in Main Menu / Pause
        _source.volume = baseVolume;

        if (musicClip == null)
            musicClip = Resources.Load<AudioClip>("Audio/BackgroundMusic");

        if (musicClip != null)
        {
            _source.clip = musicClip;
            _source.Play();
        }
        else
        {
            Debug.LogWarning("[BackgroundMusicManager] Could not load Resources/Audio/BackgroundMusic.");
        }
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void SetVolume(float volume)
    {
        baseVolume = Mathf.Clamp01(volume);
        if (_source != null)
            _source.volume = baseVolume;
    }
}
