using TMPro;
using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public class ZoneTitleBanner : MonoBehaviour
{
    public static ZoneTitleBanner Instance { get; private set; }
    [Header("Ten khu vuc")]
    public TMP_Text title;
    CanvasGroup group;
    float elapsed = 3.4f;

    void Awake()
    {
        group = GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = group.blocksRaycasts = false;
        if (title == null) title = GetComponentInChildren<TMP_Text>(true);
    }

    void OnEnable()
    {
        if (Instance == null) Instance = this;
        else if (Instance != this) enabled = false;
    }

    void OnDisable()
    {
        if (Instance == this) Instance = null;
        if (group != null) group.alpha = 0f;
    }

    public void Show(string text)
    {
        if (title == null || group == null || string.IsNullOrWhiteSpace(text)) return;
        title.text = text;
        group.alpha = elapsed = 0f;
    }

    void Update()
    {
        if (elapsed >= 3.4f || group == null) return;
        elapsed += Time.deltaTime;
        group.alpha = elapsed < 0.6f
            ? Mathf.SmoothStep(0f, 1f, elapsed / 0.6f)
            : Mathf.SmoothStep(1f, 0f, (elapsed - 2.6f) / 0.8f);
    }
}
