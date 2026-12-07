using UnityEngine;

// Chay sau CinemachineBrain trong LateUpdate de nen khong bi tre 1 frame
[DefaultExecutionOrder(100)]
public class ParallaxBackground : MonoBehaviour
{
    [Header("Tham chieu Camera (de trong se tu lay Main Camera)")]
    [SerializeField] Transform cameraTransform;

    [Header("He so truot Parallax (0 = dung yen theo dat, 1 = di theo Camera)")]
    [Range(0f, 1f)] [SerializeField] float parallaxX = 0.4f;
    [Range(0f, 1f)] [SerializeField] float parallaxY = 0.15f;

    Vector3 _startPos;
    Vector3 _camStartPos;
    bool _initialized;

    void Start()
    {
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        if (cameraTransform != null)
        {
            _startPos = transform.position;
            _camStartPos = cameraTransform.position;
            _initialized = true;
        }
    }

    void LateUpdate()
    {
        if (!_initialized || cameraTransform == null) return;

        Vector3 camDelta = cameraTransform.position - _camStartPos;
        transform.position = new Vector3(
            _startPos.x + camDelta.x * parallaxX,
            _startPos.y + camDelta.y * parallaxY,
            _startPos.z
        );
    }
}
