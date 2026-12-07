using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

public class CombatFeedback : MonoBehaviour
{
    public static CombatFeedback Instance { get; private set; }

    [Header("Tham chieu")]
    [SerializeField] CinemachineCameraOffset cameraOffset;
    [SerializeField] ParticleSystem hitSparkPrefab;

    [Header("Hitstop (khung nhe khi chem trung)")]
    [SerializeField] float hitstopDuration = 0.04f;

    [Header("Rung Camera")]
    [SerializeField] float hitShakeIntensity = 0.15f;
    [SerializeField] float hitShakeDuration = 0.09f;
    [SerializeField] float hurtShakeIntensity = 0.32f;
    [SerializeField] float hurtShakeDuration = 0.16f;
    [SerializeField] float killShakeIntensity = 0.30f;
    [SerializeField] float killShakeDuration = 0.16f;

    Coroutine _hitstopRoutine;
    float _shakeTimer;
    float _shakeDuration;
    float _shakeIntensity;
    bool _inHitstop;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (cameraOffset == null)
        {
            var vcam = FindAnyObjectByType<CinemachineCamera>();
            if (vcam != null)
            {
                cameraOffset = vcam.GetComponent<CinemachineCameraOffset>();
                if (cameraOffset == null)
                    cameraOffset = vcam.gameObject.AddComponent<CinemachineCameraOffset>();
            }
        }
    }

    void Start()
    {
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        var allHealth = FindObjectsByType<Health>(FindObjectsInactive.Include);
        foreach (var h in allHealth)
        {
            if (h.gameObject.layer == enemyLayer)
            {
                var captured = h;
                captured.Died += () =>
                {
                    if (captured != null)
                        PlayEnemyKill(captured.transform.position);
                };
            }
        }
    }

    void OnDisable()
    {
        if (_inHitstop && !IsGameFrozenByUI())
            Time.timeScale = 1f;
        _inHitstop = false;

        if (cameraOffset != null)
            cameraOffset.Offset = Vector3.zero;
    }

    void Update()
    {
        if (cameraOffset == null) return;

        if (IsGameFrozenByUI())
        {
            cameraOffset.Offset = Vector3.zero;
            return;
        }

        if (_shakeTimer > 0f)
        {
            _shakeTimer -= Time.unscaledDeltaTime;
            float decay = _shakeDuration > 0f ? Mathf.Clamp01(_shakeTimer / _shakeDuration) : 0f;
            Vector2 rnd = Random.insideUnitCircle * (_shakeIntensity * decay);
            cameraOffset.Offset = new Vector3(rnd.x, rnd.y, 0f);
        }
        else if (cameraOffset.Offset != Vector3.zero)
        {
            cameraOffset.Offset = Vector3.zero;
        }
    }

    public void PlayMeleeImpact()
    {
        TriggerHitstop(hitstopDuration);
        TriggerShake(hitShakeIntensity, hitShakeDuration);
    }

    public void PlayPlayerHurt(Vector3 worldPos)
    {
        TriggerShake(hurtShakeIntensity, hurtShakeDuration);
        SpawnSparks(worldPos, 1.2f);
    }

    public void PlayEnemyKill(Vector3 worldPos)
    {
        TriggerShake(killShakeIntensity, killShakeDuration);
        SpawnSparks(worldPos, 1.5f);
    }

    public void SpawnSparks(Vector3 worldPos, float scaleMultiplier = 1f)
    {
        if (hitSparkPrefab == null) return;
        var fx = Instantiate(hitSparkPrefab, worldPos, Quaternion.identity);
        if (Mathf.Abs(scaleMultiplier - 1f) > 0.01f)
            fx.transform.localScale *= scaleMultiplier;
    }

    public void TriggerShake(float intensity, float duration)
    {
        if (intensity >= _shakeIntensity || _shakeTimer <= 0f)
        {
            _shakeIntensity = intensity;
            _shakeDuration = duration;
            _shakeTimer = duration;
        }
    }

    public void TriggerHitstop(float duration)
    {
        if (duration <= 0f || IsGameFrozenByUI()) return;
        if (_hitstopRoutine != null)
            StopCoroutine(_hitstopRoutine);
        _hitstopRoutine = StartCoroutine(HitstopRoutine(duration));
    }

    IEnumerator HitstopRoutine(float duration)
    {
        _inHitstop = true;
        Time.timeScale = 0.02f;
        yield return new WaitForSecondsRealtime(duration);
        _inHitstop = false;
        _hitstopRoutine = null;

        if (!IsGameFrozenByUI())
            Time.timeScale = 1f;
    }

    static bool IsGameFrozenByUI()
    {
        return GameManager.Instance != null && GameManager.Instance.IsPausedOrEnded;
    }
}
