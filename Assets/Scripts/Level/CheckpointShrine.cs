using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Collider2D))]
public class CheckpointShrine : MonoBehaviour
{
    [Header("Cau hinh Be lua hoi sinh")]
    [SerializeField] bool activateOnTouch = true;
    [SerializeField] Vector3 spawnOffset = new Vector3(0f, 0.6f, 0f);
    [SerializeField] LayerMask playerLayer;

    [Header("Hieu ung Anh sang & Hien thi (tuy chon)")]
    [SerializeField] Light2D shrineLight;
    [SerializeField] SpriteRenderer flameRenderer;
    [SerializeField] ParticleSystem activateVfx;
    [SerializeField] GameObject promptUI;
    [SerializeField] Color inactiveColor = new Color(0.25f, 0.55f, 0.75f, 0.8f);
    [SerializeField] Color activeColor = new Color(0.20f, 0.95f, 1f, 1f);
    [SerializeField] float inactiveIntensity = 0.7f;
    [SerializeField] float activeIntensity = 2.3f;
    [SerializeField] float activeOuterRadius = 4.5f;

    const string PrefHasSave = "HallsV1_HasSave";
    const string PrefSceneName = "HallsV1_SaveSceneName";
    const string PrefSceneIndex = "HallsV1_SaveSceneIndex";
    const string PrefPosX = "HallsV1_SavePosX";
    const string PrefPosY = "HallsV1_SavePosY";
    const string PrefPosZ = "HallsV1_SavePosZ";

    static bool _hasCheckpoint;
    static int _savedSceneIndex = -1;
    static Vector3 _savedPosition;
    static CheckpointShrine _currentActiveShrine;

    bool _isActivated;
    bool _playerInRange;
    Health _cachedPlayerHealth;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStaticCheckpoint()
    {
        _hasCheckpoint = false;
        _savedSceneIndex = -1;
        _savedPosition = Vector3.zero;
        _currentActiveShrine = null;
    }

    public static bool HasSavedGame() => PlayerPrefs.GetInt(PrefHasSave, 0) == 1;

    public static bool TryLoadSavedGame(out string sceneName, out int buildIndex, out Vector3 position)
    {
        if (!HasSavedGame())
        {
            sceneName = string.Empty;
            buildIndex = -1;
            position = Vector3.zero;
            return false;
        }

        sceneName = PlayerPrefs.GetString(PrefSceneName, string.Empty);
        buildIndex = PlayerPrefs.GetInt(PrefSceneIndex, -1);
        position = new Vector3(
            PlayerPrefs.GetFloat(PrefPosX, 0f),
            PlayerPrefs.GetFloat(PrefPosY, 0f),
            PlayerPrefs.GetFloat(PrefPosZ, 0f));

        if (sceneName == SceneManager.GetActiveScene().name)
            buildIndex = SceneManager.GetActiveScene().buildIndex;
        else if (!string.IsNullOrEmpty(sceneName))
        {
            // Thu tu trong Build Profiles co the da thay doi sau khi them phong nghi.
            for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
                if (System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i)) == sceneName)
                {
                    buildIndex = i;
                    break;
                }
        }
        _hasCheckpoint = true;
        _savedSceneIndex = buildIndex;
        _savedPosition = position;
        return true;
    }

    public static bool TryGetRespawnPoint(int sceneBuildIndex, out Vector3 position)
    {
        if (_hasCheckpoint && _savedSceneIndex == sceneBuildIndex)
        {
            position = _savedPosition;
            return true;
        }
        position = Vector3.zero;
        return false;
    }

    internal static void ForgetSpawn()=>ResetStaticCheckpoint();

    internal static void SaveRoom(Vector3 position)
    {
        var scene=SceneManager.GetActiveScene();
        _hasCheckpoint=true;
        _savedSceneIndex=scene.buildIndex;
        _savedPosition=position;
        WriteCheckpoint(scene.name);
    }

    public static void ClearCheckpoint()
    {
        ResetStaticCheckpoint();
        PlayerPrefs.DeleteKey(PrefHasSave);
        PlayerPrefs.DeleteKey(PrefSceneName);
        PlayerPrefs.DeleteKey(PrefSceneIndex);
        PlayerPrefs.DeleteKey(PrefPosX);
        PlayerPrefs.DeleteKey(PrefPosY);
        PlayerPrefs.DeleteKey(PrefPosZ);
        PlayerPrefs.Save();
    }

    void Reset()
    {
        var col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;

        int pLayer = LayerMask.NameToLayer("Player");
        if (pLayer >= 0) playerLayer = 1 << pLayer;
    }

    void Awake()
    {
        if (shrineLight == null)
            shrineLight = GetComponentInChildren<Light2D>();

        if (promptUI != null)
            promptUI.SetActive(false);

        if (playerLayer.value == 0)
        {
            int pLayer = LayerMask.NameToLayer("Player");
            if (pLayer >= 0) playerLayer = 1 << pLayer;
        }

        // Neu scene vua reload va day chinh la Shrine da luu thi giu sang ruc ngay tu dau
        int buildIdx = SceneManager.GetActiveScene().buildIndex;
        Vector3 mySpawn = transform.position + spawnOffset;
        if (_hasCheckpoint && _savedSceneIndex == buildIdx && Vector3.Distance(_savedPosition, mySpawn) < 0.5f)
        {
            _isActivated = true;
            _currentActiveShrine = this;
            ApplyVisualState(true, false);
        }
        else
        {
            ApplyVisualState(false, false);
        }
    }

    void Update()
    {
        if (!_playerInRange) return;

        if (PlayerInputReader.TryInteract())
            ActivateShrine(_cachedPlayerHealth);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsPlayer(other)) return;

        _playerInRange = true;
        _cachedPlayerHealth = other.GetComponentInParent<Health>();

        if (activateOnTouch && !_isActivated)
        {
            ActivateShrine(_cachedPlayerHealth);
        }
        else if (promptUI != null)
        {
            promptUI.SetActive(true);
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!IsPlayer(other)) return;

        _playerInRange = false;
        _cachedPlayerHealth = null;
        if (promptUI != null)
            promptUI.SetActive(false);
    }

    public void ActivateShrine(Health playerHealth)
    {
        if (_currentActiveShrine != null && _currentActiveShrine != this)
            _currentActiveShrine.DeactivateVisualOnly();

        _isActivated = true;
        _currentActiveShrine = this;

        _hasCheckpoint = true;
        _savedSceneIndex = SceneManager.GetActiveScene().buildIndex;
        _savedPosition = transform.position + spawnOffset;

        DungeonRun.Current?.SaveProgress();
        if (HubProgressionManager.Instance) HubProgressionManager.Instance.SaveMapCheckpoint(playerHealth);
        WriteCheckpoint(SceneManager.GetActiveScene().name);

        if (playerHealth != null)
            playerHealth.Heal(playerHealth.Max);

        ApplyVisualState(true, true);
        if(promptUI) promptUI.SetActive(false);
    }

    static void WriteCheckpoint(string sceneName)
    {
        PlayerPrefs.SetInt(PrefHasSave, 1);
        PlayerPrefs.SetString(PrefSceneName, sceneName);
        PlayerPrefs.SetInt(PrefSceneIndex, _savedSceneIndex);
        PlayerPrefs.SetFloat(PrefPosX, _savedPosition.x);
        PlayerPrefs.SetFloat(PrefPosY, _savedPosition.y);
        PlayerPrefs.SetFloat(PrefPosZ, _savedPosition.z);
        PlayerPrefs.Save();

        if (GameFeelManager.Instance != null)
            GameFeelManager.Instance.DoCameraShake(0.14f);
    }

    void DeactivateVisualOnly()
    {
        _isActivated = false;
        ApplyVisualState(false, false);
    }

    void ApplyVisualState(bool active, bool playBurst)
    {
        if (flameRenderer != null)
            flameRenderer.color = active ? activeColor : inactiveColor;

        if (shrineLight != null)
        {
            shrineLight.color = active ? activeColor : inactiveColor;
            float targetInt = active ? activeIntensity : inactiveIntensity;
            float targetRad = active ? activeOuterRadius : activeOuterRadius * 0.6f;
            shrineLight.intensity = targetInt;
            shrineLight.pointLightOuterRadius = targetRad;

            if (shrineLight.TryGetComponent(out TorchFlicker2D flicker))
                flicker.SetBaseValues(targetInt, targetRad);
        }

        if (playBurst && activateVfx != null)
            activateVfx.Play();
    }

    bool IsPlayer(Collider2D other)
    {
        if (other == null || other.GetComponentInParent<DungeonDACN.Networking.RemotePlayerAvatar>()) return false;
        return playerLayer.value == 0 || (playerLayer.value & (1 << other.gameObject.layer)) != 0;
    }

}
