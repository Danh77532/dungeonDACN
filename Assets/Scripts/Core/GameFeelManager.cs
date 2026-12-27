using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

[RequireComponent(typeof(CinemachineImpulseSource))]
public class GameFeelManager : MonoBehaviour
{
    public static GameFeelManager Instance { get; private set; }

    [Header("Tham chieu Impulse")]
    [SerializeField] CinemachineImpulseSource impulseSource;

    [Header("Thong so mac dinh")]
    [SerializeField] float defaultHitstop = 0.04f;
    [SerializeField] float defaultShakeForce = 0.18f;

    Coroutine _hitstopRoutine;
    bool _inHitstop;
    internal bool InHitstop => _inHitstop;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (impulseSource == null)
            impulseSource = GetComponent<CinemachineImpulseSource>();

        ConfigureImpulseDefaults();
    }

    void ConfigureImpulseDefaults()
    {
        if (impulseSource != null)
        {
            impulseSource.ImpulseDefinition.ImpulseChannel = 1;
            impulseSource.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
            impulseSource.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
            if (impulseSource.ImpulseDefinition.ImpulseDuration <= 0f)
                impulseSource.ImpulseDefinition.ImpulseDuration = 0.14f;
        }

        var vcam = FindAnyObjectByType<CinemachineCamera>();
        if (vcam != null)
        {
            var listener = vcam.GetComponent<CinemachineImpulseListener>();
            if (listener == null)
                listener = vcam.gameObject.AddComponent<CinemachineImpulseListener>();

            if (listener.ChannelMask == 0) listener.ChannelMask = -1;
            if (listener.Gain <= 0f) listener.Gain = 1f;
            listener.Use2DDistance = true;
            listener.UseCameraSpace = true;
        }
    }

    void OnDisable()
    {
        if (_hitstopRoutine != null) StopCoroutine(_hitstopRoutine);
        _hitstopRoutine = null;
        _inHitstop = false;
        GameplayClock.Refresh();
    }

    public void DoHitstop(float duration = -1f)
    {
        if (duration < 0f) duration = defaultHitstop;
        if (duration <= 0f || IsPausedOrEnded()) return;

        if (_hitstopRoutine != null)
            StopCoroutine(_hitstopRoutine);
        _hitstopRoutine = StartCoroutine(HitstopRoutine(duration));
    }

    public void DoCameraShake(float force = -1f)
    {
        if (impulseSource == null || IsPausedOrEnded()) return;
        if (force < 0f) force = defaultShakeForce;

        Vector2 dir = Random.insideUnitCircle.normalized;
        if (dir.sqrMagnitude < 0.01f) dir = Vector2.down;
        impulseSource.GenerateImpulseWithVelocity(new Vector3(dir.x, dir.y, 0f) * force);
    }

    IEnumerator HitstopRoutine(float duration)
    {
        _inHitstop = true;
        GameplayClock.Refresh();
        yield return new WaitForSecondsRealtime(duration);
        _inHitstop = false;
        _hitstopRoutine = null;

        GameplayClock.Refresh();
    }

    static bool IsPausedOrEnded()
    {
        return GameManager.Instance != null && GameManager.Instance.IsPausedOrEnded;
    }
}
