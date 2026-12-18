using TMPro;
using Unity.Cinemachine;
using UnityEngine;

public class RouteGuide : MonoBehaviour
{
    public TMP_Text label;
    public SpriteRenderer[] arrow;
    public Vector2 direction;
    public GameObject gate;
    public Transform destination;
    public GameObject passage;
    public CinemachineCamera cam;
    Vector3 origin;
    PlayerInputReader input;

    void Awake() => origin = transform.position;

    void Update()
    {
        float pulse = Mathf.Sin(Time.time * 3.5f);
        transform.position = origin + (Vector3)direction * (pulse * 0.09f);
        if (arrow != null)
            foreach (var part in arrow)
                if (part) part.color = Color.Lerp(new Color(1,0.62f,0.08f), Color.white, (pulse+1)*0.38f);
        if (!destination) return;
        bool open = !gate || !gate.activeSelf;
        if (passage && passage.activeSelf != open) passage.SetActive(open);
        if (label) label.text = open ? "[E]  Sang Tháp Canh" : "Gạt cần bên trái";
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!destination || input || !other) return;
        input = other.GetComponentInParent<PlayerInputReader>();
        if (input) input.InteractPressed += Travel;
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other && other.GetComponentInParent<PlayerInputReader>() == input) OnDisable();
    }

    void OnDisable()
    {
        if (input) input.InteractPressed -= Travel;
        input = null;
    }

    void Travel()
    {
        if (!input || !destination || (gate && gate.activeSelf)) return;
        if (GameManager.Instance && GameManager.Instance.IsPausedOrEnded) return;
        if (!input.TryGetComponent(out Rigidbody2D rb)) return;
        Vector3 delta = destination.position - rb.transform.position;
        rb.linearVelocity = Vector2.zero;
        rb.transform.position = destination.position;
        rb.position = destination.position;
        if (cam) cam.OnTargetObjectWarped(rb.transform, delta);
        OnDisable();
    }
}
