using Unity.Cinemachine;
using UnityEngine;

[RequireComponent(typeof(CinemachinePositionComposer), typeof(CinemachineConfiner2D))]
public class CameraLookAhead : MonoBehaviour
{
    [Header("Nhin truoc theo van toc ngang")]
    [SerializeField] Rigidbody2D player;
    [SerializeField, Min(0f)] float distance = 2f;
    [SerializeField, Min(0.01f)] float fullSpeed = 8f;
    [SerializeField, Min(0.01f)] float smoothTime = 0.25f;

    CinemachinePositionComposer _composer;
    float _baseX, _velocity;

    void OnEnable()
    {
        _composer = GetComponent<CinemachinePositionComposer>();
        if (_composer != null) _baseX = _composer.TargetOffset.x;
        _velocity = 0f;
    }

    void Update()
    {
        if (_composer == null || Time.deltaTime <= 0f) return;
        float speed = player != null ? player.linearVelocity.x : 0f;
        float x = _baseX + distance * Mathf.Clamp(speed / fullSpeed, -1f, 1f);
        _composer.TargetOffset.x = Mathf.SmoothDamp(_composer.TargetOffset.x, x, ref _velocity, smoothTime);
    }

    void OnDisable()
    {
        if (_composer != null) _composer.TargetOffset.x = _baseX;
    }
}
