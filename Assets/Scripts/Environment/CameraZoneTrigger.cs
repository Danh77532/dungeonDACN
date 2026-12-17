using Unity.Cinemachine;
using UnityEngine;

[RequireComponent(typeof(ZoneAtmosphereTrigger))]
public class CameraZoneTrigger : MonoBehaviour
{
    [Header("Khung hinh khu vuc")]
    public CinemachineCamera cam;
    [Min(0.1f)] public float orthographicSize = 6.8f;
    [Min(0.01f)] public float duration = 1.1f;
    public bool adjustHeight = true;
    public float targetOffsetY = 1f;

    static CameraZoneTrigger active;
    CinemachinePositionComposer composer;
    float startSize, startY, elapsed;

    public void Enter()
    {
        if (cam == null) cam = FindAnyObjectByType<CinemachineCamera>();
        if (cam == null || active == this) return;
        active = this;
        composer = cam.GetComponent<CinemachinePositionComposer>();
        startSize = cam.Lens.OrthographicSize;
        startY = composer != null ? composer.TargetOffset.y : 0f;
        elapsed = 0f;
    }

    void Update()
    {
        if (active != this || cam == null || elapsed >= duration) return;
        elapsed += Time.deltaTime;
        float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
        cam.Lens.OrthographicSize = Mathf.Lerp(startSize, orthographicSize, t);
        // Chi doi truc Y de giu hieu ung nhin truoc tren truc X.
        if (adjustHeight && composer != null)
            composer.TargetOffset.y = Mathf.Lerp(startY, targetOffsetY, t);
    }

    void OnDisable()
    {
        if (active == this) active = null;
    }
}
