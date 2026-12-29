using UnityEngine;

[DefaultExecutionOrder(1000)]
public class MultiAxisParallax : MonoBehaviour
{
    [Header("He so chieu sau theo hai truc")]
    public Transform cameraTransform;
    public Vector2 factor = new Vector2(0.8f, 0.9f);
    public Vector2 referencePosition;
    Vector3 origin;

    void Awake() => origin = transform.position;

    void LateUpdate()
    {
        if (cameraTransform == null)
        {
            var main = Camera.main;
            if (main == null) return;
            cameraTransform = main.transform;
        }
        Vector2 delta = (Vector2)cameraTransform.position - referencePosition;
        transform.position = origin + (Vector3)Vector2.Scale(delta, Vector2.one - factor);
    }
}
